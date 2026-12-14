using UnityEngine;
using Verse;
using DrawProperty=Waylith.Rendering.DrawProperty;
using DrawPropertyBlock=Waylith.Rendering.DrawPropertyBlock;
using V4=System.Numerics.Vector4;

namespace Crucible;

[StaticConstructorOnStartup]
internal static class HearthLight
{
    private static readonly Mesh plate=TextureAtlasHelper.CreateMeshForUV(new Rect(0,0,1,1),2.85f);
    private static readonly Material alloy=new(HearthDefs.PSII_HearthLight){renderQueue=3101};
    private static readonly int Phase=Shader.PropertyToID("_Phase"), State=Shader.PropertyToID("_State");
    internal static void Draw(IntVec3 cell,int age,float flow,int seed,int fade,bool standby)
    {
        // Below pawn silhouettes so a passing colonist stays legible.
        var pos=cell.ToVector3Shifted();
        pos.y=AltitudeLayer.BuildingBelowTop.AltitudeFor();
        // DrawPropertyBlock borrows its span for this submission. Keep these two
        // values local to the draw, including simultaneous anchors and fades.
        System.ReadOnlySpan<DrawProperty> settings = [
            DrawProperty.Vector(Phase,new V4(age/60f,flow,seed/173f,fade/60f)),
            DrawProperty.Vector(State,new V4(standby?1:0,0,0,0))
        ];
        var block=new DrawPropertyBlock(settings);
        Graphics.DrawMesh(plate,Matrix4x4.TRS(pos,Quaternion.identity,Vector3.one),alloy,0,null,0,block);
    }
}
