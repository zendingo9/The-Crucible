using System;
using System.Runtime.CompilerServices;
using HarmonyLib;
using RimWorld;
using Unity.Collections;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Crucible.Blackglass;

// Keep the real plate on the normal and fence grids. Pawn_PathFollower
// computes each step from the things on the ground, even for raiders.
[StaticConstructorOnStartup]
internal static class GlassRouting
{
    // MapGridRequest is the sharing key for asynchronously built grids.
    // A hostile and a colonist may otherwise share the very same result.
    // This token lives ONLY on the key. 1.7 reads additive ushort offsets
    // from the original PathRequest, which we never set or replace.
    private sealed class Key : PathRequest.IPathGridCustomizer
    {
        public NativeArray<ushort> GetOffsetGrid() => default;
    }
    private static readonly Key hostile = new();
    private static readonly ConditionalWeakTable<PathFinderMapData, Snapshots> caches = new();

    static GlassRouting()
    {
        var harmony = new Harmony("psycaststudioii.crucible.glassrouting");
        void After(Type owner, string method, string callback) =>
            harmony.Patch(AccessTools.Method(owner, method),
                postfix: new HarmonyMethod(typeof(GlassRouting), callback) { priority = Priority.Last });
        // Install lifetime management before enabling any alternate input.
        After(typeof(PathFinderMapData), nameof(PathFinderMapData.Dispose), nameof(Release));
        After(typeof(PathFinderMapData), nameof(PathFinderMapData.ParameterizeGridJob), nameof(Supply));
        After(typeof(PathFinder.MapGridRequest), nameof(PathFinder.MapGridRequest.For), nameof(Separate));
    }

    private static void Separate(PathRequest request, ref PathFinder.MapGridRequest __result)
    {
        var p = request.pawn;
        if (p == null || request.customizer != null || __result.customizer != null ||
            !p.Spawned || p.Map != request.map || p.Faction == Faction.OfPlayer ||
            request.map.listerThings.ThingsOfDef(GlassDefs.PSII_BlackglassPlate).Count == 0 ||
            !p.HostileTo(Faction.OfPlayer) || p.IsPrisonerOfColony ||
            Withdrawing(p) || VEF.Hediffs.PhasingUtils.IsPhasing(p)) return;
        __result.customizer = hostile;
    }

    private static bool Withdrawing(Pawn p)
    {
        var job = p.CurJob;
        var j = job?.def;
        var duty = p.mindState?.duty?.def;
        // An absent duty must not compare equal to an unavailable DLC DefOf.
        if (p.MentalStateDef == MentalStateDefOf.PanicFlee || p.MentalStateDef == MentalStateDefOf.PanicFleeFire ||
            job?.exitMapOnArrival == true || p.GetLord()?.CurLordToil is LordToil_ExitMap) return true;
        if (j != null && (j == JobDefOf.Flee ||
            j == JobDefOf.FleeAndCower || j == JobDefOf.FleeAndCowerShort ||
            j == JobDefOf.ExitMapFlying || j == JobDefOf.RevenantEscape)) return true;
        return duty != null && (duty == DutyDefOf.ExitMapRandom || duty == DutyDefOf.ExitMapBest ||
            duty == DutyDefOf.ExitMapBestAndDefendSelf || duty == DutyDefOf.ExitMapNearDutyTarget ||
            duty == DutyDefOf.TravelOrLeave || duty == DutyDefOf.PrisonerEscape ||
            duty == DutyDefOf.PrisonerEscapeSapper || duty == DutyDefOf.ChimeraStalkFlee);
    }

    private static void Supply(PathFinderMapData __instance, PathRequest request,
        ref PathFinder.MapGridRequest query, ref PathGridJob job)
    {
        if (query.customizer != hostile || request.customizer != null) return;
        var cache = caches.GetValue(__instance, static _ => new Snapshots());
        var lane = request.TraverseParms.fenceBlocked ? cache.fenced : cache.normal;
        job.pathGridDirect = lane.For(request.map, job.pathGridDirect);
    }

    private sealed class Snapshots
    {
        public readonly Snapshot normal = new(), fenced = new();
    }

    // PathFinder completes scheduled jobs before gathering another tick's
    // inputs and before disposing MapData. Mirror that lifetime. Never write
    // a second time if another job this tick could already be reading.
    private static void Release(PathFinderMapData __instance)
    {
        if (!caches.TryGetValue(__instance, out var cache)) return;
        caches.Remove(__instance);
        cache.normal.Dispose();
        cache.fenced.Dispose();
    }

    private sealed class Snapshot
    {
        private NativeArray<int> costs;
        private int copied = -1;

        public NativeArray<int>.ReadOnly For(Map map, NativeArray<int>.ReadOnly source)
        {
            if (!costs.IsCreated)
                costs = new NativeArray<int>(source.Length, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
            if (copied != GenTicks.TicksGame)
            {
                NativeArray<int>.Copy(source, costs);
                var glass = GlassDefs.PSII_BlackglassPlate;
                foreach (var plate in map.listerThings.ThingsOfDef(glass))
                {
                    var c = plate.Position;
                    int index = map.cellIndices.CellToIndex(c);
                    // PathGrid.CalculatedCostAt takes the maximum, not a sum.
                    // Leave ambiguous values (including fire and blocked cells)
                    // completely alone. Restore the underlying floor on ties.
                    if (costs[index] != glass.pathCost) continue;
                    int floor = Math.Max(0, c.GetTerrain(map).pathCost);
                    foreach (var t in c.GetThingList(map))
                        if (t.def != glass) floor = Math.Max(floor, t.def.pathCost);
                    floor = Math.Max(floor, WeatherBuildupUtility.MovementTicksAddOn(map.snowGrid.GetCategory(c)));
                    if (ModsConfig.OdysseyActive)
                        floor = Math.Max(floor, WeatherBuildupUtility.MovementTicksAddOn(map.sandGrid.GetCategory(c)));
                    if (floor < glass.pathCost) costs[index] = floor;
                }
                copied = GenTicks.TicksGame;
            }
            return costs.AsReadOnly();
        }

        public void Dispose() { if (costs.IsCreated) costs.Dispose(); }
    }
}

