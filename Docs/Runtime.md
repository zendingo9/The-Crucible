# Finding the working implementation

The path uses [a native VPE path definition](../Mod/Defs/Crucible.xml) and a VPE extension on each VEF ability. The two prerequisites in [Blackglass.xml](../Mod/Defs/Blackglass.xml) are alternatives in the tested VPE version. Test a pawn from each branch independently. No custom tab or purchase patch is needed.

| Ability | Entry point and important ownership rule |
|---|---|
| Cinderbrand | [Cast and pain](../Source/Cinderbrand/Cinderbrand.cs). One real burn. A surviving flesh target can receive one temporary pain contribution. |
| Quench | [Extraction](../Source/Quench/Quench.cs). Snapshot the fire list before it changes. Save the stream origins separately. The visible stream limit cannot limit rescue. [Fixtures](../Source/Quench/BankedFire.cs) retain their fuel. |
| Hearth | [Anchor](../Source/Hearth/Hearth.cs). The anchor owns one VPE minimum-heat commitment and the thermostat. Read the live heater and cooler definitions and let room temperature resolve the result. |
| Temper | [Hediff](../Source/Temper/Temper.cs) owns duration. [Mantles](../Source/Temper/Mantles.cs) owns a temporary visual trace on the current map. |
| Obsidian Core | [Core](../Source/Obsidian/Core.cs) owns integrity, the post and committed contact. [Health](../Source/Obsidian/Health.cs) reads those same values. A fictitious injury model would permit double healing. |
| Prominence | [Fan and Wave](../Source/Prominence/Prominence.cs) use the same coordinates for the preview and contact time. Rebuild future arrivals from age. Save the pawns already hit. |
| Anneal | [Targeting and job](../Source/Obsidian/Abilities.cs). Choose the mode first. Only the sustained job pays heat and repairs. The Core retains the previous defensive post while Stoke overrides it. |
| Crimson Lance | [Beam](../Source/CrimsonLance/Beam.cs) owns the source job, moving endpoints, contact clock and per-thing exposure. Six fractional batches avoid per-tick rounding. Flush a partial batch on exit. |
| Blackglass | [Brush](../Source/Blackglass/Footprint.cs) submits a set of cells. [Cast](../Source/Blackglass/Blackglass.cs) validates the whole set at commitment. A plate on each cell owns the physical cost. [Sheet](../Source/Blackglass/Sheet.cs) renders the union. |
| Caldera | [Vent](../Source/Caldera/Caldera.cs) owns age and committed strength. Each interval snapshots distinct exposed things before damage can spawn drops or change cover. Ignite surviving fuel after damage. |

## Boundaries worth preserving

**Sensitivity.** [Thermal.Scale](../Source/Thermal.cs) takes the final native sensitivity. It returns the input through 2, then approaches 3 with a smooth slope. A factor of 3 gives 2.5. Do not multiply the result by equipment bonuses again. Hearth is deliberately fixed. The native entropy tracker and VPE retain their own costs and limits.

**Hearth.** The Skipdoor contract is IMinHeatGiver. Register the anchor on spawn, including reload, and charge the six points only for a fresh cast. Detach once, refresh the VPE minimum and return at most this anchor's commitment. The private RecacheCurStage accessor is version-sensitive. Test a second Hearth and a normal heat load before dismissing either one.

**Fire.** The [integration hooks](../Source/Integration.cs) replace only the Core's misleading organic health readout and scope ignition protection to the current Tempered Flame contact. The latter restores its thread-local state in a finally block. The [fixture component](../Source/Quench/BankedFire.cs) adds a switch only when an eligible fuel-and-overlay building lacks one. A clone of that instance's fuel properties gates light, heat and consumption while out. Do not edit the shared ThingDef's fuel threshold. Check existing flickable mods, relighting, rain and pending orders after a game update.

**Planning.** [Routing](../Source/Blackglass/Routing.cs) has three connected postfixes. The first separates a hostile planning key. The second supplies a snapshot of the normal or fence grid. The third frees it when the pathfinder's map data is disposed. The token never replaces a real request customizer. Do not mutate a buffer after a job may have begun reading it. Retreat, prisoners, phasing and custom requests stay on the native path. The live plate still slows movement. A generic negative path cost would also change unrelated terrain choices.

**Map lifetime.** [CastMeshes](../Source/CastMeshes.cs) handles the gap between effect expiry and whole-map disposal. On the tested engine, returning to the menu did not call DeSpawn for each cast. Dispose runs before the lister is cleared. Iterate only the two relevant definitions there, and make the same release operation safe on a second call. The shared drawings, per-map route data and transient sounds have different owners.
