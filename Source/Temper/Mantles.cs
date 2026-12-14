using System.Collections.Generic;
using System.Runtime.CompilerServices;
using RimWorld;
using UnityEngine;
using Verse;
using DrawProperty=Waylith.Rendering.DrawProperty;
using DrawPropertyBlock=Waylith.Rendering.DrawPropertyBlock;
using V4=System.Numerics.Vector4;

namespace Crucible;

public sealed class Mantles : MapComponent
{
    // These entries belong to the map only while their pawn is present.
    // After expiry only a visual echo remains. No stat or hediff lingers.
    private sealed class Trace
    {
        public Tempered mantle;
        public int released=-1;
    }
    private readonly List<Trace> active=new();
    public Mantles(Map map):base(map){}
    internal void Add(Tempered h)
    {
        foreach(var f in active) if(f.mantle==h) return;
        active.Add(new Trace{mantle=h});
    }

    public override void MapComponentTick()
    {
        int now=Find.TickManager.TicksGame;
        for(int i=active.Count-1;i>=0;i--){
            var f=active[i];
            var p=f.mantle.pawn;
            if(p==null || !p.Spawned || p.Map!=map || p.Dead ||
                (f.released>=0 && now-f.released>83)){active.RemoveAt(i);continue;}
            if(f.released<0 && !p.health.hediffSet.hediffs.Contains(f.mantle)) f.released=now;
        }
    }

    public override void MapComponentDraw()
    {
        if(active.Count==0 || Find.CurrentMap!=map) return;
        foreach(var f in active){
            var h=f.mantle;var p=h.pawn;
            if(!p.Spawned || p.Map!=map || p.Dead || p.Position.Fogged(map) ||
               !Find.CameraDriver.CurrentViewRect.ExpandedBy(4).Contains(p.Position) ||
               InvisibilityUtility.IsHiddenFromPlayer(p) || p.InBed()) continue;
            int time=f.released<0 ? h.ageTicks : h.Duration+Find.TickManager.TicksGame-f.released;
            Draw(h,time);
        }
    }

    [StaticConstructorOnStartup]
    private static class Film
    {
        public static readonly Shader shader=TemperDefs.PSII_Mantle.Shader;
        public static readonly int Phase=Shader.PropertyToID("_Phase"),
            Flow=Shader.PropertyToID("_Flow"),Cut=Shader.PropertyToID("_Cut");
        public static readonly Mesh sheet=TextureAtlasHelper.CreateMeshForUV(new Rect(0,0,1,1),3.84f);
    }

    // Match the 1.7 renderer's own dirty-frame update. At close zoom the
    // game draws individual layers and can otherwise leave the mask stale.
    // Use the existing alpha only and leave all pawn materials unchanged.
    [UnsafeAccessor(UnsafeAccessorKind.Method,Name="GetBlitMeshUpdatedFrame")]
    private static extern Mesh UpdateFrame(PawnRenderer renderer,PawnTextureAtlasFrameSet frames,
        Rot4 rotation,PawnDrawMode mode);

    private static void Draw(Tempered h,int age)
    {
        var p=h.pawn;
        var renderer=p.Drawer.renderer;
        bool up=p.GetPosture()==PawnPosture.Standing;
        var rot=up?p.Rotation:renderer.LayingFacing();
        if(!GlobalTextureAtlasManager.TryGetPawnFrameSet(p,out var atlas,out _,true)) return;
        int index=atlas.GetIndex(rot,PawnDrawMode.BodyAndHead);
        if(atlas.isDirty[index]) UpdateFrame(renderer,atlas,rot,PawnDrawMode.BodyAndHead);
        Rect uv=atlas.uvRects[index];
        Vector3 pos=p.DrawPos;
        pos.y=AltitudeLayer.MoteOverheadLow.AltitudeFor();
        var rotation=Quaternion.AngleAxis(renderer.BodyAngle(PawnRenderFlags.None),Vector3.up);
        var pose=Matrix4x4.TRS(pos,rotation,Vector3.one);
        // Only the current draw reads this span. Each pawn still samples its own
        // live atlas, posture and heat, without a heap array per frame.
        System.ReadOnlySpan<DrawProperty> settings = [
            DrawProperty.Vector(Film.Phase,new V4(age,h.Heat,age-h.LastBurn,p.thingIDNumber%83+128*h.Duration)),
            DrawProperty.Vector(Film.Flow,new V4(h.wind.x,h.wind.y,up?1:0,rot.AsInt)),
            DrawProperty.Vector(Film.Cut,new V4(uv.x,uv.y,uv.width,uv.height))
        ];
        // A render target must be on the material itself. Waylith substitutes
        // opaque white for main textures supplied as per-draw properties.
        var dye=MaterialPool.MatFrom(new MaterialRequest(atlas.atlas,Film.shader));
        Graphics.DrawMesh(Film.sheet,pose,dye,0,null,0,new DrawPropertyBlock(settings));
    }
}

