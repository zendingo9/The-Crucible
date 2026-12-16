# Performance and capture

## What changed and what was measured

[Runs](Data/Runs.csv) · [Windows](Data/Windows.csv). Performance revision before the [mesh disposal fix](Native-trials.md#observed-release-checks). Windows 1.7.5028 rev893, Vulkan, i9-9900K, RTX 2080 SUPER, 1920 × 1152, camera size 16. Royalty, Biotech, Harmony, VEF, VPE and private observer. Furnished 250² temperate settlement, 70 spawned pawns including ten colonists. No recording during benchmarks. No additional performance mod required.

| Question | Control | Observation |
|---|---|---|
| Idle simulation | Path disabled, then enabled twice, then disabled. Two 641-tick samples per condition. | Disabled run medians 0.829 and 0.790 ms per tick. Enabled 0.800 and 0.777 ms. No measurable increase at the reported precision. No speedup established. |
| Repeated draws | [Allocation probes](Data/Allocations.csv), d2 before and d3 after | Typical Hearth and cooling trace draws fell from 232 managed bytes per call to zero. Temper's mantle went from 336 to zero. Cold setup and atlas changes still allocate. |
| Caldera construction | [36 paired seeds](Data/Paired-mesh.csv), same process, ABBA first-builder order | Every geometry comparison matched. Excluding four warmup pairs, median allocation fell from 4,790,784 to 1,800 bytes per build. Median duration went from 3.648 to 1.585 ms. |

[Recompute](../trial.py) with `python trial.py mesh`. It checks the CSV’s distinct seeds, all 36 recorded equality flags and 32 post-warmup medians. Actual geometry comparison needs both builders and the engine. [Debris](../Source/Caldera/Debris.cs) writes one buffer. Compatibility setters repeatedly rebuilt storage. Check raw vertex and index bytes, layout, format, bounds, submesh, winding and random call order. Matching 23,800 vertices and 35,700 indices alone misses colour or UV drift.

[Hearth](../Source/Hearth/HearthLight.cs) and [Temper](../Source/Temper/Mantles.cs) use typed spans on synchronous draws to avoid parameter arrays. Recheck lowering after SDK changes. Median allocation is bytes/call per nonempty tick bucket. `Mantles.Draw` d3 still allocated 279,568 bytes over 14,904 calls. The zero median establishes neither zero total nor faster rendering.

## Repeating a useful comparison

These windows describe our encounter. The same tick in another run can contain different simulation events or visible draws.

1. [Isolate](Native-trials.md#before-launching). Freeze map, zoom, weather and order ticks. Use fresh processes for disabled/enabled/enabled/disabled (`off1 ctrl1 ctrl2 off2`), no live effects. Same files on disk. Verify loaded lists and hashes. Whole-run comparison `a1/b1` precedes targeted attribution `d2/d3`. Repeat without method probes to detect observer distortion.
2. Idle 250–890. No-cast raid of 63 pawns 1200–1649. Active runs grant at 940. Three Hearths and Core 1210–1680, Anneal and Temper 1745–1820, overlap 1900–2070, repeat 2690–2870, glass and Lance 3170–3480, eruption 3550–4080. Refill at 2240 and 2960. Combat outcomes vary.
3. Preallocate records for Stopwatch timestamps and current-thread allocation deltas. Flush outside the window. Nested cost is inclusive. `tick` = TickManager.DoSingleTick, `map` = Map.MapUpdate, `record` = FrameRenderer.RecordFrame, `frame` = Root_Play.Update start spacing including waits. Milliseconds overlap across threads. Never add these columns. GPU estimate divides process graphics-engine time differences by observed frames. Blank means insufficient samples. Memory in MiB, allocation rate in decimal MB/s.
4. Compare [module creation](Data/Shaders.csv), [spikes](Data/Spikes.csv) and a second cast. A cold engine cache can share a warm driver cache. Surrounding peaks include raids, grants and forced GC. Sample heaps between windows. The accelerated `soak2` measures lifetime only. Discarded `d1` hit a recorder file-sharing error. The `soak1` observer read a retired game clock after menu return. Repeating with only the observer fixed avoided attributing that failure to the mod. Both off1 and ctrl1 logged 524 persistent allocation warnings. Inspect specific handles across disposal.
5. [Free Performance’s 1.6 results](https://github.com/BrageEvjen/FreePerformance/blob/eac1a0611d16ba5f355875e1f3b5ee26ec40c9ac/README.md#L89-L106) motivate adjacent in-process pairs when launches diverge. [ColonyScale](https://github.com/UrekD/ColonyScale/blob/b527aac37064440b789c826844ab6d69b4d08db7/docs/HOW-IT-WAS-MADE.md#L26-L68) reports a tick-list removal order bug and rejected shortcuts changing random draws. Its headless ABBA tick timings leave frame cost open. Neither project’s speedups transfer here.

## Recording without misleading the viewer

[frames.py](../Tools/frames.py) needs Pillow. `python -B Tools/frames.py Take` reads zero-padded PNGs in lexical order. `python -B Tools/frames.py take.gif --loop` includes the seam. Rows identify zero-based third frames of triples, with loop frames 0 and 1 last. Reproduced the counts, seam and peak deltas and flags of six historical loops (one flag across 714 frames).

The studio’s 112 × 63 luma probe flags A–B–A returns when both adjacent changes exceed 1.8 times the two-frame change (floor 0.02) and the current step exceeds 2.5 on a 0–255 scale. Compare flagged triples with the same trimmed source frames and static terrain. Flashes and cuts can trigger it. Inspect seam deltas even with zero flags. A steady ramp can jump at wrap without an A–B–A return.

- Four consecutive frames at 25 fps alternated wide/close in the original PNGs. A tick script requested camera size 7.16 against a minimum of 11. The driver’s 40% correction produced 8.696. For stationary shots, setting a legal size once (11.2–12.6 worked) and letting the camera settle avoided the conflict. Check tick/camera/GUI separately and control screen shake in the disposable profile. Check roof corners in consecutive decoded frames and both sides of a loop seam.
- At 48 kHz and 25 fps convert observed timestamps to nearest integer sample indices. For frame n choose the closest to `first + n × 1920`, breaking ties towards the earlier frame. Floating-point ties alternated repeated and skipped exposures. Original frames, timing, warmups, audio and edit points distinguish sampling errors from camera motion.
- Earlier voice capture summed stereo `AudioSource.GetOutputData` taps before listener and device processing. Twelve channel samples exceeded unity in an unbounded overlap sum. This cannot establish speaker clipping. An active-name set also collapses simultaneous copies. Check decoded output separately. Keep game imagery and harness private.
