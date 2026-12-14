using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace Crucible;

// Only the artwork uses this cache. Gameplay checks the actual sight line
// again on each hit, regardless of camera, draw rate or culling.
internal sealed class SightSurface
{
    private bool[] clear;
    private Mesh mesh;
    private int last = -1;

    internal Mesh Get(Fan fan,Map map,int age)
    {
        // Keep the surface on the last visible footprint while the embers
        // cool. Refresh during travel so doors can open or close mid-cast.
        if (last>=0 && (age-last<9 || last>=200)) return mesh;
        last = age;
        Vector2 u=fan.axis;
        float breadth=fan.length*.5f+6;
        var mid=fan.axis*(fan.length*.5f);
        int x0=Mathf.FloorToInt(mid.x-breadth*1.42f);
        int x1=Mathf.CeilToInt(mid.x+breadth*1.42f);
        int z0=Mathf.FloorToInt(mid.y-breadth*1.42f);
        int z1=Mathf.CeilToInt(mid.y+breadth*1.42f);
        int stride=x1-x0+1, height=z1-z0+1;
        bool dirty=clear==null;
        clear??=new bool[height*stride];
        int i=0;
        for(int z=z0;z<=z1;z++)
        for(int x=x0;x<=x1;x++,i++)
        {
            float along=(x-mid.x)*u.x+(z-mid.y)*u.y;
            float across=(z-mid.y)*u.x-(x-mid.x)*u.y;
            bool seen=Mathf.Abs(along)<breadth+.75f && Mathf.Abs(across)<breadth+.75f
                && fan.Clear(fan.origin+new IntVec3(x,0,z),map);
            if (seen!=clear[i]) { dirty=true;clear[i]=seen; }
        }
        if (!dirty) return mesh;

        // Interpolate between sight samples at cell centres. Hide occluded
        // centres completely, feathering only the boundary between cells.
        Release();
        var vertices=new Vector3[clear.Length];
        var colors=new Color[clear.Length];
        var indices=new List<int>((height-1)*(stride-1)*6);
        for(i=0;i<clear.Length;i++)
        {
            int x=i%stride,z=i/stride;
            vertices[i]=new Vector3(x+x0,0,z+z0);
            colors[i]=clear[i]?Color.white:Color.black;
            if(x==0 || z==0 || !(clear[i]||clear[i-1]||clear[i-stride]||clear[i-stride-1]))continue;
            indices.Add(i-stride-1);indices.Add(i-1);indices.Add(i);
            indices.Add(i-stride-1);indices.Add(i);indices.Add(i-stride);
        }
        if(indices.Count>0)
        {
            mesh=new Mesh { name="Prominence / visible surface" };
            mesh.vertices=vertices;
            mesh.colors=colors;
            mesh.triangles=indices.ToArray();
            mesh.bounds=new Bounds(new Vector3(mid.x,0,mid.y),new Vector3(3*breadth,2,3*breadth));
        }
        return mesh;
    }

    internal void Release()
    {
        if (mesh!=null) Object.Destroy(mesh);
        mesh=null;
    }
}
