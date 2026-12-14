using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.AI;
using VanillaPsycastsExpanded;
using Ability=VEF.Abilities.Ability;

namespace Crucible.Obsidian;

[DefOf]
public static class ForgeDefs
{
    public static PawnKindDef PSII_Obsidian=null;
    public static JobDef PSII_GuardianDuty=null,PSII_Annealing=null;
    public static ShaderDef PSII_ObsidianLight=null;
    public static SoundDef PSII_Form=null,PSII_Fracture=null,PSII_Fold=null,PSII_Vent=null,PSII_Surge=null,PSII_Ring=null;
    static ForgeDefs()=>DefOfHelper.EnsureInitializedInCtor(typeof(ForgeDefs));
}

public class Summon:Ability
{
    bool Clear(IntVec3 c)=>c.InBounds(pawn.Map)&&!c.Fogged(pawn.Map)&&c.Standable(pawn.Map)&&c.GetFirstPawn(pawn.Map)==null;
    public override bool ValidateTarget(LocalTargetInfo t,bool showMessages=true){
        if(!base.ValidateTarget(t,showMessages))return false;
        if(Clear(t.Cell))return true;
        if(showMessages)Messages.Message("Choose an open cell for the Core.",MessageTypeDefOf.RejectInput,false);
        return false;
    }
    public override bool IsEnabledForPawn(out string reason){
        if(!base.IsEnabledForPawn(out reason))return false;
        if(pawn.Spawned&&pawn.Map.GetComponent<Furnace>().Living.Any(x=>x.Owner==pawn)){
            reason="Your Core is already present.";return false;
        }
        return true;
    }
    public override void Cast(params GlobalTargetInfo[] targets){
        if(!pawn.Spawned||targets.Length==0||!ValidateTarget(targets[0].Cell,false)||pawn.Map.GetComponent<Furnace>().Living.Any(x=>x.Owner==pawn))return;
        var core=(Core)PawnGenerator.GeneratePawn(ForgeDefs.PSII_Obsidian,pawn.Faction);
        core.Initialize(pawn);
        base.Cast(targets);
        GenSpawn.Spawn(core,targets[0].Cell,pawn.Map);
    }
}

public class Anneal:Ability,IChannelledPsycast
{
    Core target;
    bool fire,selection;
    public bool IsActive=>target!=null&&target.Spawned&&pawn.Spawned&&!pawn.Downed&&!pawn.Dead&&
        pawn.Map==target.Map&&pawn.CurJobDef==ForgeDefs.PSII_Annealing&&pawn.CurJob.targetA.Thing==target;
    public bool Linked(Core c)=>target==c&&IsActive;
    public override bool ValidateTarget(LocalTargetInfo t,bool showMessages=true){
        if(!base.ValidateTarget(t,showMessages))return false;
        if(t.Thing is Core c&&c.Spawned&&c.Owner==pawn&&c.Integrity>0)return true;
        if(showMessages)Messages.Message("Select your own Obsidian Core.",MessageTypeDefOf.RejectInput,false);
        return false;
    }
    // VEF calls DoTargeting twice for a single pawn. The second entry
    // follows OrderForceTarget and must finish the original cast, not reopen
    // the menu. Keep the tentative choice separate from a job in warmup.
    public override void DoTargeting(){
        if(currentTargetingIndex>=0){base.DoTargeting();return;}
        if(!pawn.Spawned||!IsEnabledForPawn(out _))return;
        void Choose(bool stoke){
            if(!pawn.Spawned||pawn.Map!=Find.CurrentMap||!IsEnabledForPawn(out _))return;
            selection=stoke;
            base.DoTargeting();
        }
        Find.WindowStack.Add(new FloatMenu(new List<FloatMenuOption>{
            new("Reforge   ·   Repair and reinforce",()=>Choose(false)),
            new("Stoke   ·   Pursue and attack",()=>Choose(true))
        }));
    }
    public override void PreCast(GlobalTargetInfo[] targets,ref bool immediate,Action startJob){
        if(targets.Length!=1||targets[0].Thing is not Core c||!ValidateTarget(c)){
            immediate=false;return;
        }
        fire=selection;
        base.PreCast(targets,ref immediate,startJob);
    }
    public override void Cast(params GlobalTargetInfo[] targets){
        if(targets.Length!=1||targets[0].Thing is not Core c||!ValidateTarget(c,false))return;
        target=c;
        // VPE registers this IChannelledPsycast in the normal Cast extension.
        base.Cast(targets);
        c.ChangeChannel(fire);
    }
    internal void Release(Core c){
        if(target!=c||target==null)return;
        target=null;
        c.Disconnect();
        var h=pawn.Psycasts();
        if(h?.CurrentlyChanneling==this)h.BeginChannelling(null);
    }
    public override Gizmo GetGizmo()=>IsActive?target.CancelButton():base.GetGizmo();
    public override void ExposeData(){
        base.ExposeData();
        Scribe_References.Look(ref target,"annealTarget");
        Scribe_Values.Look(ref fire,"vent");
    }
}

// Keep warmup and sustain on one VEF job. A new move order, stun or load
// can never leave a free-running effect scheduled on the construct.
public sealed class Sustain:VEF.Abilities.JobDriver_CastAbilityOnce
{
    protected override IEnumerable<Toil> MakeNewToils(){
        foreach(var t in base.MakeNewToils())yield return t;
        var c=TargetA.Thing as Core;
        AddFinishAction(_=>{
            if(pawn.Psycasts()?.CurrentlyChanneling is Anneal a)a.Release(c);
            else if(c!=null&&c.Owner==pawn)c.Disconnect();
        });
        var sustain=ToilMaker.MakeToil("Anneal");
        sustain.defaultCompleteMode=ToilCompleteMode.Never;
        sustain.handlingFacing=true;
        sustain.AddPreTickAction(()=>{
            if(c==null||!c.Connected||pawn.InMentalState||pawn.stances.stunner.Stunned||
               pawn.Position.DistanceToSquared(c.Position)>Core.Reach*Core.Reach||
               !GenSight.LineOfSight(pawn.Position,c.Position,pawn.Map,true)){
                EndJobWith(JobCondition.InterruptForced);return;
            }
            pawn.rotationTracker.FaceTarget(c);
            // Same flags as VPE Hurricane. RimWorld owns gain scaling,
            // reservations and the player's choice to permit overflow.
            if(!pawn.psychicEntropy.TryAddEntropy(c.Rate/60f,c,true,false)){
                Messages.Message("Anneal ended at the neural heat limit.",pawn,MessageTypeDefOf.NeutralEvent,false);
                EndJobWith(JobCondition.Succeeded);return;
            }
            if(c.Connected)c.SustainTick();
        });
        yield return sustain;
    }
}

public sealed class DutyGiver:ThinkNode_JobGiver
{
    protected override Job TryGiveJob(Pawn pawn)=>JobMaker.MakeJob(ForgeDefs.PSII_GuardianDuty);
}
public sealed class DutyDriver:JobDriver
{
    public override bool TryMakePreToilReservations(bool errorOnFailed)=>true;
    public override void Notify_PatherArrived(){}
    public override void Notify_PatherFailed(){((Core)pawn).Retry();}
    protected override IEnumerable<Toil> MakeNewToils(){
        var duty=ToilMaker.MakeToil("Stand watch");
        duty.defaultCompleteMode=ToilCompleteMode.Never;
        duty.handlingFacing=true;
        duty.AddPreTickAction(()=>((Core)pawn).Act());
        yield return duty;
    }
}
