using System.Collections.Generic;
using Verse;
using Verse.Sound;
using UnityEngine;
using DrawProperty=Waylith.Rendering.DrawProperty;
using DrawPropertyBlock=Waylith.Rendering.DrawPropertyBlock;
using V4=System.Numerics.Vector4;

namespace Crucible.Obsidian;

// The pawn owns position, health and selection. The main-thread map pass
// can draw the tether behind the shell and finish the collapse after despawn.
public sealed class Furnace:MapComponent
{
    public readonly List<Core> Living=new();
    readonly List<(Vector3 pos,int start)> fading=new();
    public Furnace(Map m):base(m){}
    int Now=>Find.TickManager.TicksGame;
    public void Break(Core c){
        fading.Add((c.DrawPos,Now));
        ForgeDefs.PSII_Fracture.PlayOneShot(new TargetInfo(c.Position,map));
    }
    public override void MapComponentTick(){
        for(int i=fading.Count-1;i>=0;i--)if(Now-fading[i].start>=100)fading.RemoveAt(i);
    }

    [StaticConstructorOnStartup]
    static class Art
    {
        internal static readonly Mesh Quad=TextureAtlasHelper.CreateMeshForUV(new Rect(0,0,1,1),.5f);
        internal static readonly Material Light=new(ForgeDefs.PSII_ObsidianLight){renderQueue=3103};
        internal static readonly Material Bind=new(ForgeDefs.PSII_ObsidianLight){renderQueue=3101};
        internal static readonly int Body=Shader.PropertyToID("_Body"),Link=Shader.PropertyToID("_Link"),Motion=Shader.PropertyToID("_Motion"),Arc=Shader.PropertyToID("_Arc"),Origin=Shader.PropertyToID("_Origin"),Shock=Shader.PropertyToID("_Shock");
    }
    readonly DrawProperty[] data=new DrawProperty[6];
    static bool prepared;
    void Draw(Vector3 center,float width,float height,Vector3 origin,int kind,float angle=0){
        center.y=AltitudeLayer.MoteOverheadLow.AltitudeFor();
        data[4]=DrawProperty.Vector(Art.Origin,new V4(origin.x,origin.z,kind,0));
        Graphics.DrawMesh(Art.Quad,Matrix4x4.TRS(center,Quaternion.AngleAxis(angle,Vector3.up),new Vector3(width,1,height)),kind==1?Art.Bind:Art.Light,0,null,0,new DrawPropertyBlock(data));
    }
    void Render(Vector3 b,float time,Core c=null,bool prime=false){
        bool live=c!=null;
        bool link=live&&c.Connected;
        var a=link?c.Owner.DrawPos:b;
        a.z+=.015f;
        data[0]=DrawProperty.Vector(Art.Body,new V4(b.x,b.z,time,live?c.Integrity/c.Maximum:0f));
        data[1]=DrawProperty.Vector(Art.Link,live?new V4(link?(c.Hot?2:1):0,c.Bond,(Now-c.Switch)/60f,(Now-c.Repair)/60f):new V4(-1,0,8,8));
        data[2]=DrawProperty.Vector(Art.Motion,live?new V4(c.Glide.x,c.Glide.z,c.Wind,(Now-c.Hit)/60f):new V4(0,0,0,8));
        data[3]=DrawProperty.Vector(Art.Arc,live?new V4(c.Swipe.x,c.Swipe.z,(Now-c.Slash)/60f,c.thingIDNumber%337):new V4(0,0,8,1));
        data[5]=DrawProperty.Vector(Art.Shock,live?new V4(c.Pressure.x,c.Pressure.z,0,0):V4.Zero);
        if(prime){Draw(b,.12f,.12f,a,2);return;}
        if(link){
            var d=b-a;d.y=0;
            if(d.magnitude>.2f)Draw((a+b)*.5f,d.magnitude+1.25f,2.75f,a,1,-Mathf.Atan2(d.z,d.x)*Mathf.Rad2Deg);
        }
        float size=!live?5.35f:time<1.3f||Now-c.Slash<30?4.65f:3.34f;
        Draw(b,size,size,a,0);
    }
    public override void MapComponentDraw(){
        if(map!=Find.CurrentMap)return;
        // Warm the pipeline once on the first map, before the assembly animation.
        if(!prepared){Render(Find.CameraDriver.MapPosition.ToVector3Shifted(),0,null,true);prepared=true;}
        foreach(var c in Living)if(c.Spawned&&c.Integrity>0&&!c.Position.Fogged(map))Render(c.DrawPos,(Now-c.Born)/60f,c);
        foreach(var (pos,start) in fading)Render(pos,(Now-start)/60f);
    }
}
