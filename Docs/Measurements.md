# Profiling and filming a live path

## What changed and what was measured

[Runs](Data/Runs.csv) and [timing windows](Data/Windows.csv) are aggregate results from native Windows Vulkan trials of the performance revision. They predate the subsequent change to disposal on menu return. The revised mesh ownership was checked separately in [native trials](Native-trials.md). This is evidence about these workloads on this build. A workshop list or a different renderer can change both the costs and their distribution.

| Question | Control | Observation |
|---|---|---|
| Idle simulation | Path disabled, then enabled twice, then disabled. Two 641-tick samples per condition. | Disabled run medians 0.829 and 0.790 ms per tick. Enabled 0.800 and 0.777 ms. No increase resolved in these samples. The lower values do not show that the mod speeds up a colony. |
| Repeated draws | [Allocation probes](Data/Allocations.csv), d2 before and d3 after | Typical Hearth and cooling trace draws fell from 232 managed bytes per call to zero. Temper's mantle went from 336 to zero. Cold setup and atlas changes still allocate. |
| Caldera construction | [36 paired seeds](Data/Paired-mesh.csv), same process, alternating first builder | Every geometry comparison matched. Excluding four warmup pairs, median allocation fell from 4,790,784 to 1,800 bytes per build. Median duration went from 3.648 to 1.585 ms. |

To check the last result, run this from the repository root.

```python
import csv
from statistics import median
with open("Docs/Data/Paired-mesh.csv", newline="") as stream:
    pairs = list(csv.DictReader(stream))
assert len(pairs) == 36 and all(r["identical"] == "True" for r in pairs)
for key in ("old_B", "new_B", "old_ms", "new_ms"):
    print(key, median(float(r[key]) for r in pairs[4:]))
```

[Hearth](../Source/Hearth/HearthLight.cs) and [Temper](../Source/Temper/Mantles.cs) pass short, locally typed spans to synchronous draws. On this SDK those expressions avoid a new parameter array per call. Check lowering again after compiler or renderer changes. [Debris](../Source/Caldera/Debris.cs) writes one mesh buffer. The older compatibility setters repeatedly rebuilt engine storage. Compare raw attributes, layout, indices, bounds and submesh on the engine side, including winding and random call order. Matching counts alone would miss a colour or UV error. The accepted topology is 23,800 vertices and 35,700 indices.

## Repeating a useful comparison

See [Open Methods on choosing a control](Open-methods.md#measure-one-change) before deciding which work to time.

1. Follow [isolation and setup](Native-trials.md). Freeze the map, cast schedule, zoom and starting weather. Confirm the actual mod list and binary hash per process. Start controls with no active Crucible objects. Record the same settlement without the path, with it twice, then without again. Profile the renderer as well as the simulation. A headless tick test misses the draw overhead.
2. Organise the workload by tick. Here idle covered 250–890, the no-cast raid 1200–1649 with 63 advancing pawns. In the active trials, three Hearths and a Core occupied 1210–1680, then Anneal and Temper 1745–1820. Overlap and repeat covered 1900–2070 and 2690–2870. Advancing through glass with a Lance covered 3170–3480 and the eruption window 3550–4080. Resource top-ups for the repeated casts occurred outside those windows. These are comparisons of workloads. Combat outcomes vary.
3. Use a temporary observer outside the mod. Store Stopwatch timestamps and current-thread allocation counters in preallocated records before and after the same method. Write after the measured window. Use whole runs without detailed probes (a1 before, b1 after) to detect observer distortion. Then instrument selected methods (d2, d3). Nested work counts towards inclusive costs. In the allocation table the median uses bytes per call in each nonempty tick bucket.
4. In Windows.csv, tick times TickManager.DoSingleTick, map times Map.MapUpdate, record times FrameRenderer.RecordFrame and frame measures spacing between Root_Play.Update starts. All are milliseconds. The threads overlap. Do not sum the columns. GPU estimates use differences in the process graphics engine's running time divided by observed frames. Empty entries have insufficient samples. Memory columns use MiB and process allocation rate uses decimal MB/s.
5. Inspect [first use](Data/Shaders.csv) and [long frames](Data/Spikes.csv) separately. Record creation time beside the surrounding frame peak. A cold engine cache can coexist with a warm driver cache. Raid construction, grants and forced collections also cause spikes. Compare a second cast. Do not label the largest neighbouring frame as shader cost.
6. Collect managed heap samples between runs, never during a timing window. The accelerated soak in Runs.csv was for lifetime checks. Shutdown warnings also occurred with the path off. Neither warning counts nor process working set alone identify an owner. Retain a handle to one specific live resource across map disposal and inspect it before and after.

## Recording without misleading the viewer

A problem survived our first film review because we had sampled frames at wide intervals. At 25 fps, four consecutive frames alternated between wide and close. The defect was in the original PNGs. A tick script kept asking for a camera size of 7.16 while the native driver enforced a minimum of 11. Its 40% correction produced an intermediate size of 8.696. The terrain appeared to flicker as field of view changed. Interpolating the movie would leave the cause intact.

Give the native driver one legal position and size before the take. Stop writing camera state. Let it settle. On the tested desktop profile, sizes 11.2 to 12.6 worked for these scenes. Check the simulation, camera update and GUI samples separately. For a stationary take, use the normal screen shake preference in the disposable profile if needed. Preserve the original frames, timing, game audio and a list of cuts. Retain genuine warmups, movement and duration.

Compare consecutive frames of the encoded result at the actual playback rate. Check static roof corners and paths before judging spell brightness. For a loop compare the last frame against the first and the neighbours on both sides. When choosing frames from audio timestamps, use an integer sample clock and one rule for ties. At 48 kHz and 25 fps each frame is 1,920 samples. Floating-point ties once alternated repeated and skipped exposures. Use a straight cut between stable compositions. Keep the test harness and game imagery outside a source distribution.
