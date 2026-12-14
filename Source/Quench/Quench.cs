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

internal static class Reach
{
    internal static bool Exposed(IntVec3 centre, IntVec3 c, Map map,float Radius) =>
        c.InBounds(map) && c.DistanceToSquared(centre)<=Radius*Radius &&
        (c==centre || GenSight.LineOfSight(centre,c,map));

    // A burning pawn can run into a different cell between fire ticks.
    // The parent is authoritative for attached fires.
    internal static IntVec3 Cell(Fire f) => f.parent?.Position ?? f.Position;

    internal static bool Find(IntVec3 centre, Map map,float radius, List<Fire> result)
    {
        result.Clear();
        if (!centre.IsValid || !centre.InBounds(map) || !centre.CanBeSeenOverFast(map)) return false;
        foreach (var thing in map.listerThings.ThingsOfDef(ThingDefOf.Fire))
        {
            if (thing is not Fire f || !f.Spawned || (f.parent!=null && f.parent.Map!=map)
                || !Exposed(centre,Cell(f),map,radius)) continue;
            result.Add(f);
        }
        return result.Count>0;
    }
}

public sealed class Quench : VEF.Abilities.Ability
{
    private float Radius=>6f*Mathf.Sqrt(Thermal.Scale(pawn));
    public override string GetDescriptionForPawn()=>base.GetDescriptionForPawn()+$"\n\nCurrent radius    {Radius:0.#} cells";
    public override bool ValidateTarget(LocalTargetInfo target,bool showMessages=true)
    {
        if (!base.ValidateTarget(target,showMessages)) return false;
        if (pawn.Spawned && target.Cell.InBounds(pawn.Map) && target.Cell.CanBeSeenOverFast(pawn.Map) && !target.Cell.Fogged(pawn.Map)) return true;
        if (showMessages) Messages.Message("Choose a visible open cell.",MessageTypeDefOf.RejectInput,false);
        return false;
    }

    public override void DrawHighlight(LocalTargetInfo target)
    {
        base.DrawHighlight(target);
        if (!pawn.Spawned || !target.IsValid) return;
        var c=target.Cell;
        if (!c.InBounds(pawn.Map) || !c.CanBeSeenOverFast(pawn.Map)) return;
        var fires=new List<Fire>();
        Reach.Find(c,pawn.Map,Radius,fires);
        var area=new List<IntVec3>();
        var caught=new List<IntVec3>();
        foreach(var t in GenRadial.RadialCellsAround(c,Radius,true))
            if (Reach.Exposed(c,t,pawn.Map,Radius) && t.CanBeSeenOverFast(pawn.Map)) {
                area.Add(t);
                if (BankedFire.Lit(t.GetEdifice(pawn.Map))) caught.Add(t);
            }
        foreach(var f in fires) if(!caught.Contains(Reach.Cell(f))) caught.Add(Reach.Cell(f));
        GenDraw.DrawFieldEdges(area,new Color(1,.22f,.49f));
        if (caught.Count>0) GenDraw.DrawFieldEdges(caught,new Color(1,.77f,.46f));
    }

    public override void Cast(params GlobalTargetInfo[] targets)
    {
        // A clear cell still commits the cast, even if the last fire just went out.
        if (!pawn.Spawned || targets.Length!=1 || targets[0].Map!=pawn.Map ||
            !ValidateTarget(targets[0].Cell,false)) return;
        float radius=Radius;
        base.Cast(targets);
        var field=(HeatSink)ThingMaker.MakeThing(QuenchDefs.PSII_HeatSink);
        GenSpawn.Spawn(field,targets[0].Cell,pawn.Map);
        field.Begin(pawn,radius);
    }
}

public sealed class HeatSink : Thing
{
    private int age;
    private IntVec3 hand;
    private Pawn caster;
    private List<IntVec3> sources=new();
    private List<float> energy=new();
    private readonly List<Fire> fires=new();
    private const int Channels=10, LastDraw=76;
    public int Age => age;
    public int Sources => sources.Count;

    private float reach=6f;
    internal void Begin(Pawn pawn,float radius)
    {
        reach=radius;
        caster=pawn;
        hand=pawn.Position;
        QuenchDefs.PSII_QIntake.PlayOneShot(pawn);
        Extract();
        foreach(var cell in GenRadial.RadialCellsAround(Position,reach,true))
            if(Reach.Exposed(Position,cell,Map,reach) && BankedFire.Douse(cell.GetEdifice(Map)))
                Remember(cell,.7f);
    }

    // Keep a sparse set of separated stream heads for drawing. The actual
    // extinguishing pass has no cap and runs even with the camera off-map.
    private void Remember(IntVec3 cell,float size)
    {
        int i=sources.IndexOf(cell);
        if(i>=0) { energy[i]=Mathf.Max(size,energy[i]);return; }
        if(sources.Count>=Channels) return;
        if(sources.Count>=4)
            foreach(var p in sources) if(p.DistanceToSquared(cell)<2) return;
        sources.Add(cell);energy.Add(size);
    }

    private void Extract()
    {
        // Snapshot before Extinguish destroys fires and edits listerThings.
        if(!Reach.Find(Position,Map,reach,fires)) return;
        foreach(var f in fires)
        {
            if(!f.Spawned || f.Destroyed) continue;
            var c=Reach.Cell(f);
            Remember(c,f.fireSize);
            // The outside goes first. Life safety takes precedence over
            // choreography, including a pawn entering during contraction.
            int finish=f.parent is Pawn?age:68-Mathf.RoundToInt(32f*c.DistanceTo(Position)/reach);
            if (age<finish-26) continue;
            // The native worker subtracts .01 size per point. Apply it to
            // the fire only. Applying it to its host also adds a hediff.
            float points=age>=finish?f.fireSize*100+12:f.fireSize*100/(1+finish-age);
            f.TakeDamage(new DamageInfo(DamageDefOf.Extinguish,points));
        }
    }

    protected override void Tick()
    {
        base.Tick();
        ++age;
        if(age<=LastDraw) Extract();
        if(age==9) QuenchDefs.PSII_QPull.PlayOneShot(this);
        if(age==80) QuenchDefs.PSII_QSeal.PlayOneShot(this);
        if(age==104) QuenchDefs.PSII_QCinder.PlayOneShot(this);
        if(age>=246) Destroy();
    }

    private static readonly int Clock=Shader.PropertyToID("_Sink"), Palm=Shader.PropertyToID("_Hand");
    private static readonly int[] Feed=MakeSlots();
    private static int[] MakeSlots()
    {
        var slots=new int[Channels];
        for(int i=0;i<Channels;i++) slots[i]=Shader.PropertyToID("_Feed"+i);
        return slots;
    }
    private readonly DrawProperty[] data=new DrawProperty[2+Channels];
    [StaticConstructorOnStartup]
    private static class Surface
    {
        internal static readonly Material ink=new(QuenchDefs.PSII_Inflow){ renderQueue=3101 };
        // Keep world coordinates in the shader. A shared quad avoids
        // rebuilding a mesh as the caster moves away from the sink.
        internal static readonly Mesh card=Card();
        private static Mesh Card()
        {
            var m=new Mesh {name="Quench"};
            m.vertices=new[]{new Vector3(-1,0,-1),new Vector3(-1,0,1),new Vector3(1,0,1),new Vector3(1,0,-1)};
            m.colors=new[]{Color.white,Color.white,Color.white,Color.white};
            m.triangles=new[]{0,1,2,0,2,3};
            m.bounds=new Bounds(Vector3.zero,new Vector3(2,1,2));
            return m;
        }
    }
    protected override void DrawAt(Vector3 loc,bool flip=false)
    {
        var centre=Position.ToVector3Shifted();
        var palm=hand.ToVector3Shifted();
        if(caster!=null && caster.Spawned && caster.Map==Map && !caster.Dead &&
           caster.Position.DistanceToSquared(hand)<=4) palm=caster.DrawPos;
        else palm.y=-1;
        data[0]=DrawProperty.Vector(Clock,new V4(centre.x,centre.z,age,thingIDNumber%97));
        data[1]=DrawProperty.Vector(Palm,new V4(palm.x,palm.z,sources.Count,palm.y<0?0:1));
        for(int i=0;i<Channels;i++){
            V4 f=default;
            if(i<sources.Count){
                var delta=sources[i]-Position;
                f=new V4(delta.x,delta.z,energy[i],1);
            }
            data[2+i]=DrawProperty.Vector(Feed[i],f);
        }
        // Keep a pawn and its carried items legible over the hot core.
        float edge=reach+2.5f;
        var lo=centre-new Vector3(edge,0,edge);
        var hi=centre+new Vector3(edge,0,edge+1);
        if(age<114 && palm.y>=0){
            lo=Vector3.Min(lo,palm-new Vector3(3,0,3));
            hi=Vector3.Max(hi,palm+new Vector3(3,0,3));
        }
        var mid=(lo+hi)*.5f;mid.y=AltitudeLayer.BuildingBelowTop.AltitudeFor();
        var scale=(hi-lo)*.5f;scale.y=1;
        Graphics.DrawMesh(Surface.card,Matrix4x4.TRS(mid,Quaternion.identity,scale),
            Surface.ink,0,null,0,new DrawPropertyBlock(data));
    }

    public override void ExposeData()
    {
        base.ExposeData();
        // Retain the original burning footprint after the fires are gone.
        Scribe_Values.Look(ref reach,"sinkReach",6f);
        Scribe_References.Look(ref caster,"quenchCaster");
        Scribe_Values.Look(ref hand,"quenchHand");
        Scribe_Values.Look(ref age,"quenchAge");
        Scribe_Collections.Look(ref sources,"quenchFires",LookMode.Value);
        Scribe_Collections.Look(ref energy,"quenchSizes",LookMode.Value);
        if(Scribe.mode==LoadSaveMode.PostLoadInit){sources??=new();energy??=new();}
    }
}
[DefOf]
internal static class QuenchDefs
{
    public static ThingDef PSII_HeatSink=null;
    public static ShaderDef PSII_Inflow=null;
    public static SoundDef PSII_QIntake=null, PSII_QPull=null, PSII_QSeal=null, PSII_QCinder=null;
    static QuenchDefs()=>DefOfHelper.EnsureInitializedInCtor(typeof(QuenchDefs));
}

