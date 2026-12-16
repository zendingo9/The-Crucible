# Waylith effects and asset recipes

## Materials at play scale

**afbqwer’s More Shader Visuals** supplied the world-space interface and vertex conventions under [MIT](https://github.com/afbqwer/Rimworld-VisualTweaks-mod/blob/63b0e018666ce6662603dcf170c3ca7929fc7a23/LICENSE). Keep the full [notice](../Mod/About/ShaderNotice.txt) with derivatives. Compare [ShieldDomeRenderer](https://github.com/afbqwer/Rimworld-VisualTweaks-mod/blob/63b0e018666ce6662603dcf170c3ca7929fc7a23/Source/Base/Shield/ShieldDomeRenderer.cs#L616-L633) and [shield vertex stage](https://github.com/afbqwer/Rimworld-VisualTweaks-mod/blob/63b0e018666ce6662603dcf170c3ca7929fc7a23/Shaders/VisualTweaksShieldDome.vert.glsl) with [Brand.vert](../Mod/Shaders/Brand.vert.glsl). Brand transforms by the model matrix, passes world XZ to fragments and projects by `ViewProj`. That choice keeps a plane’s UV orientation from mirroring a world-space hit.

[ShaderDef](../Mod/Defs/Cinderbrand.xml) binds both GLSL stages, queue and blend. [BrandLights.Draw](../Source/Cinderbrand/BrandLights.cs) supplies `_Point`, `_Origin` and `_Frame` to [Brand.frag](../Mod/Shaders/Brand.frag.glsl) via `DrawPropertyBlock`. Waylith consumes the shipped GLSL directly. This effect needs those stages alongside the mod DLL. No separate shader mod is required. The materials, colour, motion and spell effects are studio work.

| Failure or constraint on 1.7.5028 | Implementation and discriminating check |
|---|---|
| Opaque white instead of pawn alpha | Waylith substituted white for a main render texture supplied per draw. Binding the atlas on the **material** restored alpha. [Mantles.Draw](../Source/Temper/Mantles.cs) passes each draw’s UV cut and posture separately. [Temper.body](../Mod/Shaders/Temper.frag.glsl) guards a two-texel border and flips Y **after** mapping into the atlas. |
| Stale silhouette at close zoom | Individual pawn layers can bypass atlas refresh. Check the indexed dirty flag and verify private `PawnRenderer.GetBlitMeshUpdatedFrame`. Compare posture and rotation across zooms. |
| No fragment material clock in vertex stage | [Vent](../Source/Caldera/Caldera.cs) passes 1 + FilmAge/60 on an otherwise unused Y scale. [Ejecta.vert](../Mod/Shaders/Ejecta.vert.glsl) subtracts 1 from `modelMatrix[1][1]`. This assumes that basis remains free. Pause, cull and resume the seeded batch. |
| First material draw delays impact | BrandLights primes a transparent sample on the first map draw. Compare [module creation against surrounding frames](Measurements.md#repeating-a-useful-comparison). Include the moved setup cost. |

## Contact and readability

- Cinderbrand concentrates contrast at the recipient. Hide the thin filament and compare the dark centre immediately before and after contact. [Prominence](../Source/Prominence/Prominence.cs) uses a [visibility mesh](../Source/Prominence/SightSurface.cs). Compare preview, front and hits across a wall.
- Caldera’s two-hit prototype gave little benefit for leaving early. Sixteen samples now span vent ages 24–534 at 34-tick intervals. Radius expands at 228. Column stops at 568. Cooling light deals no further hits.
- At colony zoom, redirecting [Hearth’s skirts](../Source/Hearth/HearthLight.cs) around furniture crowded the free side. Test four furnished sides. Raised rims made [passable glass](../Mod/Shaders/Glass.frag.glsl) look blocked. Compare one-cell strips and seams. Gaps between [Core plates](../Mod/Shaders/OC.frag.glsl) help channel changes read without labels.

## Regenerate the artwork

Run individual recipes from the root with Python 3.12, NumPy and Pillow. Outputs go to `Build/Mod/Textures`. Caldera also needs SciPy. The release assets already ship in [Textures](../Mod/Textures/).

```console
python -B Art/blackglass.py
python -B Art/guardian.py
python -B Art/hearth.py
python -B Art/prominence.py
python -B Art/quench.py
python -B Art/flow.py
python -B Art/caldera.py
```

The first five generate utility graphics. [Flow](../Art/flow.py) packs two densities and shear into RGB on a 128² solver. Preserve data channels. Pre-roll joins the last frame to the first without stalling. [CrimsonFlow](../Mod/Shaders/CrimsonFlow.frag.glsl) samples at the moving contact.

[Caldera](../Art/caldera.py) must run the first rock pass even though [plates.py](../Art/plates.py) replaces Scoria with relief, fire and coverage. Skipping it shifts Mantle’s random stream. `python check.py --textures` matched all 18 generated PNGs byte-for-byte on Windows x64, Python 3.12.16, NumPy 2.3.5, Pillow 13.0.0, SciPy 1.16.3. Check decoded pixels if encoder versions differ.

Separately, `python -B Art/import_sheet.py Art/Sheet.png` reproduced the ten icons and background pixel-for-pixel from the [1536 × 1024 concept](../Art/Sheet.png). Preserve [crop boxes](../Art/import_sheet.py) and [Tree.svg](../Art/Tree.svg) relative paths. XML defines final prerequisites. [Cover-template.svg](../Art/Cover-template.svg) needs a separately cleared, titled 1600 × 900 `Art/gameplay.png`. No gameplay imagery is bundled in the source tree.

## From a sound sketch to a game clip

[render.py](../Audio/render.py) loads the scores together. Only NumPy is required beyond Python. The first command can run alone.

```console
python -B Audio/render.py Cinderbrand
python -B Audio/fractures.py
python -B Audio/render.py
python check.py --renders
```

- [Instruments](../Audio/instruments.py) seeds by clip name. Renaming changes the performance. This renderer runs `master` → synthesis → `finish` in the bank’s shared namespace. [Score 1](../Audio/score1.py) separates Quench’s inward draw from Cinderbrand’s attack. Hearth has no persistent drone.
- [Score 2](../Audio/score2.py) fades the Blackglass layer in over 127 ms starting at 146 ms to preserve the new attack. [fractures.py](../Audio/fractures.py) rebuilds four PCM tails under `Build/Dry`. Rendering reads the [checked-in originals](../Audio/Dry/).
- [Score 3](../Audio/score3.py) separates the [Lance loop](../Mod/Defs/CrimsonSound.xml) from [impacts](../Source/CrimsonLance/Beam.cs) at 36, 136, 236 and 336. Check `LanceIntensity`, reload mid-loop, cancel without a completion cue. On 1.7 `SoundDef.ConfigErrors` rejects the one-shot default `PrioritizeNewest` for sustainers. The studio chose `PrioritizeNearest` for this loop. Anneal’s explicit cancel and job finish must produce only one unlink.
- For this bank, seeded reflections, softened peaks and complementary square-root loop crossfades precede 48 kHz mono float masters in `Build/Masters`. Triangular dither precedes PCM16 in `Build/Mod/Sounds`. [Inventory](../Audio/Inventory.csv) covers all 58 pairs. Compare decoded samples across numerical stacks.

At normal speed Caldera’s first pressure front lands ~0.37 s into Ignition and the second ~0.14 s after its pre-rupture cue. Its upper air band masked the Prominence crest in the overlap trial. Reducing the sustained band preserved the next warning. Check distance, voice caps and variants at ordinary volume. Sustainers follow tick maintenance. At fast-forward one-shot tails can overlap. Original takes, format, licence, float masters and delivery hashes support reconstruction and rights review. [Capture limits](Measurements.md#recording-without-misleading-the-viewer).
