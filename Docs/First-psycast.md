# Your first psycast, from a click to a burn

**Goal** — turn a click on a pawn into one paid hit, with a visible warning that disappears if the order is interrupted. Work in a disposable checkout. Compile [the unchanged mod](../README.md) and try Cinderbrand once before editing.

## 1. Trace one name

Open [Cinderbrand.xml](../Mod/Defs/Cinderbrand.xml). The first node is a VEF ability. Its defName, `PSII_Cinderbrand`, identifies it in the game and in saved ability lists. Its abilityClass is the full C# type `Crucible.Cinderbrand.Cinderbrand`. Its icon path is relative to Textures, without the file extension.

The VPE extension points to `PSII_Crucible` in [Crucible.xml](../Mod/Defs/Crucible.xml). The path selects the **Psycast Studio** tab. The extension supplies level, placement, focus and heat. The command uses VPE's ordinary psycast gizmo. Keep its single pawn target and line-of-sight requirement while experimenting.

At baseline, the first XML block gives a range of 22, power 8, a 27-tick windup and a 150-tick cooldown. At normal speed, divide by 60 to get 0.45 and 2.5 seconds. The extension charges 0.02 focus and 8 heat. If the power changes, update the human-readable description as well.

## 2. Make a small working variant

Keep the existing first node for this exercise. In the first AbilityDef only, change the label to **test brand** and the range to 12. Leave the identifier, class and extension alone. Restart the isolated game, grant or learn the path and that ability, and aim at pawns 11 and 13 cells away. The nearer pawn should be in reach. If the old label remains, check which copy was loaded before editing any C#.

Next, open [Cinderbrand.cs](../Source/Cinderbrand/Cinderbrand.cs). Read `Eligible`, `ValidateTarget`, `WarmupToil` and `Cast` in that order. The player can target another eligible pawn even when it is friendly. The engine and framework handle ordinary eligibility. The extra check protects against stale targets after the wait. Here is the essential sequence, abridged from the working class.

```csharp
if (!Eligible(who) || !ValidateTarget(who, false)) return;
float power = GetPowerForPawn();
if (power <= 0) return;
base.Cast(targets);
pawn.Map.GetComponent<BrandLights>().Strike(pawn, who);
var result = who.TakeDamage(new DamageInfo(
    DamageDefOf.Burn, power, 0f, instigator: pawn, intendedTarget: who));
```

`base.Cast` hands the transaction to the framework once. The light and injury are subsequent consequences. A sound, render pass or repeated targeting callback is a poor place to spend resources.

## 3. Give the variant a distinct effect

The existing ability favours pain. For an instructive comparison, make the test brand purely an injury. In its Cast method keep the TakeDamage call, discard its return value and remove the remainder of that method after the call. Keep the other classes and XML intact for this test. Update the description and rebuild. On a fresh target the ordinary injury can still hurt. The temporary **searing pain** condition should now be absent.

Compare with the original. It checks for a surviving flesh target and actual damage dealt, scales the extra pain with the penetrating fraction, then refreshes one hediff. Its saved offset and native age survive loading. A second parallel damage system would bypass the defences the test is intended to exercise.

## 4. Follow the light and the sound

[BrandLights](../Source/Cinderbrand/BrandLights.cs) puts short-lived marks on the map. The wait toil refreshes a gather mark. Cancel the order and that refresh stops. On contact the effect records a position so the embers remain at impact when the pawn continues moving. The underlying job and injury are authoritative even when the camera looks elsewhere.

The ShaderDef below the ability binds [Brand.vert.glsl](../Mod/Shaders/Brand.vert.glsl) and [Brand.frag.glsl](../Mod/Shaders/Brand.frag.glsl). Compare the C# names `_Point`, `_Origin` and `_Frame` with the shader block. Follow the two SoundDefs to [the actual clips](../Mod/Sounds/Cinderbrand/) and [the score](../Audio/score1.py). A new sound is optional. One reliable hit matters more than a second layer of effects.

## 5. Test and take ownership

- Interrupt during the windup and try a target that moves behind a wall. Check the health log, focus and heat. An interrupted warning must never deliver a delayed hit.
- Compare a normal target, a resistant target and a mechanoid. Check for a single injury event, no direct fire, and no extra pain condition on a mechanoid. Observe a second cast on the same target before the first glow finishes.
- Pause during the wait, save, restart and load. Resume off camera. Check the injury once and compare against the original.

For an independent project, start from a fresh package and a fresh test save. Choose your own package ID, defName prefix, namespace and assembly name. Keep your path and first ability, then add only their required classes, declarations and assets. A simple first effect can omit the custom shader, light calls, pain class and sound declarations. If you keep them, rename the matching DefOf fields and XML entries together. Check [permissions](../PROVENANCE.md) before distributing any derived material. Never load the exercise and the original with identical identifiers.
