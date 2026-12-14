using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using RimWorld;
using Verse;

namespace Crucible;

// Vanilla fire fixtures have no free-standing Fire or separate relight job.
// Give only fuel + overlay fixtures a native switch. Existing switches keep
// their own UI. No change to batteries, geysers or purely decorative lights.
[StaticConstructorOnStartup]
internal static class BankedFire
{
    static BankedFire()
    {
        foreach(var d in DefDatabase<ThingDef>.AllDefsListForReading)
        {
            if(d.category!=ThingCategory.Building || d.comps==null) continue;
            bool Has<T>() => d.comps.Any(p=>typeof(T).IsAssignableFrom(p.compClass));
            if(!Has<CompRefuelable>() || !Has<CompFireOverlay>() || Has<CompPowerTrader>()) continue;
            if(!Has<CompFlickable>()) d.comps.Add(new CompProperties_Flickable{compClass=typeof(RelightSwitch)});
            d.comps.Add(new CompProperties{compClass=typeof(BankedWick)});
        }
    }

    [UnsafeAccessor(UnsafeAccessorKind.Field,Name="wantSwitchOn")]
    private static extern ref bool Desired(CompFlickable comp);
    internal static bool Lit(Building b) => b?.GetComp<BankedWick>()!=null &&
        b.GetComp<CompFlickable>()?.SwitchIsOn==true && b.GetComp<CompRefuelable>()?.HasFuel==true;
    internal static bool Douse(Building b)
    {
        if(!Lit(b))return false;
        var f=b.GetComp<CompFlickable>();
        Desired(f)=false;
        f.SwitchIsOn=false;
        // The spell has already done the work. Updating a nonexistent
        // designation would show the first-use switch tutorial mid-cast.
        b.Map.designationManager.DesignationOn(b,DesignationDefOf.Flick)?.Delete();
        return true;
    }
}

public sealed class RelightSwitch:CompFlickable
{
    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        if(SwitchIsOn || parent.Faction!=Faction.OfPlayer) yield break;
        foreach(var g in base.CompGetGizmosExtra())
        {
            if(g is Command_Toggle toggle)
            {
                toggle.defaultLabel="Relight";
                toggle.defaultDesc="Have a colonist relight this fire using the remaining fuel. Click again to cancel.";
                toggle.icon=parent.def.uiIcon;
            }
            yield return g;
        }
    }
    public override string CompInspectStringExtra()=>SwitchIsOn ? null : WantsFlick() ? "Awaiting relighting" : "Extinguished";
}

public sealed class BankedWick:ThingComp
{
    private CompProperties_Refuelable original;
    [UnsafeAccessor(UnsafeAccessorKind.Method,Name="MemberwiseClone")]
    private static extern object Clone(object source);

    // CompFireOverlay, heat and meditation read HasFuel, not the switch.
    // A private threshold gates those consumers while keeping the actual
    // stored fuel and the shared def untouched. External ticking also stops
    // rain consumption. The switch alone saves both state and pending order.
    private void SetLit(bool lit)
    {
        var f=parent.GetComp<CompRefuelable>();
        if(!lit && original==null)
        {
            original=f.Props;
            var idle=(CompProperties_Refuelable)Clone(original);
            idle.minimumFueledThreshold=float.MaxValue;
            idle.externalTicking=true;
            idle.drawOutOfFuelOverlay=false;
            f.props=idle;
        }
        if(lit && original!=null){f.props=original;original=null;}
        if(parent.Spawned)parent.GetComp<CompGlower>()?.UpdateLit(parent.Map);
    }
    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        if(!parent.GetComp<CompFlickable>().SwitchIsOn) SetLit(false);
    }
    public override void ReceiveCompSignal(string signal)
    {
        base.ReceiveCompSignal(signal);
        if(signal=="FlickedOff" || signal=="FlickedOn")SetLit(signal=="FlickedOn");
    }
}
