using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Crucible.Blackglass;

// A draft belongs to one brush, never to a map, pawn or saved game. Each
// edit has one undo step. Preview and commit share the same set operation.
internal sealed class Footprint
{
    internal readonly List<IntVec3> cells=new();
    internal readonly List<IntVec3> preview=new();
    readonly HashSet<IntVec3> union=new();
    readonly List<IntVec3[]> undo=new();
    internal bool CanUndo=>undo.Count!=0;
    internal void Project(List<IntVec3> stroke,bool remove){
        preview.Clear();union.Clear();
        if(remove){
            foreach(var c in stroke)union.Add(c);
            foreach(var c in cells)if(!union.Contains(c))preview.Add(c);
        }else{
            foreach(var c in cells){union.Add(c);preview.Add(c);}
            foreach(var c in stroke)if(union.Add(c))preview.Add(c);
        }
    }
    internal void Apply(){
        if(cells.SequenceEqual(preview))return;
        if(undo.Count==32)undo.RemoveAt(0);
        undo.Add(cells.ToArray());
        cells.Clear();cells.AddRange(preview);
    }
    internal void Clear(){preview.Clear();Apply();}
    internal void Undo(){
        if(!CanUndo)return;
        int i=undo.Count-1;
        cells.Clear();cells.AddRange(undo[i]);undo.RemoveAt(i);
    }
}

// RimWorld caches its DrawStyle workers across designators and maps.
// Keep the sampled path on the selected designator instead of the worker.
public sealed class FreeStroke : DrawStyle
{
    public override void Update(IntVec3 origin,IntVec3 target,List<IntVec3> buffer){
        buffer.Clear();
        if(Find.DesignatorManager.SelectedDesignator is GlassBrush b &&
           Find.DesignatorManager.Dragger.Dragging)b.Trace(origin,target,buffer);
        else buffer.Add(target);
    }
}

public sealed class GlassBrush:Designator
{
    readonly GlassCast cast;
    readonly Map origin;
    readonly Footprint plan=new();
    readonly List<IntVec3> stroke=new(), line=new(), visible=new(), additions=new();
    readonly HashSet<IntVec3> trail=new();
    readonly List<IntVec3> path=new();
    IntVec3 start=IntVec3.Invalid, tip=IntVec3.Invalid;
    readonly bool editing;
    bool erase;
    bool patch;
    // A click uses complete equal-distance rings. No arbitrary extra
    // corner when the remaining budget buys only part of a ring.
    static readonly IntVec3[] rings=Enumerable.Range(-10,21)
        .SelectMany(x=>Enumerable.Range(-10,21).Select(z=>new IntVec3(x,0,z)))
        .OrderBy(c=>c.LengthHorizontalSquared).ToArray();
    string issue;
    readonly Color held=new(.79f,.66f,1f), good=new(.99f,.85f,.61f), bad=new(1f,.31f,.19f);
    Rect panel;
    const float Width=490;
    static DesignatorManager Manager=>Find.DesignatorManager;
    static bool Dragging=>Manager.Dragger.Dragging;
    public GlassBrush(GlassCast cast,bool editing=false){
        this.editing=editing;
        this.cast=cast;origin=cast.pawn.Map;
        defaultLabel="Blackglass";defaultDesc="Draw one or more strokes. Use Erase to open gaps, then Cast to vitrify the marked ground.";
        icon=ContentFinder<Texture2D>.Get("Blackglass/Command");
    }
    public override DrawStyleCategoryDef DrawStyleCategory=>editing?GlassDefs.PSII_GlassShapes:GlassDefs.PSII_GlassQuick;
    public override bool AlwaysDoGuiControls=>true;
    public override bool DragDrawMeasurements=>false;
    public override bool DrawHighlight=>false;
    public override bool CanRemainSelected()=>cast.pawn.Spawned && origin==Find.CurrentMap && cast.pawn.Map==origin &&
        Find.Selector.IsSelected(cast.pawn) && !cast.pawn.Downed && !cast.pawn.Dead && cast.IsEnabledForPawn(out _);

    // Filtering bad tiles one by one silently changes what gets cast.
    public override AcceptanceReport CanDesignateCell(IntVec3 c)=>true;
    void EndStroke(){path.Clear();trail.Clear();start=tip=IntVec3.Invalid;}
    internal void Trace(IntVec3 a,IntVec3 b,List<IntVec3> result){
        if(start!=a){EndStroke();start=tip=a;trail.Add(a);path.Add(a);}
        if(b!=tip){
            // Connect skipped cells on fast pointer motion with the same
            // padded rasterization used by the native angled line.
            line.Clear();
            DefDatabase<DrawStyleDef>.GetNamed("AngledLine").DrawStyleWorker.Update(tip,b,line);
            foreach(var c in line)if(trail.Add(c))path.Add(c);
            if(trail.Add(b))path.Add(b);
            tip=b;
        }
        result.AddRange(path);
    }
    // Use the largest complete integer-radius disk. This is exactly
    // GenRadial's five/eight-cell footprint at 100/200% respectively.
    internal static int DiskRadius(int budget){
        int radius=0;
        while(radius<9 && GenRadial.NumCellsInRadius(radius+1)<=budget)radius++;
        return radius;
    }
    void ExpandClick(IntVec3 center){
        if(cast.CellProblem(center)!=null)return;
        int capacity=GenRadial.NumCellsInRadius(DiskRadius(cast.Budget));
        for(int first=1;first<capacity;){
            int end=first+1;
            while(end<rings.Length && rings[end].LengthHorizontalSquared==rings[first].LengthHorizontalSquared)end++;
            if(end>capacity)break;
            for(int i=first;i<end;i++){
                var cell=center+rings[i];
                if(cast.CellProblem(cell)!=null)continue;
                // Tessellate outward from the pointer. Only auto-generated
                // rings can omit obstacles. A dragged box stays exact.
                foreach(var off in GenAdj.CardinalDirections){
                    if(stroke.Contains(cell+off)){stroke.Add(cell);break;}
                }
            }
            first=end;
        }
    }
    void Project(IEnumerable<IntVec3> input){
        stroke.Clear();stroke.AddRange(input);
        // A paused game can reuse the preceding closed loop's cached
        // buffer on a new click at its start. No worker call means no path.
        if(Dragging && Manager.SelectedStyle?.DrawStyleWorker is FreeStroke &&
           path.Count==0 && stroke.Count>1){
            stroke.Clear();stroke.Add(UI.MouseCell());
        }
        patch=!editing && stroke.Count==1;
        if(patch)ExpandClick(stroke[0]);
        plan.Project(stroke,erase);
        issue=erase?null:cast.Problem(plan.preview);
    }
    void Show(List<IntVec3> cells,Color color,float strength){
        if(cells.Count==0)return;
        Color fill=color;fill.a=strength;
        var mat=SolidColorMaterials.SimpleSolidColorMaterial(fill);
        var view=Find.CameraDriver.CurrentViewRect;
        visible.Clear();
        foreach(var c in cells)if(c.InBounds(origin)&&view.Contains(c)){
            visible.Add(c);CellRenderer.RenderCell(c,mat);
        }
        if(visible.Count>0)GenDraw.DrawFieldEdges(visible,color);
    }
    public override void SelectedUpdate(){
        if(!Dragging||Manager.SelectedStyle?.DrawStyleWorker is not FreeStroke)EndStroke();
        if(Dragging)Project(Manager.Dragger.CellBuffer);
        else{
            stroke.Clear();issue=null;patch=false;
            if((erase || plan.cells.Count==0) && !OverControls() && UI.MouseCell().InBounds(origin)){
                var cell=UI.MouseCell();
                stroke.Add(cell);
                patch=!editing;
                if(patch)ExpandClick(cell);
                plan.Project(stroke,erase);
                if(!erase)issue=cast.Problem(plan.preview);
            }
        }
        GenDraw.DrawRadiusRing(cast.pawn.Position,cast.GetRangeForPawn(),new Color(.94f,.67f,.54f,.68f));
        if(!editing){
            Show(stroke,issue==null?held:bad,.34f);return;
        }
        bool valid=cast.Problem(plan.cells)==null;
        Show(plan.cells,valid?held:bad,.34f);
        additions.Clear();
        foreach(var c in stroke)if(erase==plan.cells.Contains(c))additions.Add(c);
        Show(additions,erase||issue!=null?bad:good,.36f);
    }
    bool OverControls(){
        var p=UI.MousePositionOnUIInverted;
        return p.y>=panel.yMin && p.x<=panel.xMax && panel.width>0;
    }
    public override void DesignateSingleCell(IntVec3 c)=>DesignateMultiCell(new[]{c});
    public override void DesignateMultiCell(IEnumerable<IntVec3> input){
        // The raw buffer keeps off-map cells too. Never silently
        // shrink a dragged rectangle into an unrelated single click.
        // Update even when a fast click starts and ends in the same
        // render frame. DragCells itself may still belong to the last drag.
        if(Dragging)Manager.Dragger.UpdateCellBuffer();
        Project(Dragging?Manager.Dragger.CellBuffer:input);
        if(issue!=null)Messages.Message(issue,MessageTypeDefOf.RejectInput,false);
        else if(editing)plan.Apply();
        else Commit();
        EndStroke();
    }
    public override void Deselected(){EndStroke();base.Deselected();}

    void Commit(){
        if(Manager.SelectedDesignator!=this||(editing&&Dragging)||!CanRemainSelected())return;
        var selection=editing?plan.cells:plan.preview;
        var problem=cast.Problem(selection);
        if(problem!=null){Messages.Message(problem,MessageTypeDefOf.RejectInput,false);return;}
        var targets=selection.Select(c=>new GlobalTargetInfo(c,origin)).ToArray();
        Manager.Deselect();
        cast.CreateCastJob(targets);
    }
    public override void DrawMouseAttachments(){
        var e=Event.current;
        if(editing && !Dragging && e.type==EventType.KeyDown){
            if(KeyBindingDefOf.Accept.KeyDownEvent){e.Use();Commit();return;}
            if(e.control&&e.keyCode==KeyCode.Z){e.Use();plan.Undo();return;}
        }
        if(OverControls()||!Dragging&&(editing||stroke.Count==0))return;
        if(!editing && patch && issue==null)return; // Leave the centre of a tap target visible.
        string note=issue??(!editing?(Dragging?"Release to cast":"Click or drag"):erase?"Release to erase":"Release to add");
        GenUI.DrawMouseAttachment(null,$"{plan.preview.Count} / {cast.Budget}    {note}",0f,default,null,issue==null?Color.white:bad,true,new Color(.07f,.05f,.09f,.92f));
    }
    public override void DoExtraGuiControls(float leftX,float bottomY){
        if(editing)base.DoExtraGuiControls(leftX,bottomY);
        panel=editing?new Rect(leftX+200,bottomY-90,Width,90):new Rect(leftX,bottomY-66,504,66);
        Find.WindowStack.ImmediateWindow(17363650,panel,WindowLayer.GameUI,Controls,true,false,1f);
    }
    void BeginEdit(){
        if(!Dragging && CanRemainSelected())Manager.Select(new GlassBrush(cast,true));
    }
    void QuickControls(){
        var prior=GUI.color;
        GUI.color=issue==null?held:bad;
        Widgets.Label(new Rect(12,7,334,26),$"Blackglass    {stroke.Count} / {cast.Budget}    ·    {cast.Sensitivity.ToStringPercent()} sensitivity");
        GUI.color=prior;
        Widgets.Label(new Rect(12,33,336,26),$"Click for radius {DiskRadius(cast.Budget)} or drag a rectangle");
        var button=new Rect(362,13,130,40);
        if(Widgets.ButtonText(button,"Edit shape",true,true,!Dragging))BeginEdit();
        TooltipHandler.TipRegion(button,"Paint, combine and erase cells before casting. Available while running or paused.");
    }
    void ToggleErase()=>erase=!erase;
    void ClearDraft()=>plan.Clear();
    void Controls(){
        if(Manager.SelectedDesignator!=this)return;
        if(!editing){QuickControls();return;}
        int total=Dragging?plan.preview.Count:plan.cells.Count;
        string error=Dragging?issue:plan.cells.Count==0?null:cast.Problem(plan.cells);
        string label=Manager.SelectedStyle?.LabelCap.ToString();
        var prior=GUI.color;
        GUI.color=error==null?held:bad;
        Widgets.Label(new Rect(12,7,214,28),$"Blackglass   {total} / {cast.Budget}   ·   {cast.Sensitivity.ToStringPercent()}");
        GUI.color=prior;
        Widgets.Label(new Rect(222,7,262,28),error??(erase?"Erase   ·   Drag across marked cells":label+"   ·   Drag to add"));
        int budget=cast.Budget;
        Widgets.DrawBoxSolid(new Rect(12,34,466,3),new Color(.24f,.27f,.31f));
        float step=466f/Mathf.Max(1,budget);
        if(total>0)Widgets.DrawBoxSolid(new Rect(12,34,Mathf.Min(466,total*step),3),error!=null?bad:good);
        if(error==null&&total>0)Widgets.DrawBoxSolid(new Rect(12,34,Mathf.Min(total,plan.cells.Count)*step,3),held);
        bool Button(float x,float w,string text,bool active,string help,Color color){
            var rect=new Rect(x,46,w,34);
            GUI.color=active&&!Dragging?color:new Color(.56f,.56f,.56f);
            bool hit=Widgets.ButtonText(rect,text,true,true,active&&!Dragging);
            GUI.color=prior;
            TooltipHandler.TipRegion(rect,help);
            return hit&&active&&!Dragging;
        }
        if(Button(12,98,erase?"Draw":"Erase",true,"Switch between adding and erasing cells.",erase?good:Color.white))ToggleErase();
        if(Button(115,83,"Undo",plan.CanUndo,"Undo one stroke or clear.  Ctrl+Z",Color.white))plan.Undo();
        if(Button(203,80,"Clear",plan.cells.Count>0,"Remove all marked cells.",Color.white))ClearDraft();
        if(Button(288,190,"Cast   [Enter]",plan.cells.Count>0&&error==null,"Cast on all marked cells. Right-click the map to cancel.",good))Commit();
    }
}


