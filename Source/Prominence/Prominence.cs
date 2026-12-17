using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.Sound;
using DrawProperty = Waylith.Rendering.DrawProperty;
using DrawPropertyBlock = Waylith.Rendering.DrawPropertyBlock;
using V4 = System.Numerics.Vector4;

namespace Crucible;

internal readonly struct Fan
{
    public const int Start = 44, Travel = 124;
    internal readonly IntVec3 origin;
    internal readonly Vector2 axis;
    internal readonly float length;
    internal Fan(IntVec3 start, IntVec3 target)
    {
        origin = start;
        Vector2 delta = new(target.x-start.x, target.z-start.z);
        length = delta.magnitude;
        axis = delta.normalized;
    }

    // The same local coordinates drive the two preview regions, the hit
    // time and the projected crest. The lower lip folds over last.
    internal bool Contains(IntVec3 cell, out int arrival, out bool crown)
    {
        int dx = cell.x-origin.x, dz = cell.z-origin.z;
        float x = dx*axis.x + dz*axis.y;
        float y = dz*axis.x - dx*axis.y;
        float half = .48f + .235f*x;
        arrival = 0;
        crown = x >= length*.75f;
        if (x < .67f || x > length+.001f || Mathf.Abs(y) > half) return false;
        float curl = y/half - .2f;
        arrival = Start + Mathf.CeilToInt(Travel*x/length*(1f+.14f*curl*curl));
        return true;
    }

    internal bool Clear(IntVec3 cell, Map map) =>
        cell.InBounds(map) && cell.CanBeSeenOverFast(map) && GenSight.LineOfSight(origin,cell,map);
}

public sealed class Prominence : VEF.Abilities.Ability
{
    private bool Aim(IntVec3 cell) => pawn.Spawned && cell.IsValid && cell.InBounds(pawn.Map)
        && cell.DistanceTo(pawn.Position) >= 6 && cell.DistanceTo(pawn.Position) <= 22.001f
        && new Fan(pawn.Position,cell).Clear(cell,pawn.Map);

    public override bool ValidateTarget(LocalTargetInfo target, bool showMessages=true)
    {
        if (!base.ValidateTarget(target,showMessages)) return false;
        if (Aim(target.Cell)) return true;
        if (showMessages) Messages.Message("Aim Prominence at a visible cell 6 to 22 cells away.",MessageTypeDefOf.RejectInput,false);
        return false;
    }

    public override void DrawHighlight(LocalTargetInfo target)
    {
        base.DrawHighlight(target);
        if (!target.IsValid || !Aim(target.Cell)) return;
        var fan = new Fan(pawn.Position,target.Cell);
        var rose = new List<IntVec3>();
        var gold = new List<IntVec3>();
        foreach (var c in GenRadial.RadialCellsAround(fan.origin,fan.length+1.5f,true))
            if (fan.Contains(c,out _,out bool tip) && fan.Clear(c,pawn.Map))
                (tip ? gold : rose).Add(c);
        GenDraw.DrawFieldEdges(rose,new Color(1f,.18f,.42f));
        GenDraw.DrawFieldEdges(gold,new Color(1f,.69f,.19f));
    }

    public override void Cast(params GlobalTargetInfo[] targets)
    {
        if (targets.Length!=1 || targets[0].Map!=pawn.Map || !Aim(targets[0].Cell)) return;
        base.Cast(targets);
        var wave = (Wave)ThingMaker.MakeThing(Defs.PSII_Arc);
        wave.owner = pawn;
        wave.scale=Thermal.DamageScale(pawn);
        wave.end = targets[0].Cell;
        GenSpawn.Spawn(wave,pawn.Position,pawn.Map);
    }
}

public sealed class Wave : Thing
{
    internal Pawn owner;
    internal float scale=1f;
    internal IntVec3 end;
    private int age, lastSound = -20;
    private List<int> struck = new();
    private SightSurface visible;
    private readonly List<Pawn> contacts = new();
    private readonly V4[] sparks = new V4[4];
    private int nextSpark;
    private static readonly int Stage = Shader.PropertyToID("_Stage"), Segment = Shader.PropertyToID("_Segment");
    private static readonly int[] Marks = { Shader.PropertyToID("_HitA"),Shader.PropertyToID("_HitB"),
        Shader.PropertyToID("_HitC"),Shader.PropertyToID("_HitD") };
    private readonly DrawProperty[] values = new DrawProperty[6];
    public int Age => age;
    public int Hits => struck.Count;

    // Resolve the shader on startup. The material is shared, but the clock,
    // geometry and short contact blooms belong to each separate instance.
    [StaticConstructorOnStartup]
    private static class Layers
    {
        internal static readonly Material film = new(Defs.PSII_Crescent) { renderQueue = 3101 };
    }

    protected override void Tick()
    {
        base.Tick();
        ++age;
        var fan = new Fan(Position,end);
        switch(age)
        {
            case 1: Defs.PSII_Draw.PlayOneShot(this); break;
            case Fan.Start: Defs.PSII_Uncoil.PlayOneShot(this); break;
            case 139: Defs.PSII_Crown.PlayOneShot(new TargetInfo(end,Map)); break;
            case 201: Defs.PSII_Ash.PlayOneShot(new TargetInfo(end,Map)); break;
            case 342: Destroy(); return;
        }
        if (age>=Fan.Start && age<=200) Advance(fan);
    }

    private List<(IntVec3 cell,int time)> front;
    private void Advance(Fan fan)
    {
        // Rebuild from the saved age. A cell rolls only on the tick of
        // arrival, independently of rendering and the pawn hit tolerance.
        if(front==null)
        {
            front=new();
            foreach(var cell in GenRadial.RadialCellsAround(fan.origin,fan.length+2f,true))
                if(fan.Contains(cell,out int t,out _) && t>=age)front.Add((cell,t));
            front.Sort((a,b)=>b.time.CompareTo(a.time));
        }
        while(front.Count>0 && front[^1].time<=age)
        {
            var (cell,t)=front[^1];
            front.RemoveAt(front.Count-1);
            if(t==age && fan.Clear(cell,Map))Thermal.IgniteCell(Map,cell,owner,.13f);
        }

        // Sample live positions. A short trailing tolerance closes cell-sized
        // gaps when a running pawn crosses toward the caster between ticks.
        // TakeDamage can alter the map's pawn list, so resolve in two passes.
        contacts.Clear();
        foreach (var p in Map.mapPawns.AllPawnsSpawned)
        {
            if (p == owner || p.Dead || !fan.Contains(p.Position,out int arrival,out _)) continue;
            if (age<arrival || age>arrival+5 || struck.Contains(p.thingIDNumber)) continue;
            if (fan.Clear(p.Position,Map)) contacts.Add(p);
        }
        foreach (var p in contacts)
        {
            if (!p.Spawned || p.Map!=Map || p.Dead || !fan.Contains(p.Position,out _,out bool tip)) continue;
            struck.Add(p.thingIDNumber);
            var pos = p.DrawPos;
            sparks[nextSpark++ % 4] = new V4(pos.x,pos.z,age,tip?1f:.68f);
            if (age-lastSound>=6)
            {
                lastSound = age;
                Defs.PSII_Impact.PlayOneShot(new TargetInfo(p.Position,Map));
            }
            var result=p.TakeDamage(new DamageInfo(DamageDefOf.Burn,(tip?21:12)*scale,.22f,-1,owner));
            if(tip) Thermal.Kindle(p,owner,result.totalDamageDealt);
            if (tip && p.Spawned && !p.Dead && !p.Downed) p.stances.stagger.StaggerFor(60);
        }
    }

    protected override void DrawAt(Vector3 drawLoc,bool flip=false)
    {
        var fan = new Fan(Position,end);
        var origin = Position.ToVector3Shifted();
        visible ??= new SightSurface();
        var surface=visible.Get(fan,Map,age);
        if (surface==null) return;
        // Keep the silhouette of each pawn above the brightest fold.
        // Drawing above foliage keeps the scar legible on grass.
        origin.y = AltitudeLayer.BuildingBelowTop.AltitudeFor();
        var pose = Matrix4x4.TRS(origin,Quaternion.identity,Vector3.one);
        values[0] = DrawProperty.Vector(Stage,new V4(origin.x,origin.z,age,thingIDNumber%97));
        values[1] = DrawProperty.Vector(Segment,new V4(fan.axis.x,fan.axis.y,fan.length,0));
        for (int i=0;i<4;i++) values[i+2] = DrawProperty.Vector(Marks[i],sparks[i]);
        Graphics.DrawMesh(surface,pose,Layers.film,0,null,0,new DrawPropertyBlock(values));
    }

    internal void ReleaseMesh()
    {
        visible?.Release();
        visible=null;
    }

    public override void DeSpawn(DestroyMode mode=DestroyMode.Vanish)
    {
        ReleaseMesh();
        base.DeSpawn(mode);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        // Keep the world-space origin even if the caster moves or dies.
        // Save the contact list so reloading inside the lip cannot hit twice.
        Scribe_Values.Look(ref scale,"waveStrength",1f);
        Scribe_References.Look(ref owner,"owner");
        Scribe_Values.Look(ref end,"aim");
        Scribe_Values.Look(ref age,"age");
        Scribe_Values.Look(ref lastSound,"lastSound",-20);
        Scribe_Collections.Look(ref struck,"struck",LookMode.Value);
        if (Scribe.mode==LoadSaveMode.PostLoadInit) struck??=new List<int>();
    }
}

[DefOf]
internal static class Defs
{
    public static ThingDef PSII_Arc = null;
    public static ShaderDef PSII_Crescent = null;
    public static SoundDef PSII_Draw = null, PSII_Uncoil = null, PSII_Crown = null, PSII_Ash = null, PSII_Impact = null;
    static Defs()=>DefOfHelper.EnsureInitializedInCtor(typeof(Defs));
}

