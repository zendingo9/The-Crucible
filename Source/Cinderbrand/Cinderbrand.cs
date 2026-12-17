using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Crucible.Cinderbrand;

[DefOf]
internal static class BrandDefs
{
    public static HediffDef PSII_BrandPain=null;
    public static ShaderDef PSII_BrandLight=null;
    public static SoundDef PSII_CinderDraw=null, PSII_CinderStrike=null;
    static BrandDefs()=>DefOfHelper.EnsureInitializedInCtor(typeof(BrandDefs));
}

public sealed class Cinderbrand : VEF.Abilities.Ability
{
    public override float GetPowerForPawn()=>def.power*Thermal.DamageScale(pawn);
    public override string GetPowerForPawnDescription()=>
        $"Burn damage    {GetPowerForPawn():0.#} before armor";

    bool Eligible(Pawn who)=>pawn.Spawned && who!=null && who!=pawn &&
        who.Spawned && who.Map==pawn.Map && !who.Dead &&
        !who.Position.Fogged(pawn.Map) && !InvisibilityUtility.IsHiddenFromPlayer(who);

    public override bool ValidateTarget(LocalTargetInfo target,bool showMessages=true)
    {
        if(!base.ValidateTarget(target,showMessages))return false;
        if(Eligible(target.Pawn))return true;
        if(showMessages)Messages.Message("Choose a visible pawn other than yourself.",MessageTypeDefOf.RejectInput,false);
        return false;
    }

    public override void WarmupToil(Toil toil)
    {
        base.WarmupToil(toil);
        // Drive gathering from VEF's wait itself. A reloaded job resumes
        // at its remaining time, while an interrupted one stops refreshing.
        toil.AddPreTickAction(()=>{
            var target=pawn.CurJob?.GetTarget(TargetIndex.A).Pawn;
            if(!Eligible(target)||!CanHitTarget(target))return;
            int left=pawn.jobs.curDriver.ticksLeftThisToil;
            pawn.Map.GetComponent<BrandLights>().Gather(pawn,target,left,GetCastTimeForPawn());
        });
    }

    public override void Cast(params GlobalTargetInfo[] targets)
    {
        // Resolve exactly the pawn the player picked. Check again before
        // VPE spends focus in case a moving target has broken line of sight.
        if(targets==null||targets.Length!=1||targets[0].Thing is not Pawn who||
           !Eligible(who)||!ValidateTarget(who,false))return;
        float power=GetPowerForPawn();
        if(power<=0)return;
        base.Cast(targets);
        pawn.Map.GetComponent<BrandLights>().Strike(pawn,who);
        var result=who.TakeDamage(new DamageInfo(DamageDefOf.Burn,power,0f,instigator:pawn,intendedTarget:who));
        if(who.Dead || !who.RaceProps.IsFlesh || result.totalDamageDealt<=0)return;
        var pain=(BrandPain)who.health.hediffSet.GetFirstHediffOfDef(BrandDefs.PSII_BrandPain);
        float offset=.35f*Mathf.Clamp01(result.totalDamageDealt/power)/Mathf.Max(1f,who.HealthScale);
        if(pain==null){
            pain=(BrandPain)HediffMaker.MakeHediff(BrandDefs.PSII_BrandPain,who);
            pain.amount=offset;
            who.health.AddHediff(pain);
        }else{
            pain.amount=offset;
            pain.ageTicks=0;
            who.health.Notify_HediffChanged(pain);
        }
    }
}

// A single pain contribution enters HediffSet.CalculatePain before natural
// pain factors. Removing it leaves the actual injury and its pain untouched.
public sealed class BrandPain : Hediff
{
    internal float amount;
    public override float PainOffset=>amount;
    public override bool ShouldRemove=>ageTicks>=240 || base.ShouldRemove;
    public override string LabelInBrackets=>Mathf.CeilToInt((240-ageTicks)/60f)+" s";
    public override void ExposeData(){
        base.ExposeData();
        Scribe_Values.Look(ref amount,"brandPain");
    }
}

