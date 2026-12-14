using UnityEngine;
using Verse;
using DrawProperty = Waylith.Rendering.DrawProperty;
using DrawPropertyBlock = Waylith.Rendering.DrawPropertyBlock;
using Vec4 = System.Numerics.Vector4;

namespace Crucible.Crimson;

[StaticConstructorOnStartup]
internal static class CurrentFilm
{
    private static readonly int Ends = Shader.PropertyToID("_Ends"), State = Shader.PropertyToID("_State"), Seed = Shader.PropertyToID("_Seed");
    private static readonly DrawProperty[] values = new DrawProperty[3];
    private static Material film;

    internal static void Draw(Vector3 a, Vector3 b, int age, int release, int seed,int sinceImpact)
    {
        Shader shader = Defs.PSII_Lance_CurrentFilm;
        if (shader == null) return;
        if (film == null || film.shader != shader)
        {
            film = new Material(shader) { renderQueue = 3151 };
            film.SetTexture("_Flow", ContentFinder<Texture2D>.Get("Crimson/Flow"));
        }
        Vector3 delta = (b-a).Yto0();
        var center = (a+b)*0.5f; center.y = AltitudeLayer.MoteOverhead.AltitudeFor();
        var matrix = Matrix4x4.TRS(center,Quaternion.LookRotation(delta),new Vector3(11,1,delta.magnitude+8));
        values[0] = DrawProperty.Vector(Ends,new Vec4(a.x,a.z,b.x,b.z));
        values[1] = DrawProperty.Vector(State,new Vec4(age/60f,release<0 ? -1f : (age-release)/60f,0,0));
        values[2] = DrawProperty.Vector(Seed,new Vec4(seed%83,Mathf.Clamp01(age/(float)Beam.Final),sinceImpact/60f,release >= Beam.Final ? 1 : 0));
        Graphics.DrawMesh(MeshPool.plane10,matrix,film,0,null,0,new DrawPropertyBlock(values));
    }
}
