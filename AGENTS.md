# Working on The Crucible

[Build and installation](README.md#build-a-local-mod) · [Open Methods](Docs/Open-methods.md)

- Keep package ID, defNames, namespaces, body indices and saved keys compatible. [Runtime owners](Docs/Runtime.md) pair Defs with classes.
- Preserve VEF targeting and VPE payment. Revalidate after warmup. Commit once, simulate in ticks, draw from state, rebuild transient audio. Never apply damage from drawing.
- Check Harmony and UnsafeAccessor against the installed build. Explain private API and resource lifetime dependencies beside the code. Exercise a vanilla control.
- Run `python check.py` for content integrity. Build runtime changes and [bind the staged XML to its DLL](Docs/First-psycast.md#offline-inspection). Exercise changed behaviour in an [isolated game](Docs/Native-trials.md#before-launching) with separate early logs. If isolation fails, leave native results unverified. Restart for persistence tests. Inspect consecutive colony-zoom frames, pause and expiry for drawing changes.
- Review `Build/` outputs before replacing assets. Exclude local paths, game tools, binaries, downloads, personal data, recordings and saves. Check [provenance](PROVENANCE.md) before distribution. Preserve [licences](LICENSE.md), including the [shader notice](Mod/About/ShaderNotice.txt).
- Keep transferable failures beside the affected decision with version, observed control and retest. Prefer a reusable offline check when it can replace recurring investigation. Keep private evidence outside the tree.
- For substantial methods changes, compare fresh readers on the same unhinted task using public files only. Separate sources consulted from decisions delivered. Where possible measure effort through a verified result. Keep transcripts private.
