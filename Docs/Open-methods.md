# Open Methods

[Jump to a specific task](#by-task)

## Start an independent project

1. **Choose the integration.** Use VPE for its progression and payment. For Royalty alone replace registration and payment. [Reference build](../README.md#build-a-local-mod) · Windows Waylith 1.7.5028 rev893, .NET 10 SDK, Python 3.11+. Harmony → Core → Royalty → Vanilla Expanded Framework (VEF) → Vanilla Psycasts Expanded (VPE). Set `GamePath` and `WorkshopPath` locally. `python trial.py inputs` fingerprints seven build references. Check the bootstrap `RimWorld.dll` separately.
2. **Trace one cast.** Test synthetic DLL bindings without the game via `python -B Tests/verify_inspector.py`. Follow [one Def](../Mod/Defs/Cinderbrand.xml) into [its class](../Source/Cinderbrand/Cinderbrand.cs). Compare pinned source with installed callbacks and payment via [Inspect](First-psycast.md#offline-inspection) modes `api` and `il`.
3. **Build one purchasable spell.** Use new package, assembly, namespace and Def identities. Replace the ten-spell checker. Skip thermal scaling, pain and patches. Bind staged XML to your DLL with `Inspect path`. Keep VEF’s warmup. For strict aborts recheck the original target and separately check caster affordability before one `base.Cast`. Cinderbrand does not recheck affordability.
4. **Test manually first.** Supply your own fixtures. The launcher, saves and observer are private. Use a disposable account or VM and game copy. Deny writes to the ordinary game and profile. A save override missed early logs. Without [verified isolation](Native-trials.md#before-launching) stay offline. Compare closed control and candidate map logs with `trial.py logs`. Verify active DLC, insertion order, loaded path and hash separately. A menu boot proves startup only. Test real purchases and clicks. Expect one payment and effect on completion even after a mid-warmup save and fresh-process reload, neither on interruption.
5. **Time assets to the cast.** Adapt [art and audio recipes](Production.md) with original inputs. Keep masters outside the mod. Review overlap and cancellation at colony zoom. Profile idle and active runs without recording. Compare a single-DLL ZIP to the tested stage with `trial.py package`.

## By task

| Task | Reuse or adapt |
|---|---|
| Define and cast | [Registration](First-psycast.md#registration-and-progression) · [VEF job → VPE payment](First-psycast.md#order-and-commitment) |
| Check a candidate without launching | [Bind XML to a staged DLL and inspect installed APIs](First-psycast.md#offline-inspection) |
| Diagnose startup | [Shunter’s initialization failure](Native-trials.md#startup-research) · [Compare two closed logs](Native-trials.md#compare-two-loads) |
| Test an order | [Charge and hit counts](First-psycast.md#discriminating-tests) · [Fixture controls and replay](Native-trials.md#reconstruct-a-trial) |
| Sustain, reserve heat or reload | [State owners and save points](Persistence.md) · [Live disposal](Native-trials.md#observed-release-checks) |
| Debug integration | [Harmony targets](Native-trials.md#harmony-compatibility-check) · [Stale trainer](Native-trials.md#temperature-display-check) · [Route grids](Runtime.md#route-planning) |
| Adapt a mechanic | [Ten implementations](Runtime.md) · [Picker re-entry, paused strokes, anatomy, fire and thermostat failures](Runtime.md#failures-reproduced-in-development) |
| Produce assets | [Waylith atlas and clock](Production.md#materials-at-play-scale) · [Texture recipes](Production.md#regenerate-the-artwork) · [Audio synthesis and mastering](Production.md#from-a-sound-sketch-to-a-game-clip) |
| Profile or record | [Paired measurements](Measurements.md) · `python -B trial.py mesh` checks recorded pairs only · [Frame diagnostic](Measurements.md#recording-without-misleading-the-viewer) |
| Distribute | [ZIP comparison](../README.md#verify-a-playable-zip) · [Provenance](../PROVENANCE.md) · [Licences](../LICENSE.md) |

External instructions are examples. Flag unverifiable pins. Raw sessions remain private. Automated evidence, human colony tests and release approval are separate.
