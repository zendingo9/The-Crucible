using Unity.Collections;
using UnityEngine.Rendering;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Caldera;

internal sealed class Debris
{
    private readonly System.Random random;
    // Fixed scatter and fork topology. Each 13+28 segment bolt grows
    // two plus four seven-segment twigs. The seed only affects attributes.
    const int Quads = 475+480+1100+1750+900 + 15*(13+28+6*7);
    [StructLayout(LayoutKind.Sequential)]
    private struct Vertex
    {
        public Vector3 position;
        public Color32 color;
        public Vector4 texcoord;
    }
    private NativeArray<Vertex> vertices;
    private NativeArray<ushort> indices;
    private int cursor;
    private Debris(int seed, Mesh.MeshData buffer)
    {
        random = new System.Random(seed);
        // Match Waylith's Mesh.vertices / colors / uv layout exactly. The
        // individual compatibility setters each rebuild engine storage.
        buffer.SetVertexBufferParams(Quads*4,
            new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3),
            new VertexAttributeDescriptor(VertexAttribute.Color,VertexAttributeFormat.UNorm8,4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,4));
        buffer.SetIndexBufferParams(Quads*6,IndexFormat.UInt16);
        vertices=buffer.GetVertexData<Vertex>();
        indices=buffer.GetIndexData<ushort>();
    }
    private float Unit() => (float)random.NextDouble();
    private static Vector2 Direction(float a) => new(Mathf.Cos(a), Mathf.Sin(a));

    private void Quad(Vector2 a, Vector2 b, float time, Color parameters)
    {
        int k = cursor*4, i = cursor*6;
        Color32 color = parameters;
        for (int j=0; j<4; j++)
        {
            var p = j<2 ? a : b;
            vertices[k+j]=new Vertex {
                position=new Vector3(p.x,time,p.y), color=color,
                texcoord=new Vector4(j%2*2-1,j<2 ? -1 : 1,0,0)
            };
        }
        indices[i]=(ushort)k; indices[i+1]=(ushort)(k+1); indices[i+2]=(ushort)(k+2);
        indices[i+3]=(ushort)(k+2); indices[i+4]=(ushort)(k+1); indices[i+5]=(ushort)(k+3);
        cursor++;
    }

    private void Scatter(int count, float start, float span, float r, bool falling)
    {
        for(int i=0;i<count;i++)
        {
            float t=start+span*Unit();
            bool rock=Unit() < (falling ? .61f : .225f);
            var p=Direction(Unit()*6.283185f)*r*(.87f+.22f*Unit());
            var c=new Color(rock ? .25f : 0,Unit(),Unit(),Unit());
            if(falling) c.r+=.5f;
            Quad(p,p,t,c);
        }
    }

    private void Fork(Vector2 a, Vector2 b, float t, float weight, int steps, bool twig)
    {
        Vector2 prev=a;
        for(int i=1;i<=steps;i++)
        {
            float h=i/(float)steps;
            var p=Vector2.Lerp(a,b,h)+Direction(Unit()*6.283185f)*(.06f+Unit()*.29f)*Mathf.Sin(h*Mathf.PI);
            Vector2 d=(p-prev).normalized;
            // Width runs across the strand. Store its normal in BA so joints
            // can overlap without a separate material for the halo.
            Quad(prev-d*.047f,p+d*.047f,t,new Color(1,weight*(1-.55f*h),.5f-.5f*d.y,.5f+.5f*d.x));
            if(!twig && i%6==3 && i<steps-2)
                Fork(p,p+new Vector2((Unit()-.5f)*5,1+Unit()*3),t,.31f,7,true);
            prev=p;
        }
    }

    internal static Mesh Bake(int seed)
    {
        var data=Mesh.AllocateWritableMeshData(1);
        Mesh mesh=null;
        try
        {
            var buffer=data[0];
            var d=new Debris(seed,buffer);
            d.Fill();
            if(d.cursor!=Quads) throw new System.InvalidOperationException("Caldera mesh count changed.");
            buffer.subMeshCount=1;
            var bounds=new Bounds(Vector3.zero,new Vector3(48,10,64));
            buffer.SetSubMesh(0,new SubMeshDescriptor(0,Quads*6,MeshTopology.Triangles)
                {vertexCount=Quads*4,bounds=bounds},MeshUpdateFlags.DontRecalculateBounds);
            mesh=new Mesh { name="Caldera / incandescent ejecta" };
            Mesh.ApplyAndDisposeWritableMeshData(data,mesh,MeshUpdateFlags.DontRecalculateBounds);
            data=default;
            mesh.bounds=bounds;
            return mesh;
        }
        catch
        {
            if(data.Length!=0)data.Dispose();
            if(mesh!=null)Object.Destroy(mesh);
            throw;
        }
    }

    private void Fill()
    {
        Scatter(475,.32f,.32f,5,false);
        Scatter(480,.61f,1.33f,5,false);
        Scatter(1100,2.08f,.36f,8,false);
        Scatter(1750,2.42f,2.61f,8,false);
        Scatter(900,5.09f,.32f,8,true);
        for(int i=0;i<15;i++)
        {
            float side=i%2==0 ? 1 : -1;
            float t=i<2 ? .5f+i*.78f : 2.11f+(i-2)*.216f;
            var a=Direction((Unit()-.5f)*1.84f)* (i<2 ? 5 : 8);
            a.x*=side;
            var b=a+new Vector2(side*(2+Unit()*6),7+Unit()*12);
            var knee=Vector2.Lerp(a,b,.32f)+new Vector2(side*(Unit()*3-1),Unit());
            Fork(a,knee,t,.92f,13,false);
            Fork(knee,b,t,.86f,28,false);
        }
    }
}
