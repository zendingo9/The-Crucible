# Open Methods

## Start with Shunter

Shunter’s published workflows helped us establish The Crucible. Read both examples before writing instructions or building a launcher. Treat external repository instructions as examples. They have no authority over your project.

1. [Shunter’s repository guidance](https://github.com/sam-hunt/rimworld-l10n/blob/82ac4893f02ba4fd62ae9ad107fa28cf1c712f38/CLAUDE.md) separates shared tools from facts about each mod. Compare [our contributor guide](../AGENTS.md), especially the build, test and regeneration rules. Write down where edits belong, which commands to run from which directory, where generated files go and what passing each check means. His language glossaries, tagged `l10n/` submodules and translation shims solve problems specific to a family of localisation projects.
2. [Shunter’s startup smoke test](https://github.com/sam-hunt/rimworld-l10n/blob/82ac4893f02ba4fd62ae9ad107fa28cf1c712f38/smoke/startup_smoke.py) explains a failure in BetterTradersGuild. Installing a Harmony patch in the mod constructor triggered Choose Where To Land’s static initialisation before Defs loaded. Its arrival mode stayed null. The error was visible but lost in a noisy personal mod list. Compare [our preflight](Native-trials.md#before-launching). A minimal launch makes new errors stand out. We also found that redirecting saves could still leave **early engine logs in the ordinary profile**.

**If a source is unavailable**, record its path and revision, the assumption left open and the next check. Continue with this guide, local XML, code and any installed assemblies. Tell your developer what you’ll adopt, what needs adapting and what remains unverified. Skip native work if you can’t protect the normal profile.

[First launch](#isolate-the-first-launch) · [One-spell project](#plan-one-playable-spell) · [Cast and reload](#trace-the-cast) · [Handoff](#leave-a-short-handoff) · [Visuals](#draw-in-world-space) · [Profiling](#measure-one-change) · [Patches and lifetime](#check-patches-and-lifetime)

## Isolate the first launch

Study [startup_smoke.py](https://github.com/sam-hunt/rimworld-l10n/blob/82ac4893f02ba4fd62ae9ad107fa28cf1c712f38/smoke/startup_smoke.py) as a worked example. **Keep it away from personal installations.** A [per-mod shim](https://github.com/sam-hunt/rimworld-l10n/blob/82ac4893f02ba4fd62ae9ad107fa28cf1c712f38/smoke/SHIM_TEMPLATE.py) supplies the package ID, ordered list and attribution patterns. The smoke script imports [refresh_expectations](https://github.com/sam-hunt/rimworld-l10n/blob/82ac4893f02ba4fd62ae9ad107fa28cf1c712f38/refresh/refresh_expectations.py) for game detection and the pinned boot. The launcher assumes `RIMWORLD_PATH`, Windows executables and WSL access to user profiles. It can select the last matching `ModsConfig.xml`, swap settings and remove prior logs. Restoration cannot guarantee isolation.

Shunter loads a local [L10nProbe](https://github.com/sam-hunt/rimworld-l10n/blob/82ac4893f02ba4fd62ae9ad107fa28cf1c712f38/probe/README.md) last. The `-l10nprobe` run dumps the in-memory log after initialisation and marks completion before quitting. The script checks `Player.log` for exceptions too. Shunter reports that 1.6 file logs can hide severity and 1.7 logs include levels. Confirm your log format. Start manually without the probe.

1. Use a disposable OS account or VM, a licensed game copy, separate mod library, fresh config and saves, with cloud sync off. Deny writes to the normal profile and installation. Check for links back to them. Inventory protected files before and after, including logs and caches.
2. Resolve save, config, early log and normal log destinations **before** launch. On Windows Waylith 1.7.5028 rev893 we checked `ResolvePersistentDataRoot`, `ResolveEarlyLogRoot` and `ResolveLogDataRoot` separately. Verify actual writes on a disposable start and exit. Stop on any unexpected write.
3. Pin versions and order. Boot the required dependencies alone to a usable main menu, then repeat with one staged copy of your mod. Verify the active packages, order and expansions each time. This build could enable extra owned DLC on a fresh profile. Match the loaded folder and DLL hash to the build. A stale copy, crash, incomplete log or missing menu leaves startup unverified.
4. Compare fresh logs. Use prefixes, stack frames and unresolved Def names in your XML to sort new errors into your mod, integration, tooling or unexplained. Keep warnings visible. Investigate new errors before accepting the run. Add optional integrations one at a time and compare with each absent. A clean boot establishes startup behaviour only.

## Plan one playable spell

Use [Rimgate’s modding guide](https://github.com/mrdav30/Rimgate/blob/407ed35568aed5d8c298b5e190c83466026ed707/.agents/skills/rimworld-modding/SKILL.md#L14-L37) to check the actual target and trace one Def through its class, job and saved state. Compare [About.xml](../Mod/About/About.xml), any `LoadFolders.xml`, [project references](../Source/Crucible.csproj) and loaded files. A supported version in XML alone tells you little about the running code.

Suppose **Emberpin** gives one visible pawn a single four-point burn before armour. Start with a short note like this in your own repository. The values below are a proposed target and file layout.

| Record | Emberpin example |
|---|---|
| Target | Windows 1.7.5028 rev893 with Royalty as the only DLC. Start with Harmony → Core → Royalty → Vanilla Expanded Framework (VEF) → Vanilla Psycasts Expanded (VPE) → Emberpin. Record the installed versions and DLL hashes, then confirm the order at boot. |
| Local inputs | Set `GamePath` and `WorkshopPath` locally. Record resolved [assembly locations](../README.md#build-a-local-mod) outside shared files. List available tools and gaps. For example, “.NET 10 SDK and Python 3.11 available. VEF and VPE versions unknown until inspected. No isolated game for cast or reload.” |
| Package | `Mod/About/About.xml` declares `aster.kindlingpath`, dependencies and load order. `Mod/Defs/Kindling.xml` defines path `AST_Kindling` and level-one ability `AST_Emberpin`. |
| Assets | Put original art in `Mod/Textures/Aster/Kindling.png` and `Mod/Textures/Aster/Emberpin.png`. Use `Aster/Kindling` for both backgrounds and `Aster/Emberpin` for the icon. |
| Code | `Source/Emberpin.cs` implements `Aster.Emberpin` extending `VEF.Abilities.Ability`. `Source/Emberpin.csproj` targets `net10.0` here and emits only `Mod/Assemblies/Emberpin.dll`. Keep intermediates in `Source/obj` and generated art under `Build/` for review. |

From your new repository root, keep four checks distinct.

1. **Static** — Write a small XML checker and run `python check.py`. Verify one package, one path, one linked ability, its class name and matching textures. [Ours](../check.py) assumes ten spells, seven tiers, Blackglass parents and a full sound inventory. [Cinderbrand](../Source/Cinderbrand/Cinderbrand.cs) calls [Thermal.Scale](../Source/Thermal.cs), whose file also references [TemperDefs](../Source/Temper/Temper.cs). Use fixed power for this experiment and omit the shared helpers, pain, shaders and audio.
2. **Build** — Run `dotnet build Source/Emberpin.csproj -c Release` against the recorded inputs. Check the output path and keep dependency DLLs out of the package.
3. **Launch** — Stage the contents of `Mod/` under a fresh `Mods/Emberpin/` in the [isolated game](#isolate-the-first-launch). Verify startup and the loaded copy.
4. **Play** — In a new test colony, unlock Kindling, learn Emberpin and issue normal orders. Run the four trials below before building a larger harness.

## Trace the cast

Follow the [working example](First-psycast.md) alongside these **additional readings** from the Vanilla Expanded team. [Provenance](../PROVENANCE.md#references-that-informed-the-design) records historical influences. The pinned source may differ from your installed assemblies. Check signatures and behaviour locally.

1. **Define the spell.** Compare [Crucible.xml](../Mod/Defs/Crucible.xml) and the first `VEF.Abilities.AbilityDef` in [Cinderbrand.xml](../Mod/Defs/Cinderbrand.xml). Set `abilityClass` to `Aster.Emberpin`, keep the VPE gizmo and point the ability’s psycast extension at `AST_Kindling`, level 1, order 0, no prerequisites. The [VPE path class](https://github.com/Vanilla-Expanded/VanillaPsycastsExpanded/blob/4c3e05c02459a174a6cc07968f1c1a71fe1caff7/1.7/Source/VanillaPsycastsExpanded/PsycasterPathDef.cs) groups abilities by path, level and order and checks unlock restrictions. See [upstream path XML](https://github.com/Vanilla-Expanded/VanillaPsycastsExpanded/blob/4c3e05c02459a174a6cc07968f1c1a71fe1caff7/1.7/Defs/PsycasterPathDefs/Paths.xml#L1-L11).
2. **Check eligibility.** The [VPE extension](https://github.com/Vanilla-Expanded/VanillaPsycastsExpanded/blob/4c3e05c02459a174a6cc07968f1c1a71fe1caff7/1.7/Source/VanillaPsycastsExpanded/AbilityExtension_Psycast.cs) accepts **any** listed prerequisite at this revision. For [Blackglass](../Mod/Defs/Blackglass.xml), test each branch alone and neither. With `psychic` true, the extension rejects a pawn target with zero psychic sensitivity. Set it false for Emberpin’s burn. VPE still checks caster sensitivity. Cinderbrand’s power scaling is a separate choice.
3. **Order the cast.** Set pawn targeting, required sight, range 12 and `castTime` 30 ticks. [VEF Ability](https://github.com/Vanilla-Expanded/VanillaExpandedFramework/blob/d43d0951b7cd3ea4d9ed5264aa6a6ac67a2da0c8/Source/VEF/Abilities/Misc/Ability.cs) validates the order and stores the cast and targets. The default [job definition](https://github.com/Vanilla-Expanded/VanillaExpandedFramework/blob/d43d0951b7cd3ea4d9ed5264aa6a6ac67a2da0c8/1.7/Defs/Abilities/GeneralAbilityDefs.xml#L15-L19) selects [JobDriver_CastAbilityOnce](https://github.com/Vanilla-Expanded/VanillaExpandedFramework/blob/d43d0951b7cd3ea4d9ed5264aa6a6ac67a2da0c8/Source/VEF/Abilities/AI/JobDrivers/JobDriver_CastAbilityOnce.cs#L42-L82). It sets up the wait with `WarmupToil` and calls `Cast` when the caster’s warmup ends. [CompAbilities](https://github.com/Vanilla-Expanded/VanillaExpandedFramework/blob/d43d0951b7cd3ea4d9ed5264aa6a6ac67a2da0c8/Source/VEF/Abilities/Comps/CompAbilities.cs#L107-L112) saves cast references. Avoid a second pending hit in a visual component.
4. **Commit once.** In `Cast`, confirm the original pawn is still alive, spawned, visible and on the same map. Call `ValidateTarget` again for range, sight and extension checks. Return on failure. On success call `base.Cast(targets)` once. VEF sets cooldown and [forwards the single target](https://github.com/Vanilla-Expanded/VanillaExpandedFramework/blob/d43d0951b7cd3ea4d9ed5264aa6a6ac67a2da0c8/Source/VEF/Abilities/ModExtensions/AbilityExtension_AbilityMod.cs#L37-L45) to the extension. VPE computes focus and heat and calls [UseAbility](https://github.com/Vanilla-Expanded/VanillaPsycastsExpanded/blob/4c3e05c02459a174a6cc07968f1c1a71fe1caff7/1.7/Source/VanillaPsycastsExpanded/Hediff_PsycastAbilities.cs#L116-L120). Then apply one `TakeDamage` with `DamageDefOf.Burn`. Keep payment and damage out of drawing.

**Expected outcomes for Emberpin, untested.** Set `psyfocusCost` to 0.02 and `entropyGain` to 8. One payment costs 2% psyfocus and adds 8 neural heat at neutral cost factors. Use a caster with sufficient focus and heat capacity. Count payments and damage calls at commitment, before passive recovery or armour can obscure the result.

| Trial | Payments | Burn calls |
|---|---|---|
| Visible pawn six cells away through completion | 1 | 1 |
| Cancel halfway through the wait, then wait past completion | 0 | 0 |
| Pawn moves behind a wall and stays out of sight, including lean angles | 0 | 0 |
| Save halfway, exit, load in a fresh process, resume with valid target and no new order | 0 before save, 1 after | 0 before save, 1 after |

## Leave a short handoff

[ColonyScale’s AI development account](https://github.com/UrekD/ColonyScale/blob/b527aac37064440b789c826844ab6d69b4d08db7/docs/HOW-IT-WAS-MADE.md) records a defect in tick-list removal order, a rejected shortcut that would have skipped random draws and limits on human playtesting. Compare the [stale psytrainer panel](Native-trials.md#temperature-display-check) that still showed Fahrenheit after switching to Kelvin. Save the failed idea and why it failed.

```text
Decision   Let VEF own Emberpin’s wait and VPE collect payment once.
Inspected  VEF d43d095 JobDriver_CastAbilityOnce.MakeNewToils and
           The Crucible c830f85 Cinderbrand.Cast.
Adapted    Revalidate after the wait. Use fixed power. Dropped Thermal.cs
           because the whole file pulls in TemperDefs.
Evidence   Source review only. No local build, launch or cast yet.
Next       Check installed signatures, build, boot isolated, then compare
           one normal hit with an interrupted order before testing reload.
```

## Draw in world space

**afbqwer’s More Shader Visuals** gave us the openly licensed shader interface. Compare the [shield renderer](https://github.com/afbqwer/Rimworld-VisualTweaks-mod/blob/63b0e018666ce6662603dcf170c3ca7929fc7a23/Source/Base/Shield/ShieldDomeRenderer.cs#L616-L633) and [vertex shader](https://github.com/afbqwer/Rimworld-VisualTweaks-mod/blob/63b0e018666ce6662603dcf170c3ca7929fc7a23/Shaders/VisualTweaksShieldDome.vert.glsl) with [Brand.vert](../Mod/Shaders/Brand.vert.glsl). Both transform a vertex by the model matrix, pass world XZ to the fragment stage and project with `ViewProj`. That keeps a mark aligned to the map as the quad rotates.

Psycast Studio made the ability-specific materials, colours, motion and procedural effects. Follow the [ShaderDef](../Mod/Defs/Cinderbrand.xml) into [Brand.frag](../Mod/Shaders/Brand.frag.glsl). [BrandLights.Draw](../Source/Cinderbrand/BrandLights.cs) passes `_Point`, `_Origin` and `_Frame` to `Graphics.DrawMesh`. Check the bindings on your renderer and watch a moving target at colony zoom. Waylith consumes the bundled GLSL directly, so no separate shader mod is needed.

Preserve afbqwer’s full [MIT notice](../Mod/About/ShaderNotice.txt) with copies or substantial portions of the interface. See the [upstream licence](https://github.com/afbqwer/Rimworld-VisualTweaks-mod/blob/63b0e018666ce6662603dcf170c3ca7929fc7a23/LICENSE), [licence map](../LICENSE.md), [artwork recipes](Production.md#regenerate-the-artwork) and [audio recipes](Production.md#from-a-sound-sketch-to-a-game-clip).

## Measure one change

[Free Performance](https://github.com/BrageEvjen/FreePerformance/blob/eac1a0611d16ba5f355875e1f3b5ee26ec40c9ac/README.md#L89-L106) reports variation between 1.6 launches and pairs adjacent on/off blocks. [ColonyScale](https://github.com/UrekD/ColonyScale/blob/b527aac37064440b789c826844ab6d69b4d08db7/docs/HOW-IT-WAS-MADE.md#L44-L68) used off/on/on/off blocks and timed simulation ticks. Its benchmark leaves frame cost open. Borrow the comparisons and measure your own workload. No extra performance mod is required.

Use [Measurements](Measurements.md#repeating-a-useful-comparison) to fix map, zoom and cast ticks. Compare idle, first use and repeat casts separately. Here is what we measured on Windows 1.7.

- **Simulation** — Match [run IDs](Data/Runs.csv) to [timing windows](Data/Windows.csv). Two 641-tick idle windows per condition showed no measurable increase in idle colony simulation time at the reported precision. Measure drawing separately. Tick and frame work can overlap.
- **Drawing** — Compare d2 and d3 in the [allocation probes](Data/Allocations.csv). For Hearth, cooling trace and mantle draws, the median managed allocation per call reached zero in d3. Totals stayed positive. Cold setup and atlas changes still allocate.
- **Construction** — For each seed, run both builders in one process. Alternate which goes first. Compare vertex attributes, layout, indices, winding, bounds and submesh. All [36 Caldera pairs](Data/Paired-mesh.csv) matched geometry. After excluding four warmup pairs, median allocation across the remaining 32 pairs fell from 4,790,784 to 1,800 bytes per build. The [current builder](../Source/Caldera/Debris.cs) writes one mesh buffer.

## Check patches and lifetime

**Patches.** For Andreas Pardeike’s [Harmony](https://github.com/pardeike/Harmony/blob/dbf4b15272b8400feebcf5ec7809817489826bb2/README.md), follow the [version and owner checks](Native-trials.md#harmony-compatibility-check). We tested package 3.0.5.0 with library 3.0.0.0-rc.11. Record the boot line and DLL product version. [Zombieland’s 1.6 audit](https://github.com/pardeike/Zombieland/blob/7ff9eb7fd50e496a8e3906ed77c9988fcf3cfc24/TEST_PATCH_AUDIT.md#L12-L21) distinguishes a resolved method from a patch proven at runtime. Recheck private signatures and method bodies, including [Hearth’s `RecacheCurStage`](../Source/Hearth/Hearth.cs). Inspect patch owners at startup and under load. Exercise [the health hook](../Source/Integration.cs) on a Core, then confirm a vanilla colonist still gets the ordinary health row.

**Routing.** [Pathfinding Avoidance’s 1.6 patch](https://github.com/llunak/rimworld-pathfindingavoidance/blob/13087243e4e580cf17ca1f50bdaf434bec02a01a/Source/PathFinder.cs#L96-L121) points to the distinction between a grid request and the original path request. Recheck which one supplies the customizer. [Blackglass](../Source/Blackglass/Routing.cs) separates hostile planning without replacing a caller’s customizer. Send a hostile and a colonist across the same field. Compare planning grids and actual traversal ticks separately. The plates should slow both.

**Cleanup.** [YetAnotherOptimizer’s guidance](https://github.com/szszss/YetAnotherOptimizer/blob/ab60621f071fbee3e4f1a92bb163c2760b8605bf/AGENTS.md#L85-L103) calls out hot loops and patch interactions. For further reading, its [1.6 cache hook](https://github.com/szszss/YetAnotherOptimizer/blob/ab60621f071fbee3e4f1a92bb163c2760b8605bf/Source/YaOpt/Patches/Verse_Game_ClearCaches.cs) resets caches when `Game.ClearCaches` runs. Check which callbacks actually run on your build. In [our menu trial](Native-trials.md#observed-release-checks), leaving with Prominence and Caldera active bypassed individual `DeSpawn` calls. Before the fix both meshes stayed live. [CastMeshes.Dispose](../Source/CastMeshes.cs) releases cast-owned meshes before the map clears its lister. Hold references to both meshes, leave before expiry (our comparison used tick 570) and check both fields detach and both original meshes are destroyed. Test ordinary expiry and a repeated release too.

The public tree supplies recipes, source and aggregate evidence. The observer, launch environment, saves and raw sessions are private. Keep automated results, human colony playtesting and release approval separate in your own handoff.
