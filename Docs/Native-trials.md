# A useful native test in a disposable colony

Target a specific installed build. The observations below are from the Windows Waylith renderer in RimWorld 1.7.5028 rev893. Recheck private APIs and paths on another version. [Build instructions](../README.md) list the required mods.

## Before launching

Start with [Shunter’s startup test and our isolation checks](Open-methods.md#isolate-the-first-launch) before automating a launch.

Use a licensed test installation in a disposable OS account or isolated virtual machine with its own profile. Keep the ordinary profile inaccessible for writes. Copy required dependencies into the test library. Never stage by changing the live mod list. Reject links or junctions back into the ordinary installation. Use a fresh seed, no cloud synchronisation and no Workshop publishing credentials.

Check the location of **early boot logs** as well as the save and config folders. In this version a save-data argument alone could leave logs under the normal profile. ResolvePersistentDataRoot, ResolveEarlyLogRoot and ResolveLogDataRoot are separate places to check. Verify a disposable start and exit before building a test suite. Compare a before/after inventory of protected directories, including logs and caches. Stop on unexpected writes.

Record the loaded build, active packages, mod hash, map seed, camera, time of day, equipment, caster stats and order ticks. Confirm the active expansions after first start. In a fresh profile, an empty remembered expansion list allowed additional owned DLC to be enabled. A successful run with that list would not establish the advertised minimum.

## Smoke test

1. Use only Core, Royalty and the declared dependencies. Count ten abilities in the path. Learn Cinderbrand and Quench, then take each branch on a separate pawn. Either final branch ability should allow Blackglass. Check a blocked purchase too.
2. Put a fueled fixture, a burning pawn and a wall in the same courtyard. Compare the two sides of the wall after Quench. Record fuel just after banking and again after a cold reload. A normal flick action should restore the flame. Confirm that a neighbour of the same definition remains lit.
3. Put a Hearth in a furnished room. Change the target, open a door and then dismiss it. Watch the minimum neural heat separately from current heat. A hot caster need not return to zero. Test two anchors, dismiss in reverse order, then repeat after a reload.
4. Send melee opponents through a one-cell door while the summoner retreats. Inspect the Core's Health tab under Guard and Hold. Begin Reforge on a damaged Core, save during the ramp, restart and reload. Switch to Stoke, then cancel. The same defensive order and post should return.
5. Order moving pawns across a Lance and through a glass field. Turn the camera away. Compare otherwise identical ground with and without glass. Record path choice separately from actual traversal ticks. Check beam interruption, a large multi-cell object, targets leaving early and a friendly crossing.
6. Place a glass disk beneath an advancing group. Cast Caldera as they enter. Save with the vent active. Check the second radius and cooling separately. Repeat with Prominence still visible and go straight to the menu. Test map disposal as well as ordinary expiry.

## Observed release checks

These are specific regression checks, not a claim that every scenario above was repeated. A private observer issued normal game orders and inspected live objects. Reopening a save meant starting a new game process.

| Check | Observed |
|---|---|
| Active vent and wave on menu return | On the earlier build both mesh fields still referenced live meshes after disposal. With [the ownership fix](../Source/CastMeshes.cs) both were detached and both original objects reported destroyed. Compare at the same tick, 570, before natural expiry. |
| Earlier build's mid-cast save | Restored both effects and 81 glass plates on the revised build. All had expired by the late check. |
| Core, Anneal and Hearth | Reforge resumed partway through its ramp and reached full reinforcement. Stoke then cancellation restored the prior Hold post. Dismissing one Hearth changed the minimum from six to zero. |
| Lance | The live beam survived a restart and disappeared at the later check. This tests persistence and expiry. It does not measure every partial exposure. |
| Minimum dependencies | Ten abilities registered with Biotech off. A Core spawned. Campfire, torch and brazier stayed dark with the same fuel across a restart. The native flick operation relit all three without removing fuel. The observer completed the flick, so this does not test a colonist's trip to each fixture. |

Separate simulation and presentation. A live beam needs its age, participants and unfinished exposure. A mesh can be rebuilt from the cast. A sound can resume from current state. [Runtime](Runtime.md) points to the different owners. For new work, always include a cancelled cast, an off-camera cast and a return to the menu while the effect is still alive.

## Harmony compatibility check

14 December 2026

**Tested with Workshop Harmony 3.0.5.0, library 3.0.0.0-rc.11**, on Windows RimWorld 1.7.5028 rev893. This is a verified combination, not a new minimum version. The package and library have separate versions. Read the boot line starting with `Harmony Mod v` and the DLL product version. AssemblyVersion alone reads 3.0.0.0 and cannot distinguish release candidates.

The [Workshop changelog](https://steamcommunity.com/sharedfiles/filedetails/changelog/2009463077) lists reverse-patch snapshots and generic function pointers. The [rc.7 to rc.11 comparison](https://github.com/pardeike/Harmony/compare/b18fbc7562836f38acb4fd4563456cde2c130414...dbf4b15272b8400feebcf5ec7809817489826bb2) also touches shared patch generation. The original five gameplay hooks comprise a prefix and four postfixes. The temperature display correction adds one preference setter postfix. None uses a reverse patch. The five target signatures and method bodies inspected in the installed game use no generic function pointers. The pathfinder passes ordinary structures by reference.

To repeat this check after updating Harmony, use a separate test observer. Enumerate Harmony.GetAllPatchedMethods and inspect each owner's prefixes and postfixes with Harmony.GetPatchInfo after startup and again under load. Look for exactly three methods owned by `psycaststudioii.crucible` and three by `psycaststudioii.crucible.glassrouting`. Check the following effects in a running game.

| Target | Native result with the release DLL |
|---|---|
| [Prefs.TemperatureMode setter](../Source/Integration.cs) | Changing display units while paused refreshed Temper and its generated psytrainer. See the [temperature check](#temperature-display-check). |
| [InspectPaneFiller.DrawHealth](../Source/Obsidian/Health.cs) | Selecting a colonist ran the ordinary row. Selecting a Core skipped it. After damage, the custom row showed 181.5 / 200 and its fill matched live integrity at 0.90760. |
| [FireUtility.ChanceToAttachFireFromEvent](../Source/Thermal.cs) | During two Caldera flame contacts, the protected pawn's probability changed from 0.907 to 0. Outside the contact it remained 0.907. An unprotected pawn's first simultaneous check stayed at 1. These are observed inputs on this map, not balance constants. |
| [MapGridRequest.For and PathFinderMapData.ParameterizeGridJob](../Source/Blackglass/Routing.cs) | Send a colonist and hostile towards the same 81-cell field. Only the hostile query received a distinct planning key. Its centre cost returned to the underlying soil cost of 2. The friendly route and physical cell cost stayed at 34. A hostile fence-blocked animal also used 2 on its separate grid. |
| [PathFinderMapData.Dispose](../Source/Blackglass/Routing.cs) | Leave the map with both grids populated. The owner's entry disappeared and both captured grid owners reported their arrays unallocated. |

Check the health bar at its actual draw call. To distinguish immunity from a lucky roll, observe the returned probability immediately before and after the Crucible postfix. Compare the path job's grid with the live cell cost. Repeat without extra probes on the five gameplay targets. The normal-grid repeat retained the matching bar, route costs in the snapshot, damage and cleanup. No runtime compatibility change was needed. These tests do not establish compatibility with third-party pathfinder replacements.

Verified 1.7 `0Harmony.dll` SHA-256 — `14f05294c3d35ea3e45b15e73de5ada2e5ffe61c6a867dcefd07dadcea517981`.

## Temperature display check

Temper's heat tolerance is a **difference**. [TemperDescription](../Source/Temper/Temper.cs) reads the live hediff stat offset and uses `ToStringTemperatureOffset`. [Hearth](../Source/Hearth/Hearth.cs) uses `ToStringTemperature` for absolute room and target readings. Its step controls come from vanilla `CompTempControl`. The Core's comfortable range stays in native pawn stats.

VPE reads the ability description directly in the tree and psysets and copies it into a psytrainer. An ability instance override misses those readers. Keep `[PSII_HeatTolerance]` in translated [Temper text](../Mod/Defs/Temper.xml). [Integration](../Source/Integration.cs) formats both descriptions on startup and after the temperature preference setter runs. An early test changed the trainer's flavour text but left the detailed panel in Fahrenheit after selecting Kelvin. Read the same trainer twice across a switch to catch this cache.

| Observed display | Celsius | Fahrenheit | Kelvin |
|---|---|---|---|
| Temper bonus in the tree and cast command | 60C | 108F | 60K |
| Tempered health tooltip and stat entry | +60.0C | +108.0F | +60.0K |
| Hearth target at 21 Celsius | 21C | 70F | 294K |
| Room at the same paused tick | 12.3C | 54.2F | 285.5K |

In the isolated 1.7.5028 test, start in Fahrenheit, inspect the unlock tooltip, learn Temper, cast Hearth and Temper and save with both active. Pause and cycle through Kelvin, Celsius and Fahrenheit. Repeat after loading in a fresh process starting in Kelvin. The tree tooltip, learned ability, command and both psytrainer descriptions updated at the same simulation tick. The raw offset stayed at 60 and the setpoint at 21. The adjustment labels matched a vanilla heater. The other control ability, Quench, kept its original description.
