# Open Methods

[By task](#by-task) · [Contributor rules for The Crucible](../AGENTS.md) · [Reuse terms](../LICENSE.md)

## Independent projects

Our build, test fixtures and asset pipeline can be adapted or replaced separately.

**Which system fits the spell?** [Royalty’s Painblock and our Cinderbrand](First-psycast.md#two-casting-systems) reach different payment code. The Crucible uses Vanilla Psycasts Expanded (VPE) for its tree and Vanilla Expanded Framework (VEF) for targeting and warmup. One purchasable spell can test that combination. [Temper and Anneal](Persistence.md) separate duration from recurring cost.

**Which evidence applies?** [Our playtest build](../README.md#build-a-local-mod) used Windows Waylith 1.7.5028 rev893, .NET 10 SDK and Harmony → Core → Royalty → VEF → VPE. With local `GamePath` and `WorkshopPath`, `python trial.py inputs` (Python 3.11+) hashes this project’s seven build references, excluding bootstrap `RimWorld.dll`. [Inspect](First-psycast.md#offline-inspection) reads signatures and IL without loading the mod. Its `path` check assumes explicit VPE XML and one DLL. `python -B Tests/verify_inspector.py` exercises that model without the game.

**What could invalidate a cast?** [Cinderbrand](../Source/Cinderbrand/Cinderbrand.cs) rechecks target and power after warmup. Its target check misses caster affordability. Rejecting newly unaffordable casts would need a separate guard. [Interruption and restart](First-psycast.md#discriminating-tests) distinguish a lost or replayed hit. Scripted grants bypass purchase. Scripted orders missed a [picker failure](Runtime.md#failures-reproduced-in-development).

**Before native tests** deny writes to the ordinary game and profile. A save override missed early logs. Without [verified isolation](Native-trials.md#before-launching) stay offline. The launcher, observer and saves are private. A menu boot proves startup only. `trial.py logs` compares closed map sessions. Verify active DLC, insertion order, loaded path and hash separately.

**What needs producing?** [Art, shader and audio recipes](Production.md) can be used separately. Overlapping casts exposed audio masking that single casts missed. [Performance trials](Measurements.md) excluded capture. `trial.py package` compares a single-DLL ZIP against a reviewed stage.

## By task

| Task | Evidence and tools |
|---|---|
| Define and cast | [Royalty vs VPE](First-psycast.md#two-casting-systems) · [VPE registration](First-psycast.md#registration-and-progression) · [VEF job → VPE payment](First-psycast.md#order-and-commitment) |
| Check a candidate without launching | [Bind XML to a staged DLL and inspect installed APIs](First-psycast.md#offline-inspection) |
| Diagnose startup | [Shunter’s startup investigation](Native-trials.md#startup-research) · [Compare two closed logs](Native-trials.md#compare-two-loads) |
| Test an order | [Charge and hit counts](First-psycast.md#discriminating-tests) · [Fixture controls and replay](Native-trials.md#reconstruct-a-trial) |
| Sustain, reserve heat or reload | [State owners and save points](Persistence.md) · [Live disposal](Native-trials.md#observed-release-checks) |
| Debug integration | [Harmony targets](Native-trials.md#harmony-compatibility-check) · [Stale trainer](Native-trials.md#temperature-display-check) · [Route grids](Runtime.md#route-planning) |
| Adapt a mechanic | [Ten implementations](Runtime.md) · [Picker re-entry, paused strokes, anatomy, fire and thermostat failures](Runtime.md#failures-reproduced-in-development) |
| Produce assets | [afbqwer’s shader interface and Waylith findings](Production.md#materials-at-play-scale) · [Texture recipes](Production.md#regenerate-the-artwork) · [Audio synthesis and mastering](Production.md#from-a-sound-sketch-to-a-game-clip) |
| Profile or record | [Paired measurements](Measurements.md) · `python -B trial.py mesh` checks recorded pairs only · [Frame diagnostic](Measurements.md#recording-without-misleading-the-viewer) |
| Distribute | [ZIP comparison](../README.md#verify-a-playable-zip) · [Provenance](../PROVENANCE.md) · [Licences](../LICENSE.md) |

Upstream instructions describe their own projects. Flag unverifiable pins. Raw sessions remain private. For The Crucible, automated evidence, human colony tests and release approval are separate.
