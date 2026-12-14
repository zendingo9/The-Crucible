using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.Sound;
using UnityEngine;
using DrawProperty=Waylith.Rendering.DrawProperty;
using DrawPropertyBlock=Waylith.Rendering.DrawPropertyBlock;
using V4=System.Numerics.Vector4;

namespace Crucible.Cinderbrand;

// Transient light only. The VEF job owns warmup/save/load and the only
// damage event. Never serialize a second pending strike in this component.
public sealed class BrandLights : MapComponent
{
    sealed class Mark
    {
        public Pawn from,to;
        public int last;
        public float time,seed;
        public bool hit;
        public Vector3 point,source;
        public readonly DrawProperty[] data=new DrawProperty[3];
    }
    readonly List<Mark> marks=new();
    public BrandLights(Map map):base(map){}
    static int Now=>Find.TickManager.TicksGame;

    Mark Active(Pawn a,Pawn b,out bool fresh){
        foreach(var m in marks)if(!m.hit&&m.from==a&&m.to==b){fresh=false;return m;}
        fresh=true;
        var mark=new Mark{from=a,to=b,seed=((Now*73+b.thingIDNumber*19)&511)*.0187f};
        marks.Add(mark);return mark;
    }

    internal void Gather(Pawn a,Pawn b,int left,int total){
        var m=Active(a,b,out bool fresh);
        m.last=Now;
        m.time=-.45f*Mathf.Clamp01((float)left/Mathf.Max(1,total));
        if(fresh && left>=total-2)BrandDefs.PSII_CinderDraw.PlayOneShot(a);
    }
    internal void Strike(Pawn a,Pawn b){
        var m=Active(a,b,out _);
        m.last=Now;m.hit=true;
        // The core follows a moving pawn. Debris and cooling vapour
        // inherit the exact contact point, even if this hit downs it.
        m.point=Chest(b);m.source=Chest(a);
        BrandDefs.PSII_CinderStrike.PlayOneShot(new TargetInfo(b.Position,map));
    }
    public override void MapComponentTick(){
        for(int i=marks.Count-1;i>=0;i--){
            var m=marks[i];
            if(Now-m.last>(m.hit?90:1))marks.RemoveAt(i);
        }
    }
    static Vector3 Chest(Pawn p)=>p.DrawPos+new Vector3(0,0,p.GetPosture()==PawnPosture.Standing ? -.016f : 0f);
    bool Visible(Pawn p)=>p.Spawned&&p.Map==map&&!p.Position.Fogged(map)&&!InvisibilityUtility.IsHiddenFromPlayer(p);

    [StaticConstructorOnStartup]
    static class Light
    {
        internal static readonly Mesh quad=TextureAtlasHelper.CreateMeshForUV(new Rect(0,0,1,1),.5f);
        // Separate queues keep the black core over the crossing thread.
        internal static readonly Material thread=new(BrandDefs.PSII_BrandLight){renderQueue=3101};
        internal static readonly Material flare=new(BrandDefs.PSII_BrandLight){renderQueue=3102};
        internal static readonly int Point=Shader.PropertyToID("_Point"),Origin=Shader.PropertyToID("_Origin"),Frame=Shader.PropertyToID("_Frame");
    }

    static bool prepared;
    public override void MapComponentDraw(){
        if(Find.CurrentMap!=map)return;
        // Waylith compiles on first use. A transparent sample in the
        // first map frame keeps that cost out of the 27-tick cast.
        if(!prepared){
            var init=new Mark();
            init.data[0]=DrawProperty.Vector(Light.Point,V4.Zero);
            init.data[1]=DrawProperty.Vector(Light.Origin,V4.Zero);
            Draw(init,Light.flare,Find.CameraDriver.MapPosition.ToVector3Shifted(),Quaternion.identity,.1f,.1f,2);
            prepared=true;
        }
        if(marks.Count==0)return;
        foreach(var m in marks){
            float t=m.hit?(Now-m.last)/60f:m.time;
            if(!m.hit&&(!Visible(m.from)||!Visible(m.to)))continue;
            Vector3 a=m.hit?m.source:Chest(m.from);
            Vector3 b=m.hit?m.point:Chest(m.to);
            if(b.ToIntVec3().Fogged(map))continue;
            Vector3 c=m.hit&&Visible(m.to)&&!m.to.Dead&&t<.49f?Chest(m.to):b;
            // Limit the following light to the vicinity of the hit.
            // A sprinter can pull free of it, without a second flash.
            Vector3 drift=c-b;drift.y=0f;
            c=b+Vector3.ClampMagnitude(drift,1.94f);
            m.data[0]=DrawProperty.Vector(Light.Point,new V4(b.x,b.z,c.x,c.z));
            m.data[1]=DrawProperty.Vector(Light.Origin,new V4(a.x,a.z,t,m.seed));
            // Limit the narrow transfer pass to a rotated strip. All curves
            // are evaluated in world coordinates, at the live endpoints.
            if(t<-.045f){
                Vector3 delta=b-a;delta.y=0;
                float span=delta.magnitude;
                if(span>.02f){
                    Quaternion rot=Quaternion.AngleAxis(-Mathf.Atan2(delta.z,delta.x)*Mathf.Rad2Deg,Vector3.up);
                    Draw(m,Light.thread,(a+b)*.5f,rot,span+1.4f,3.55f,0);
                }
            }
            Draw(m,Light.flare,b,Quaternion.identity,6.4f,6.4f,1);
        }
    }
    static void Draw(Mark m,Material mat,Vector3 pos,Quaternion rot,float w,float h,int pass){
        pos.y=AltitudeLayer.MoteOverheadLow.AltitudeFor();
        m.data[2]=DrawProperty.Vector(Light.Frame,new V4(pass,0,0,0));
        Graphics.DrawMesh(Light.quad,Matrix4x4.TRS(pos,rot,new Vector3(w,1,h)),mat,0,null,0,new DrawPropertyBlock(m.data));
    }
}
