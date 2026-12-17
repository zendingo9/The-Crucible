# Runtime owners

[Progression and cast contract](First-psycast.md) · [Sustained costs and saved state](Persistence.md) · [Release trials](Native-trials.md)

[Adapted sensitivity](../Source/Thermal.cs) uses the final native stat, already including traits, gear and VPE upgrades. The default curve scales linearly through 200% sensitivity, then approaches 3×. [Damage settings](../Source/DamageSettings.cs) affect `Thermal.DamageScale` only. Use `Thermal.Scale` for area, duration, integrity and repairs. This balance curve leaves costs and Hearth output alone.

| Def | Implementation and boundary |
|---|---|
| [Cinderbrand](../Mod/Defs/Cinderbrand.xml) | [Cast](../Source/Cinderbrand/Cinderbrand.cs) checks actual penetration before extra pain. [Light](../Source/Cinderbrand/BrandLights.cs) owns no hit. |
| [Quench](../Mod/Defs/Quench.xml) | [Extraction](../Source/Quench/Quench.cs) snapshots fires before mutation. The stream cap limits drawing only. Origins are saved separately. Empty ground is a legal paid cast. |
| [Hearth](../Mod/Defs/Hearth.xml) | [Anchor](../Source/Hearth/Hearth.cs) owns the thermostat and heat floor. The afterimage owns neither. |
| [Temper](../Mod/Defs/Temper.xml) | [Tempered](../Source/Temper/Temper.cs) owns duration. [Mantles](../Source/Temper/Mantles.cs) deliberately leaves a visual echo after the stat expires. [Temperature refresh](Native-trials.md#temperature-display-check) reaches generated trainers. |
| [Core](../Mod/Defs/Obsidian.xml) | [Core](../Source/Obsidian/Core.cs) owns integrity, post and committed contact. [Health](../Source/Obsidian/Health.cs) reads the same pool. |
| [Anneal](../Mod/Defs/Obsidian.xml) | [Targeting and job](../Source/Obsidian/Abilities.cs) pay for sustain. Stoke overrides pursuit while preserving the defensive post. |
| [Prominence](../Mod/Defs/Prominence.xml) | [Fan and Wave](../Source/Prominence/Prominence.cs) share preview and arrival coordinates. Collect contacts before damage mutates the pawn list. |
| [Lance](../Mod/Defs/CrimsonLance.xml) | [Beam](../Source/CrimsonLance/Beam.cs) tracks source job, moving endpoints and fractional exposure. The rendered corona is wider than the sampled line. |
| [Blackglass](../Mod/Defs/Blackglass.xml) | [Brush](../Source/Blackglass/Footprint.cs) submits cells. [Cast](../Source/Blackglass/Blackglass.cs) checks the whole set and charges once. Plates own traversal cost. [Sheet](../Source/Blackglass/Sheet.cs) draws the union. |
| [Caldera](../Mod/Defs/Caldera.xml) | [Scorch](../Source/Caldera/Caldera.cs) snapshots distinct exposed things before cover changes or drops spawn. Multi-cell things can have several exposed cells but take one contact per interval. |

## Failures reproduced in development

Windows 1.7.5028 rev893, earlier staged builds. These comparisons explain retained decisions. Recheck on the target build.

**Target UI.** Opening Anneal’s picker in `CreateCastJob` worked with scripted jobs but caused an invalid range lookup on a real click. VEF [re-enters DoTargeting](https://github.com/Vanilla-Expanded/VanillaExpandedFramework/blob/d43d0951b7cd3ea4d9ed5264aa6a6ac67a2da0c8/Source/VEF/Abilities/Misc/Ability.cs#L318-L342) after `OrderForceTarget`. The current picker runs before targeting, delegates re-entry when `currentTargetingIndex >= 0`, and commits the tentative mode in `PreCast`. Exercise the gizmo and click through a mode change.

**Paused brush.** RimWorld caches DrawStyle workers across maps and can reuse a closed loop’s cell buffer without calling the worker. Blackglass therefore stores stroke state on the designator. While paused, close an eight-cell loop, undo, click its origin. Expect one cell. In the prototype, adding a wall during warmup invalidated the entire submission without payment. Rejecting the whole selection preserves the footprint the player approved.

**Construct identity.** Reading `CurrentEffectiveVerb` during `Job.MakeDriver` exposed an empty melee list even while unlinked. With the native plate tool the same probe resolved `Verb_MeleeAttackDamage`. The reporting third-party mod list was never tested. `PreApplyDamage` can consume shell integrity while vanilla reports zero injury. Inspect integrity directly.

**Anatomy.** VPE’s combined head let `DirtInEyes` remove consciousness through the sight tag. A Core dissolved with 158.8 integrity. The local BodyDef retains indices 0–2 and appends a separate brain. Retest soil exposure (20% sight, 100% consciousness observed). The nonorganic flesh type also avoids livestock commands. Leave shared VPE anatomy intact.

**Fixtures and fire.** Vanilla flame overlays can read `HasFuel` despite a switch. [BankedWick](../Source/Quench/BankedFire.cs) clones instance fuel properties to gate the threshold and rain consumption. Keep the shared Def untouched. Add a switch only to eligible fixtures lacking one. Recheck private `wantSwitchOn` and `MemberwiseClone`. In an earlier Caldera field only 2 of 117 preselected placements succeeded and neither fire survived. Check surviving fuel after damage. Separate direct radius-eight contacts from later native fire outside the rim.

**Thermostat.** A 0.00056 °C cooler discrepancy came from a stale exhaust-cell temperature. Hearth uses live outdoors as its virtual hot side. Match the exhaust cell to outside for the comparison, then restore it. From the same initial room temperature power the appliance only during its 250-tick comparison step. Compare `ControlTemperatureTempChange` with live Def rates (+21/−21 energy per second here). With matching inputs all twelve heater/cooler comparisons agreed at reported precision. Heating 0 → 21 °C gave +3.500000 in 25 cells and +0.723140 in 121. Near the target 21.05 → 21 °C gave −0.049999 in both. Hysteresis affects ribbons only.

## Route planning

[Pathfinding Avoidance’s 1.6 patch](https://github.com/llunak/rimworld-pathfindingavoidance/blob/13087243e4e580cf17ca1f50bdaf434bec02a01a/Source/PathFinder.cs#L96-L121) distinguishes grid and path requests. Recheck both on 1.7. [Routing](../Source/Blackglass/Routing.cs) depends on these installed behaviours.

- `Pawn_PathFollower.CostToMoveIntoCell` uses `PathGrid.CalculatedCostAt`. A plate sets a minimum. Cost 34 over soil 2 adds 32 ticks. A hostile crossed in 48–49 ticks per cell versus 16–17 on soil in constrained lanes.
- `PathGridJob.CostForCell` reads a planning snapshot. Customizer offsets are unsigned and additive. Blackglass gives only eligible hostile requests a separate key. It restores the underlying maximum on exact plate-cost ties to preserve obstacles, fire and weather. It excludes real customizers, prisoners, retreat and VEF phasing.
- A lone hostile failed where an assault passed. Without Anomaly a null duty equalled the unavailable Chimera flee Def. Require a present duty before comparing. Test both lone and grouped movement.
- Normal and fence snapshots have asynchronous readers. Routing copies each at most once per tick. Verify job completion before reuse and [dispose both](Native-trials.md#harmony-compatibility-check). Existing paths need not replan.
