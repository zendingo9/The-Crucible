# Working on The Crucible

These instructions govern changes to The Crucible. [Open Methods](Docs/Open-methods.md) offers evidence and optional tools for other projects. [Build and installation](README.md#build-a-local-mod)

- Keep package ID, defNames, namespaces, body indices and saved keys compatible. [Runtime owners](Docs/Runtime.md) pair Defs with classes.
- Preserve VEF targeting and VPE payment. Revalidate after warmup. Commit once, simulate in ticks, draw from state, rebuild transient audio. Never apply damage from drawing.
- Check Harmony and UnsafeAccessor against the installed build. Explain private API and resource lifetime dependencies beside the code. Exercise a vanilla control.
- Run `python check.py` for content integrity. Build runtime changes and [bind the staged XML to its DLL](Docs/First-psycast.md#offline-inspection). Exercise changed behaviour in an [isolated game](Docs/Native-trials.md#before-launching) with separate early logs. If isolation fails, leave native results unverified. Restart for persistence tests. Inspect consecutive colony-zoom frames, pause and expiry for drawing changes.
- Review `Build/` outputs before replacing assets. Exclude local paths, game tools, binaries, downloads, personal data, recordings and saves. Check [provenance](PROVENANCE.md) before distribution. Preserve [licences](LICENSE.md), including the [shader notice](Mod/About/ShaderNotice.txt).
- Document failures beside the decision with version, control, retest and limits. Distinguish engine constraints from studio choices. Link the mechanism or a reusable probe. Keep private evidence outside the tree.
- For substantial methods changes, compare fresh readers on the same unhinted task using public files only. Assess investigation, reasoning, adaptation and verified results against the reader’s goal. A better alternative counts as success. Give no credit for conformity alone. Distinguish retrieval from use and measure effort through the result where possible. Keep transcripts private.
