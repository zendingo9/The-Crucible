# First psycast · registration to payment

The Vanilla Expanded links are source snapshots. Recheck dispatch against the installed DLLs. [Rimgate’s target checks](https://github.com/mrdav30/Rimgate/blob/407ed35568aed5d8c298b5e190c83466026ed707/.agents/skills/rimworld-modding/SKILL.md#L14-L37) apply when About.xml, LoadFolders.xml, build references and the loaded assembly disagree.

## Offline inspection

[Inspect](../Tools/Inspect/) is independent of the mod. .NET 10 SDK, no packages. Run from this checkout on trusted local files. It reads metadata without executing the target. After [building](../README.md#build-a-local-mod), substitute your staged root and DLL for `Mod Crucible.dll`.

```powershell
dotnet run --project Tools/Inspect -- path Mod Crucible.dll
$vef = Join-Path $env:WorkshopPath '2023507013/1.7/Assemblies/VEF.dll'
$vpe = Join-Path $env:WorkshopPath '2842502659/1.7/Assemblies/VanillaPsycastsExpanded.dll'
dotnet run --project Tools/Inspect -- api $vef VEF.Abilities.Ability Cast
dotnet run --project Tools/Inspect -- il $vpe Hediff_PsycastAbilities UseAbility
dotnet run --project Tools/Inspect -- il $vef 'VEF.Abilities.JobDriver_CastAbilityOnce+<MakeNewToils>d__5' MoveNext
```

- `path ROOT DLL_NAME` resolves explicit local VPE path and prerequisite names in `ROOT/Defs` and each public concrete `abilityClass` in `ROOT/Assemblies/DLL_NAME` through local bases to VEF’s Ability. One DLL, self-contained paths. No XML patching, inherited fields, third-party base chains, gizmo or asset validation. A binding proves the type exists, leaving API compatibility and runtime resolution open. A typo in `abilityClass` passed [check.py](../check.py). [Synthetic controls](../Tests/verify_inspector.py) run with `python -B Tests/verify_inspector.py` without RimWorld.
- `api DLL TYPE [NAME_FRAGMENT]` shows declared fields, signatures and nested types. `il DLL TYPE METHOD` prints all exact overloads. Use qualified names on ambiguity. Keep dumps private. Verify assembly, file and product version separately. [This VEF](Data/Inputs.json) reports assembly **1.1.7.0** and file **1.1.9.0**.
- On the inspected 1.7 build, `JobDriver_CastAbilityOnce.MakeNewToils` only creates an iterator. Follow `+<MakeNewToils>d__5.MoveNext` to `WarmupToil` and the `ldftn` callback `+<>c__DisplayClass5_0.<MakeNewToils>b__2`. The two `Cast` sites are mutually exclusive. Rediscover generated names after updates.

## Registration and progression

- [Path](../Mod/Defs/Crucible.xml) → [Cinderbrand’s first AbilityDef](../Mod/Defs/Cinderbrand.xml). For this VPE integration set `abilityClass` to the full type, use the VPE command and assign `AbilityExtension_Psycast.path`. [PsycasterPathDef.ResolveReferences](https://github.com/Vanilla-Expanded/VanillaPsycastsExpanded/blob/4c3e05c02459a174a6cc07968f1c1a71fe1caff7/1.7/Source/VanillaPsycastsExpanded/PsycasterPathDef.cs#L88-L125) finds abilities by extension, groups by level and sorts by order. An empty path reaches `Max` before the empty check. [Path XML](https://github.com/Vanilla-Expanded/VanillaPsycastsExpanded/blob/4c3e05c02459a174a6cc07968f1c1a71fe1caff7/1.7/Defs/PsycasterPathDefs/Paths.xml#L1-L11) supplies tab and backgrounds. Single-item rows centre automatically. Use `spaceAfter` for a gap, never a dummy ability.
- [PrereqsCompleted](https://github.com/Vanilla-Expanded/VanillaPsycastsExpanded/blob/4c3e05c02459a174a6cc07968f1c1a71fe1caff7/1.7/Source/VanillaPsycastsExpanded/AbilityExtension_Psycast.cs#L37-L56) accepts **any** listed parent. Recursive grants traverse **all** parents. Test actual purchases with developer bypass disabled. [Blackglass](../Mod/Defs/Blackglass.xml) passed with Anneal alone or Lance alone and failed with neither. Path locks are separate.
- [VPE target validation](https://github.com/Vanilla-Expanded/VanillaPsycastsExpanded/blob/4c3e05c02459a174a6cc07968f1c1a71fe1caff7/1.7/Source/VanillaPsycastsExpanded/AbilityExtension_Psycast.cs#L184-L206) rejects a zero-sensitivity pawn when `psychic` is true. Cinderbrand sets it false and scales power from the **caster**. Zero caster sensitivity still blocks activation.
- For an independent spell, change package, Def, namespace and assembly identities. Keep only the path, one ability, required art and one subclass. [Cinderbrand](../Source/Cinderbrand/Cinderbrand.cs) pulls in BrandLights, pain and [Thermal](../Source/Thermal.cs), which references [TemperDefs](../Source/Temper/Temper.cs). Fixed power needs none of those. [check.py](../check.py) hardcodes seven tiers, ten abilities, branch parents, dynamic textures and the complete sound inventory.

## Order and commitment

1. [Ability.CreateCastJob → StartAbilityJob](https://github.com/Vanilla-Expanded/VanillaExpandedFramework/blob/d43d0951b7cd3ea4d9ed5264aa6a6ac67a2da0c8/Source/VEF/Abilities/Misc/Ability.cs#L417-L452) checks extension `Valid`, runs `PreCast` and stores the cast and targets. The caravan branch calls `Cast` directly. This trace assumes a spawned caster. [VPE IsEnabledForPawn](https://github.com/Vanilla-Expanded/VanillaPsycastsExpanded/blob/4c3e05c02459a174a6cc07968f1c1a71fe1caff7/1.7/Source/VanillaPsycastsExpanded/AbilityExtension_Psycast.cs#L63-L116) is reached through `Valid` at order time. It checks focus, heat and channel state.
2. [VFEA_UseAbility](https://github.com/Vanilla-Expanded/VanillaExpandedFramework/blob/d43d0951b7cd3ea4d9ed5264aa6a6ac67a2da0c8/1.7/Defs/Abilities/GeneralAbilityDefs.xml#L15-L19) → [JobDriver_CastAbilityOnce.MakeNewToils](https://github.com/Vanilla-Expanded/VanillaExpandedFramework/blob/d43d0951b7cd3ea4d9ed5264aa6a6ac67a2da0c8/Source/VEF/Abilities/AI/JobDrivers/JobDriver_CastAbilityOnce.cs#L42-L82). Refresh warning marks from `WarmupToil` so interruption stops them. Anchor the hit to the impact cell when the pawn moves. [CompAbilities](https://github.com/Vanilla-Expanded/VanillaExpandedFramework/blob/d43d0951b7cd3ea4d9ed5264aa6a6ac67a2da0c8/Source/VEF/Abilities/Comps/CompAbilities.cs#L107-L112) scribes cast references. A second pending strike in the renderer can replay after interruption or reload.
3. In `Cast`, resolve the original pawn again. Check life, map, visibility, [range and sight](https://github.com/Vanilla-Expanded/VanillaExpandedFramework/blob/d43d0951b7cd3ea4d9ed5264aa6a6ac67a2da0c8/Source/VEF/Abilities/Misc/Ability.cs#L791-L830), then power. `ValidateTarget` does **not** repeat the caster affordability test in these sources. For a strict abort policy recheck the caster before base. Cinderbrand itself rechecks the target and power only.
4. [base.Cast(targets)](https://github.com/Vanilla-Expanded/VanillaExpandedFramework/blob/d43d0951b7cd3ea4d9ed5264aa6a6ac67a2da0c8/Source/VEF/Abilities/Misc/Ability.cs#L535-L556) sets cooldown and dispatches extensions. The [single-target overload](https://github.com/Vanilla-Expanded/VanillaExpandedFramework/blob/d43d0951b7cd3ea4d9ed5264aa6a6ac67a2da0c8/Source/VEF/Abilities/ModExtensions/AbilityExtension_AbilityMod.cs#L37-L45) forwards to [VPE Cast](https://github.com/Vanilla-Expanded/VanillaPsycastsExpanded/blob/4c3e05c02459a174a6cc07968f1c1a71fe1caff7/1.7/Source/VanillaPsycastsExpanded/AbilityExtension_Psycast.cs#L118-L125). [UseAbility](https://github.com/Vanilla-Expanded/VanillaPsycastsExpanded/blob/4c3e05c02459a174a6cc07968f1c1a71fe1caff7/1.7/Source/VanillaPsycastsExpanded/Hediff_PsycastAbilities.cs#L116-L120) calls `TryAddEntropy` then debits focus. Installed VPE 1.1.0.0 also shows `pop` immediately after the heat attempt. Call base once, then apply one effect. Measure the payment and damage calls before recovery, armour or absorbed hits obscure them.

## Discriminating tests

Proposed checks for a single-target cast. Use a neutral-cost caster. For Cinderbrand (27-tick wait, 150-tick cooldown) one payment is 0.02 focus and 8 heat, then one burn call. A surviving flesh pawn gets at most one extra pain condition, scaled by penetration and refreshed on repeat. Compare a mechanoid and a fully absorbed hit. If a changed XML label stays stale, identify the loaded copy before debugging C#.

| Change during a normal order | Expected or unresolved |
|---|---|
| Visible target stays valid | One payment, one hit |
| Cancel halfway or break sight beyond **all lean angles** | Neither, including after the scheduled end |
| Save halfway, restart, load off camera without reordering | Neither before save, one of each after completion |
| Effective range 12, cardinal distances 11/12/13 | Source and installed VEF use strict upper and lower bounds here. Only 11 predicted. At range 22 test 21/22/23, then move 21 → 22 during warmup. |
| Focus becomes insufficient or heat headroom disappears mid-wait | Unverified. Test separately. Record cooldown, both resource deltas and effect count. A clean abort is a proposed rule, not established behaviour. |

[Channel, reservation and reload cases](Persistence.md) · [Native isolation](Native-trials.md#before-launching)
