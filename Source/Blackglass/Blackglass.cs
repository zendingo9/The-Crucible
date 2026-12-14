using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.Sound;

namespace Crucible.Blackglass;

[DefOf]
internal static class GlassDefs
{
    public static ThingDef PSII_BlackglassPlate=null, PSII_BlackglassTrace=null;
    public static SoundDef PSII_GlassSet=null, PSII_GlassThaw=null;
    public static ShaderDef PSII_Obsidian=null;
    public static DrawStyleCategoryDef PSII_GlassShapes=null, PSII_GlassQuick=null;
    static GlassDefs()=>DefOfHelper.EnsureInitializedInCtor(typeof(GlassDefs));
}

public sealed class GlassCast : VEF.Abilities.Ability
{
    // Read the same tick-cached final stat as VPE eligibility. VPE's stat
    // points, traits and equipment are already folded into this value.
    public const int MaxCells=300;
    public float Sensitivity=>pawn?.psychicEntropy?.PsychicSensitivity ?? 1f;
    public static int Capacity(float sensitivity){
        if(!(sensitivity>0))return 0;
        return Mathf.Clamp(Mathf.RoundToInt(100f*Thermal.Scale(sensitivity)),1,MaxCells);
    }
    public int Budget=>Capacity(Sensitivity);
    public override string GetDescriptionForPawn()=>base.GetDescriptionForPawn()+
        $"\n\nBlackglass area    {Budget} cells at {Sensitivity.ToStringPercent()} psychic sensitivity.";

    // Keep VPE's command and VEF's cast job. Only the input phase changes.
    public override void DoTargeting()
    {
        if(!pawn.Spawned || pawn.Map!=Find.CurrentMap || !IsEnabledForPawn(out _))return;
        Find.DesignatorManager.Select(new GlassBrush(this));
    }

    internal string Problem(List<IntVec3> cells)
    {
        if(cells.Count==0)return "Drag across open ground.";
        if(cells.Count>Budget)return "Too large. Use fewer cells.";
        if(!pawn.Spawned || pawn.Downed || pawn.Dead)return "Caster unavailable.";
        foreach(var c in cells){
            var reason=CellProblem(c);
            if(reason!=null)return reason;
        }
        return null;
    }
    internal string CellProblem(IntVec3 c){
        var m=pawn.Map;
        if(!c.InBounds(m)||c.Fogged(m))return "Choose revealed ground.";
        if(c.GetTerrain(m).IsWater || !c.Standable(m) || c.GetEdifice(m)!=null)
            return "Choose dry, open ground.";
        if(c.GetFirstThing(m,GlassDefs.PSII_BlackglassPlate)!=null)return "Already covered by blackglass.";
        if(!ValidateTarget(c,false))return "Keep every cell in range and in sight.";
        return null;
    }

    public override void Cast(GlobalTargetInfo[] targets)
    {
        if(targets==null||!pawn.Spawned||targets.Length>MaxCells||targets.Any(t=>t.Map!=pawn.Map))return;
        var cells=targets.Select(t=>t.Cell).Distinct().ToList();
        string issue=Problem(cells);
        if(issue!=null){
            Messages.Message(issue,MessageTypeDefOf.RejectInput,false);
            return;
        }
        // All cells have survived warmup. VPE charges once for the field.
        base.Cast(targets);
        var m=pawn.Map;
        int seed=Find.TickManager.TicksGame^cells[0].GetHashCode();
        for(int i=0;i<cells.Count;i++){
            var plate=(Plate)ThingMaker.MakeThing(GlassDefs.PSII_BlackglassPlate);
            if(i==0){plate.shape=cells;plate.seed=seed;plate.source=pawn.Position;}
            GenSpawn.Spawn(plate,cells[i],m);
        }
        GlassDefs.PSII_GlassSet.PlayOneShot(new TargetInfo(cells[0],m));
    }
}

// Each real cell contributes the same native path cost on every step.
// Routing.cs changes only enemy planning inputs. No terrain swap or pawn status. The
// base spawn/despawn callbacks dirty both the path grid and pathfinder.
public sealed class Plate:Thing
{
    public const int Lifetime=1500;
    internal List<IntVec3> shape;
    internal int seed;
    internal IntVec3 source;
    int age;
    Sheet display;
    public override void ExposeData(){
        base.ExposeData();
        Scribe_Values.Look(ref age,"glassAge");
        Scribe_Values.Look(ref seed,"glassSeed");
        Scribe_Values.Look(ref source,"glassSource");
        Scribe_Collections.Look(ref shape,"glassFootprint",LookMode.Value);
    }
    protected override void Tick(){
        base.Tick();
        if(++age<Lifetime)return;
        if(shape!=null){
            var trace=(Trace)ThingMaker.MakeThing(GlassDefs.PSII_BlackglassTrace);
            trace.shape=shape;trace.seed=seed;trace.source=source;
            GenSpawn.Spawn(trace,Position,Map);
            GlassDefs.PSII_GlassThaw.PlayOneShot(this);
        }
        Destroy();
    }
    protected override void DrawAt(Vector3 pos,bool flip=false){
        if(shape!=null)(display??=new Sheet(shape,seed,source,Map)).Draw(age);
    }
}

public sealed class Trace:Thing
{
    internal List<IntVec3> shape;
    internal int seed;
    internal IntVec3 source;
    int age;
    Sheet display;
    public override void ExposeData(){
        base.ExposeData();Scribe_Values.Look(ref age,"glassFade");
        Scribe_Values.Look(ref seed,"glassSeed");
        Scribe_Values.Look(ref source,"glassSource");
        Scribe_Collections.Look(ref shape,"glassFootprint",LookMode.Value);
    }
    protected override void Tick(){base.Tick();if(++age>=95)Destroy();}
    protected override void DrawAt(Vector3 pos,bool flip=false){
        if(shape!=null)(display??=new Sheet(shape,seed,source,Map)).Draw(Plate.Lifetime+age);
    }
}


