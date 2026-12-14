using System;
using Verse;

namespace Crucible;

// Ordinary expiry calls DeSpawn. On a return to the menu, RimWorld 1.7
// disposes map components before clearing listerThings, without despawning
// each effect. Release only the meshes created by those casts. The shared
// materials and MeshPool planes outlive this map. No per-tick tracking.
public sealed class CastMeshes : MapComponent, IDisposable
{
    public CastMeshes(Map map) : base(map) { }

    public void Dispose()
    {
        foreach (var effect in map.listerThings.ThingsOfDef(Defs.PSII_Arc))
            if (effect is Wave wave) wave.ReleaseMesh();
        foreach (var effect in map.listerThings.ThingsOfDef(Caldera.Defs.PSII_CalderaVent))
            if (effect is Caldera.Vent vent) vent.ReleaseMesh();
    }
}
