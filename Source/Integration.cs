using HarmonyLib;
using RimWorld;
using Verse;

namespace Crucible.Crimson;

[StaticConstructorOnStartup]
internal static class Integration
{
    static Integration()
    {
        var harmony = new Harmony("psycaststudioii.crucible");
        harmony.Patch(AccessTools.Method(typeof(InspectPaneFiller),"DrawHealth"),
            prefix:new HarmonyMethod(typeof(Obsidian.ITab_CoreHealth),nameof(Obsidian.ITab_CoreHealth.DrawIntegrity)));
        harmony.Patch(AccessTools.Method(typeof(FireUtility),nameof(FireUtility.ChanceToAttachFireFromEvent)),
            postfix:new HarmonyMethod(typeof(Thermal),nameof(Thermal.GuardIgnition)));
        TemperDescription.Refresh();
        harmony.Patch(AccessTools.PropertySetter(typeof(Prefs),nameof(Prefs.TemperatureMode)),
            postfix:new HarmonyMethod(typeof(TemperDescription),nameof(TemperDescription.Refresh)));
    }
}
