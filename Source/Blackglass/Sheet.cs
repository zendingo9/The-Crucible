using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;
using DrawProperty=Waylith.Rendering.DrawProperty;
using DrawPropertyBlock=Waylith.Rendering.DrawPropertyBlock;
using V4=System.Numerics.Vector4;
namespace Crucible.Blackglass;

internal sealed class Sheet
{
    // Establish GPU resources after Def loading, on the main thread.
    [StaticConstructorOnStartup]
    private static class Surface
    {
        internal static readonly Mesh mesh=TextureAtlasHelper.CreateMeshForUV(new Rect(0,0,1,1),.5f);
        internal static readonly Material glass=new(GlassDefs.PSII_Obsidian){renderQueue=3101};
        internal static readonly int clock=Shader.PropertyToID("_Clock");
    }
    // Each disjoint 4x4 quad needs at most 36 occupied cells with its
    // one-cell halo. The accepted filter reaches .98 cells from a centre.
    // Give all quads the same pivot, source and time to keep shared edges
    // invisible, even for sparse freehand fields on mixed ground.
    sealed class Region
    {
        internal Matrix4x4 matrix;
        internal readonly DrawProperty[] data=new DrawProperty[22];
    }
    readonly List<Region> regions=new();
    readonly float phase;
    readonly Vector2 distances;

    internal Sheet(List<IntVec3> shape,int seed,IntVec3 source,Map map){
        phase=(seed&1023)*.006136f;
        var pivot=shape[0];
        float min=shape.Min(c=>c.DistanceTo(source)), max=shape.Max(c=>c.DistanceTo(source));
        distances=new Vector2(min,Mathf.Max(3,max-min));
        var occupied=new HashSet<IntVec3>(shape);
        var starts=new HashSet<IntVec3>();
        foreach(var cell in shape)
            foreach(var off in GenAdj.AdjacentCellsAndInside){
                var p=cell+off;
                starts.Add(new IntVec3(p.x & ~3,0,p.z & ~3));
            }
        var nearby=new List<Vector2>(40);
        foreach(var origin in starts){
            nearby.Clear();
            for(int x=-1;x<=4;x++)for(int z=-1;z<=4;z++){
                var c=origin+new IntVec3(x,0,z);
                if(!occupied.Contains(c))continue;
                var ground=c.GetTerrain(map);
                float tag=(ground.IsFloor || ground.IsRock) ? .25f : 0f;
                nearby.Add(new Vector2(c.x-pivot.x+tag,c.z-pivot.z));
            }
            while(nearby.Count<40)nearby.Add(new Vector2(80,80));
            var region=new Region();
            var center=new Vector3(origin.x+2,AltitudeLayer.FloorEmplacement.AltitudeFor(),origin.z+2);
            region.matrix=Matrix4x4.TRS(center,Quaternion.identity,new Vector3(4,1,4));
            region.data[1]=DrawProperty.Vector(Shader.PropertyToID("_Bed"),new V4(pivot.x+.5f,pivot.z+.5f,source.x-pivot.x,source.z-pivot.z));
            for(int i=0;i<20;i++){
                var a=nearby[2*i];var b=nearby[2*i+1];
                region.data[i+2]=DrawProperty.Vector(Shader.PropertyToID("_Cell"+i),new V4(a.x,a.y,b.x,b.y));
            }
            regions.Add(region);
        }
    }
    internal void Draw(int age){
        var clock=DrawProperty.Vector(Surface.clock,new V4(age/60f,phase,distances.x,distances.y));
        foreach(var r in regions){
            r.data[0]=clock;
            Graphics.DrawMesh(Surface.mesh,r.matrix,Surface.glass,0,null,0,new DrawPropertyBlock(r.data));
        }
    }
}

