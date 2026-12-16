# Working on The Crucible

For workflow or tooling changes, start with [Open Methods](Docs/Open-methods.md) and inspect Shunter’s two examples before designing a new check.

- Read [the build section](README.md) first. Use an isolated copy of the licensed game and a disposable profile for any native test. Verify the early engine log root separately. A save-folder flag alone was insufficient on the tested build. If isolation is unavailable, report the missing native check.
- Find the relevant row in [Runtime](Docs/Runtime.md). Read the Def and its class together. Keep the package ID, defNames, class namespaces, body indices and saved keys stable across compatible releases.
- Confirm signatures against the installed 1.7 assemblies before touching Harmony or UnsafeAccessor. Check the original and one unrelated vanilla case. Keep an explanation next to any private API or resource lifetime dependency.
- Let VEF complete its own targeting and VPE charge once. Validate again after warmup. Age gameplay in ticks, draw from state and keep audio handles transient. Never award damage from a render callback.
- Run `python check.py`, build and exercise the changed behaviour in game. For persistent effects, save during use and reload in a fresh process. For drawing changes, compare consecutive frames at colony zoom, pause and inspect expiry.
- Regeneration writes to Build. Inspect the differences before replacing delivery files. Do not commit tools from the installed game, binaries, downloaded art, local paths, personal data, recordings or saves. Keep the MIT shader notice with derivatives. Check [permissions](PROVENANCE.md) before distributing work.
