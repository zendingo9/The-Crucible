# Native verification · Windows Waylith 1.7.5028 rev893

## Before launching

- Use a **disposable account or VM**, licensed game copy, copied dependencies, separate Mods, mod list, config and saves. Disable cloud sync. Exclude publishing credentials and links back to the installation. Deny writes to ordinary game and profile paths. Inventory protected files before and after, including caches and logs. Stop on unexpected writes or uncertain isolation.
- `-savedatafolder` alone left early logs under the normal profile. [Inspect](First-psycast.md#offline-inspection) **RimWorld.dll**, outside the seven build references. Windows IL on this build runs `RimWorldWaylith.Bootstrap.ResolveEarlyLogRoot` → `ResolveLogDataRoot` → `ResolvePersistentDataRoot` → `GetLocalAppDataLow` without consulting the save override. Verify actual log headers, config and save locations on a disposable start and exit. Identify the writing process from the launch header if another installation rotates a log.
- Our minimal control for **The Crucible** was Harmony → Core → Royalty → VEF → VPE. For a dependency comparison, boot the relevant dependencies to a usable menu, then repeat with one staged copy of the candidate. An empty remembered expansion list enabled extra owned DLC on first run. Verify actual packages and order, loaded folder and DLL hash. Compare new warnings and errors using stack frames, display names and unresolved Def references in XML. Leave unexplained errors open. Test optional integrations one at a time with and without the candidate.
- [Build inputs](../README.md#build-a-local-mod) and [reference hashes](Data/Inputs.json) identify files on disk. The 16 December 2026 VEF, VPE and Harmony DLL hashes matched the retained temperature trial copies. Record the bootstrap hash separately.

## Compare two loads

```console
python trial.py logs control.log candidate.log --added PsycastStudioII.Crucible
```

[trial.py](../trial.py) is read-only, standard library, Python 3.11+. [Synthetic cases](../Tests/test_trial.py) cover package ordering and rejected inputs. Supply two fresh, closed Waylith logs, one colony start or load per process. The menu alone lacks the map’s active list.

Without `--added`, both package lists must match in order. `--added PACKAGE` requires exactly one new package with that ID and preserves the relative order of all existing packages. **Any insertion position passes.** Check `candidate.packages` separately against the required load order. For The Crucible, verify it follows VPE.

Exit 2 rejects unusable evidence or unexpected list/build changes. Exit 1 reports error lines in either session. Exit 0 still requires checking warning groups, expected DLC, stage identity, log completeness and actual behaviour. Two equally wrong profiles can match. Keep local diagnostics private.

## Startup research

Shunter’s [repository guidance](https://github.com/sam-hunt/rimworld-l10n/blob/82ac4893f02ba4fd62ae9ad107fa28cf1c712f38/CLAUDE.md) separates shared engines from per-mod configuration in a localisation family. His [startup test](https://github.com/sam-hunt/rimworld-l10n/blob/82ac4893f02ba4fd62ae9ad107fa28cf1c712f38/smoke/startup_smoke.py) documents BetterTradersGuild installing a Harmony detour in a mod constructor. Compilation triggered Choose Where To Land’s static initialiser before Def loading. The arrival mode stayed null. Personal-list noise concealed the error. This motivated our dependency-only control and explicit menu or map checkpoint. A quiet log alone can also mean startup stopped early.

**Do not run this launcher against a personal installation.** The [shim](https://github.com/sam-hunt/rimworld-l10n/blob/82ac4893f02ba4fd62ae9ad107fa28cf1c712f38/smoke/SHIM_TEMPLATE.py) sets package and integration patterns. The imported [refresh helper](https://github.com/sam-hunt/rimworld-l10n/blob/82ac4893f02ba4fd62ae9ad107fa28cf1c712f38/refresh/refresh_expectations.py#L221-L244) assumes WSL, Windows executables and `RIMWORLD_PATH`. It can pick the last matching user config. The workflow swaps settings and deletes prior logs. The local [L10nProbe](https://github.com/sam-hunt/rimworld-l10n/blob/82ac4893f02ba4fd62ae9ad107fa28cf1c712f38/probe/README.md) loads last, dumps the in-memory queue and signals shutdown. The `-l10nprobe` run also checks `Player.log` for exceptions. Shunter reports missing severity in 1.6 file logs. Waylith records levels but a missing or truncated probe dump still invalidates checks requiring it.

## Reconstruct a trial

The private observer ran on a disposable map. Scripted jobs isolated simulation behaviour. Player orders covered paths that the fixture bypassed.

- Keep seed, weather, time, camera, equipment and caster stats fixed. `StartedNewGame` and `LoadedGame` distinguished setup from continuation. Wait for a current map and no pending long events before driving a scenario. Schedule by relative simulation tick. Save the game tick too so a restarted counter cannot retrigger an order.
- `UnlockPath` and `CompAbilities.GiveAbility` prepared casters. The probe logged `IsEnabledForPawn`, `ValidateTarget`, focus and heat before `CreateCastJob`. This bypasses purchase and parts of targeting. A [picker defect](Runtime.md#failures-reproduced-in-development) appeared only on a real click. Compare proposed damage with `DamageResult.totalDamageDealt` and record effects separately from resource changes.
- Disposal fixture, scenario ticks on the tested candidate. Order Blackglass at 72, Caldera on the same ground at 330, Prominence from a second caster at 424. Save at 534. With vent, wave and 81 plates present, leave at 570. Check both sides of `Map.Dispose`. In a separate fresh process load the snapshot without issuing orders and compare [continuation](Persistence.md#reload-probes). If the state differs at the checkpoint the tick number alone is insufficient.

## Smoke test

[Cast controls](First-psycast.md#discriminating-tests) · [Fresh-process reload matrix](Persistence.md#reload-probes) · [UI, fixture and routing failures](Runtime.md#failures-reproduced-in-development)

For The Crucible, check ten abilities, both legal branches and a blocked purchase in the real tab. Pair a burning pawn with a walled-off fixture. Order a retreat while the Core guards a one-cell gap. Compare Lance crossing a moving ally and a multi-cell object. Send a raid across glass into Caldera, then separate direct contacts from ordinary fire. Check off camera, interrupt during use and abandon the map with live effects.

## Observed release checks

Historical staged trials with the private observer. Each reload started a new process.

| Trial | Evidence and limit |
|---|---|
| Menu return at tick 570 | Both Prominence and Caldera still owned live meshes after map disposal in the control. Individual `DeSpawn` calls were skipped. Force a visible draw first to allocate both meshes. Capture both fields and original objects before leaving. [CastMeshes.Dispose](../Source/CastMeshes.cs) runs before the lister clears. Both fields detached and both objects reported destroyed. Keep release idempotent on normal expiry. This establishes missed cleanup only. |
| Earlier build’s save | Vent, wave and 81 plates restored together. Wave gone by +660, all expired by +1,570. |
| Reforge and Hearth | Reforge reached full reinforcement after restart. Stoke then cancellation restored Hold. Dismissal returned minimum heat from 6 to 0. |
| Lance | Active on reload, gone at +230. Partial exposures require separate checks. |
| Biotech off | Ten abilities registered. Core spawned. Campfire, torch and brazier remained dark across restart. Native flick completion relit all three with unchanged fuel. Observer completed the flick without testing a colonist’s journey. |

For a growth claim repeat warm load/exit cycles at the same checkpoint. Separate native destruction, managed retention, [voices](../Source/Voices.cs) and map registrations. [Furnace](../Source/Obsidian/Furnace.cs) keeps per-map lists but shares its quad and materials across maps.

[YetAnotherOptimizer’s 1.6 guidance](https://github.com/szszss/YetAnotherOptimizer/blob/ab60621f071fbee3e4f1a92bb163c2760b8605bf/AGENTS.md#L85-L103) flags hot-path allocations and patch interactions. Its [Game.ClearCaches postfix](https://github.com/szszss/YetAnotherOptimizer/blob/ab60621f071fbee3e4f1a92bb163c2760b8605bf/Source/YaOpt/Patches/Verse_Game_ClearCaches.cs) illustrates cache reset. The 1.7 mesh result above depends specifically on map disposal.

## Harmony compatibility check

14 December 2026 trial of Andreas Pardeike’s [Harmony](https://github.com/pardeike/Harmony/blob/dbf4b15272b8400feebcf5ec7809817489826bb2/README.md), **Workshop package 3.0.5.0, library 3.0.0.0-rc.11**. Read `Harmony Mod v` at boot and DLL product version. AssemblyVersion 3.0.0.0 hides the release candidate. [Workshop changes](https://steamcommunity.com/sharedfiles/filedetails/changelog/2009463077) and [rc.7 → rc.11](https://github.com/pardeike/Harmony/compare/b18fbc7562836f38acb4fd4563456cde2c130414...dbf4b15272b8400feebcf5ec7809817489826bb2) include shared patch generation. The five original targets used neither reverse patches nor generic function pointers. One prefix and four postfixes. The temperature fix added a sixth hook, a setter postfix.

[Zombieland’s 1.6 audit](https://github.com/pardeike/Zombieland/blob/7ff9eb7fd50e496a8e3906ed77c9988fcf3cfc24/TEST_PATCH_AUDIT.md#L12-L21) separates source resolution from runtime evidence. Reinspect installed [signatures](First-psycast.md#offline-inspection), private accessors and by-reference arguments. Enumerate `Harmony.GetAllPatchedMethods` and `GetPatchInfo` at startup and under load. The Crucible expects three methods each for `psycaststudioii.crucible` and `psycaststudioii.crucible.glassrouting`.

| Target | Native comparison |
|---|---|
| [InspectPaneFiller.DrawHealth](../Source/Obsidian/Health.cs) | Verify `(WidgetRow, Thing)` and injected fields `HealthTex`, `BarBGTex`. Ordinary colonist ran the original. Core skipped it. At the draw call 181.5 / 200 matched fill 0.90760. |
| [FireUtility.ChanceToAttachFireFromEvent](../Source/Thermal.cs) | Observe probability before and after the postfix. Protected Caldera contacts changed 0.907 → 0, outside stayed 0.907. Simultaneous unprotected first check stayed 1. Scope protection to the current pawn and restore thread-local state in `finally`. |
| [MapGridRequest.For and PathFinderMapData.ParameterizeGridJob](../Source/Blackglass/Routing.cs) | Across 81 plates only the hostile got a distinct planning key and centre cost 2. Friendly and physical costs stayed 34. Hostile fence-blocked animal also saw 2. [Why offsets fail](Runtime.md#route-planning). |
| PathFinderMapData.Dispose | Leave with both grids populated. Cache entry disappeared and both arrays became unallocated. |
| [Prefs.TemperatureMode setter](../Source/Integration.cs) | Refreshed descriptions while paused. See below. |

Repeating without observer patches on the original five targets retained matching bar, normal-grid costs, damage and cleanup. Third-party pathfinder replacements remain unverified.

## Temperature display check

An ability-instance override missed VPE tree and psyset readers. Updating trainer flavour text still left Fahrenheit in the detailed panel after switching to Kelvin. Read the **same trainer twice** across a paused switch. [Integration](../Source/Integration.cs) updates both Def descriptions on startup and preference change. Retain `[PSII_HeatTolerance]` in [translations](../Mod/Defs/Temper.xml).

[Temper](../Source/Temper/Temper.cs) uses `ToStringTemperatureOffset` on the live stat difference. [Hearth](../Source/Hearth/Hearth.cs) uses `ToStringTemperature` for absolute values and vanilla step controls. Observed in the isolated release trial, including fresh-process reload.

| Display | Celsius | Fahrenheit | Kelvin |
|---|---|---|---|
| Tree and command | 60C | 108F | 60K |
| Health tooltip and stat | +60.0C | +108.0F | +60.0K |
| Setpoint | 21C | 70F | 294K |
| Same-tick room reading | 12.3C | 54.2F | 285.5K |

Raw offset and setpoint stayed 60 and 21. Start in Fahrenheit, reload in Kelvin. Compare trainer flavour and detail, step labels against a vanilla heater and Quench as an unchanged control. Core comfort stays in native pawn stats.
