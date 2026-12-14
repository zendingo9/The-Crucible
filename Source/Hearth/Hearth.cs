using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using VanillaPsycastsExpanded;
using Verse;
using Verse.Sound;

namespace Crucible;

public sealed class HearthCast : VEF.Abilities.Ability
{
    private const string Capacity="Hearth needs 6 free neural heat. Dismiss an anchor or let the caster cool.";
    public static bool CanReserve(Pawn p)
    {
        if (p==null || p.Dead || p.Psycasts()==null || p.psychicEntropy==null) return false;
        var tracker=p.psychicEntropy;
        // A permanent commitment must fit even with overheat allowed.
        // VPE's minimum can precede the next entropy tracker update.
        float floor=p.GetStatValue(VPE_DefOf.VPE_PsychicEntropyMinimum);
        return Mathf.Max(floor,tracker.EntropyValue)+Hearth.Cost<=tracker.MaxEntropy+.0001f;
    }

    public override bool IsEnabledForPawn(out string reason)
    {
        if(!base.IsEnabledForPawn(out reason)) return false;
        if(CanReserve(pawn)) return true;
        reason=Capacity;
        return false;
    }

    private bool Open(IntVec3 c)
    {
        if(!pawn.Spawned || !c.IsValid || !c.InBounds(pawn.Map) || c.Fogged(pawn.Map)) return false;
        return c.Standable(pawn.Map) && c.GetEdifice(pawn.Map)==null &&
            c.GetFirstThing(pawn.Map,HearthDefs.PSII_HearthAnchor)==null;
    }

    public override bool ValidateTarget(LocalTargetInfo target,bool showMessages=true)
    {
        if(!base.ValidateTarget(target,showMessages))return false;
        string error=!CanReserve(pawn)?Capacity:!Open(target.Cell)?
            "Place a Hearth on a free tile.":null;
        if(error==null)return true;
        if(showMessages) Messages.Message(error,MessageTypeDefOf.RejectInput,false);
        return false;
    }

    public override void DrawHighlight(LocalTargetInfo target)
    {
        base.DrawHighlight(target);
        if(target.IsValid && Open(target.Cell) && target.Cell.GetRoom(pawn.Map) is { UsesOutdoorTemperature: false } room)
            room.DrawFieldEdges();
    }

    public override void Cast(params GlobalTargetInfo[] targets)
    {
        // The tile or the caster's headroom may have changed during warmup.
        if(targets.Length!=1 || !pawn.Spawned || targets[0].Map!=pawn.Map ||
            !Open(targets[0].Cell) || !CanReserve(pawn)) return;
        var h=(Hearth)ThingMaker.MakeThing(HearthDefs.PSII_HearthAnchor);
        h.Owner=pawn;
        base.Cast(targets);
        GenSpawn.Spawn(h,targets[0].Cell,pawn.Map);
    }
}

public sealed class HearthThermostat : CompTempControl
{
    // Keep the standard temperature units, steps, reset and save field.
    // This is a psychic appliance, so it has no electrical power modes.
    public override string CompInspectStringExtra()=>"Target  "+TargetTemperature.ToStringTemperature("F0");
}

public sealed class Hearth : ThingWithComps, IMinHeatGiver
{
    public const int Cost=6;
    private const int MonitorInterval=30;
    private const int Cycle=GenTicks.TickRareInterval;
    // Read the two live defs separately. The thermostat owns the setpoint only.
    private static readonly float Heating=DefDatabase<ThingDef>.GetNamed("Heater").GetCompProperties<CompProperties_TempControl>().energyPerSecond;
    private static readonly float Cooling=DefDatabase<ThingDef>.GetNamed("Cooler").GetCompProperties<CompProperties_TempControl>().energyPerSecond;
    public Pawn Owner;
    private bool detached;
    private int age;
    private float flow;
    private int state;
    public int MinHeat => Cost;
    public bool IsActive => Spawned && !detached;
    public HearthThermostat Dial => GetComp<HearthThermostat>();
    public int Age => age;
    public float Flow => flow;
    public string Mode => state>0?"Warming":state<0?"Cooling":"Idle";

    public override void SpawnSetup(Map map,bool respawningAfterLoad)
    {
        base.SpawnSetup(map,respawningAfterLoad);
        detached=false;
        var link=Owner?.Psycasts();
        if(link==null) return;
        // Skipdoor's public contract. AddMinHeatGiver deduplicates saved
        // references. Only the original spawn takes heat, never a reload.
        link.AddMinHeatGiver(this);
        if(respawningAfterLoad)return;
        // Reserve exactly six regardless of entropy-gain modifiers. We
        // already tested the fixed amount against the hard maximum.
        if(!Owner.psychicEntropy.TryAddEntropy(Cost,this,false,true)){
            detached=true;
            Recache(link);
            Destroy();
            return;
        }
        HearthDefs.PSII_HSettle.PlayOneShot(this);
        Regulate(false);
    }

    // VPE 1.7 exposes AddMinHeatGiver but no removal method. This is the
    // same recache that VPE runs when culling inactive givers in Tick.
    // Running it on detach also handles paused saves and off-map owners.
    [UnsafeAccessor(UnsafeAccessorKind.Method,Name="RecacheCurStage")]
    private static extern void Recache(Hediff_PsycastAbilities link);

    private void Detach()
    {
        if(detached)return;
        detached=true;
        if(Owner==null)return;
        var link=Owner.Psycasts();
        if(link!=null)Recache(link);
        // Return only this commitment. Never clear ordinary heat or other
        // givers' minimums, including non-Hearth sources such as Skipdoor.
        var tracker=Owner.psychicEntropy;
        if(tracker==null || Owner.Dead || Owner.Destroyed) return;
        float floor=Owner.GetStatValue(VPE_DefOf.VPE_PsychicEntropyMinimum);
        float refund=Mathf.Clamp(tracker.EntropyValue-floor,0f,Cost);
        if(refund>0) tracker.TryAddEntropy(-refund,this,false,true);
    }

    public override void DeSpawn(DestroyMode mode=DestroyMode.Vanish)
    {
        Detach();
        base.DeSpawn(mode);
    }
    public override void Notify_MyMapRemoved()
    {
        Detach();
        base.Notify_MyMapRemoved();
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_References.Look(ref Owner,"hearthOwner");
        Scribe_Values.Look(ref age,"hearthAge");
        Scribe_Values.Look(ref state,"hearthState");
        Scribe_Values.Look(ref flow,"hearthFlow");
    }

    protected override void Tick()
    {
        base.Tick();
        age++;
        if(age%MonitorInterval==1){
            // The link survives sleep, downing and caravan travel. Destroy
            // orphaned anchors instead of running a free thermal source.
            if(Owner==null || Owner.Destroyed || Owner.Dead || Owner.Discarded ||
               Owner.Psycasts()==null || Position.GetEdifice(Map)!=null){Dissolve(false);return;}
        }
        // Match a normal rare ticker without changing the per-tick animation.
        bool cycle=this.IsHashIntervalTick(Cycle);
        if(cycle || age%MonitorInterval==1) Regulate(cycle);
        flow=Mathf.MoveTowards(flow,state,.026f);
    }

    private void Regulate(bool apply)
    {
        Room room=Position.GetRoom(Map);
        if(room==null){state=0;return;}
        float target=Dial.TargetTemperature, ambient=room.Temperature;
        float rate;
        if(target>=ambient)
            rate=Heating*Mathf.InverseLerp(120f,20f,ambient);
        else {
            // Building_Cooler.TickRare, with the outdoors as a virtual hot side.
            // No second tile receives heat. Hot weather still limits cooling.
            float outside=Map.mapTemperature.OutdoorTemp;
            float lift=Mathf.Max(outside-ambient,outside-40f);
            rate=Cooling*Mathf.Max(0f,1f-lift*(1f/130f));
        }
        // Let the engine handle exposure, room size and the last partial step.
        float change=GenTemperature.ControlTemperatureTempChange(Position,Map,rate*(Cycle/60f),target);
        bool active=!Mathf.Approximately(change,0f);
        // Hysteresis belongs only to the ribbon animation. Even small errors
        // at equilibrium get the same correction as a vanilla appliance.
        int side=change>0?1:-1;
        state=active && Mathf.Abs(target-ambient)>(state==side?.15f:.55f)?side:0;
        if(apply && active) room.Temperature+=change;
    }

    public void Dismiss()=>Dissolve(true);

    private void Dissolve(bool deliberate)
    {
        if(!IsActive)return;
        // The independent afterimage owns no heat, selection or thermostat.
        Map m=Map;
        IntVec3 cell=Position;
        var echo=(CoolingTrace)ThingMaker.MakeThing(HearthDefs.PSII_HearthAsh);
        echo.startAge=age; echo.flow=flow; echo.seed=thingIDNumber%173;
        if(deliberate) HearthDefs.PSII_HLift.PlayOneShot(this);
        Destroy();
        GenSpawn.Spawn(echo,cell,m);
    }

    public override IEnumerable<Gizmo> GetGizmos()
    {
        foreach(var g in base.GetGizmos()) yield return g;
        yield return new Command_Action{
            defaultLabel="Dismiss Hearth",
            defaultDesc="Release this anchor and return its 6 reserved neural heat to "+(Owner?.LabelShortCap.ToString()??"its caster")+".",
            icon=ContentFinder<Texture2D>.Get("Hearth/Dismiss"),action=Dismiss
        };
    }

    public override string GetInspectString()
    {
        var room=Spawned?Position.GetRoom(Map):null;
        string report=room==null?Mode:Mode+" · "+room.Temperature.ToStringTemperature("F1");
        return report+"\n"+base.GetInspectString()+"\n"+(Owner?.LabelShortCap.ToString()??"Unbound")+" · 6 neural heat reserved";
    }

    protected override void DrawAt(Vector3 pos,bool flip=false) =>
        HearthLight.Draw(Position,age,flow,thingIDNumber%173,0,false);
}

public sealed class CoolingTrace : Thing
{
    internal int startAge,seed;
    internal float flow;
    private int age;
    protected override void Tick(){ base.Tick(); if(++age>=113) Destroy(); }
    protected override void DrawAt(Vector3 pos,bool flip=false) =>
        HearthLight.Draw(Position,startAge+age,flow,seed,age+1,false);
    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref startAge,"startAge");
        Scribe_Values.Look(ref age,"age");
        Scribe_Values.Look(ref seed,"seed");
        Scribe_Values.Look(ref flow,"flow");
    }
}

[DefOf]
internal static class HearthDefs
{
    public static ThingDef PSII_HearthAnchor=null, PSII_HearthAsh=null;
    public static ShaderDef PSII_HearthLight=null;
    public static SoundDef PSII_HSettle=null, PSII_HLift=null;
    static HearthDefs()=>DefOfHelper.EnsureInitializedInCtor(typeof(HearthDefs));
}

