using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace Crucible;

public sealed class Temper : VEF.Abilities.Ability
{
    private bool Eligible(Pawn who) => pawn.Spawned && who!=null && who.Spawned &&
        who.Map==pawn.Map && who.RaceProps.Humanlike && !who.Dead &&
        (who==pawn || !who.HostileTo(pawn)) && !who.health.hediffSet.HasHediff(TemperDefs.PSII_Tempered);

    public override bool ValidateTarget(LocalTargetInfo target,bool showMessages=true)
    {
        if(!base.ValidateTarget(target,showMessages)) return false;
        if(Eligible(target.Pawn)) return true;
        if(showMessages) Messages.Message("Choose yourself or a non-hostile humanlike pawn without an active mantle.",MessageTypeDefOf.RejectInput,false);
        return false;
    }

    public override void Cast(params GlobalTargetInfo[] targets)
    {
        // Revalidate before the VPE transaction if two casters chose the same pawn.
        if(targets.Length!=1 || targets[0].Thing is not Pawn wearer || !Eligible(wearer)) return;
        base.Cast(targets);
        var mantle=(Tempered)HediffMaker.MakeHediff(TemperDefs.PSII_Tempered,wearer);
        mantle.Duration=Mathf.Max(1,Mathf.RoundToInt(2700*Thermal.Scale(pawn)));
        wearer.health.AddHediff(mantle);
    }
}

// VPE reads Def.description directly for the tree and psysets. It also copies the
// text into a psytrainer at load time. Keep both templates so changing units while
// paused works in either direction, without polling or converting a displayed value.
internal static class TemperDescription
{
    private const string Token="[PSII_HeatTolerance]";
    private static readonly VEF.Abilities.AbilityDef Ability=DefDatabase<VEF.Abilities.AbilityDef>.GetNamed("PSII_Temper");
    private static readonly ThingDef Trainer=DefDatabase<ThingDef>.GetNamedSilentFail(
        ThingDefGenerator_Neurotrainer.PsytrainerDefPrefix+"_"+Ability.defName);
    private static readonly string AbilityText=Ability.description;
    private static readonly string TrainerText=Trainer?.description;

    internal static void Refresh()
    {
        float bonus=TemperDefs.PSII_Tempered.stages[0].statOffsets.GetStatOffsetFromList(StatDefOf.ComfyTemperatureMax);
        string offset=bonus.ToStringTemperatureOffset("F0");
        if(AbilityText?.Contains(Token)==true) Ability.description=AbilityText.Replace(Token,offset);
        if(TrainerText?.Contains(Token)==true)
        {
            Trainer.description=TrainerText.Replace(Token,offset);
            // In 1.7 ThingDef.DescriptionDetailed caches the first read. ClearCachedData
            // only resets the label. Invalidate just this psytrainer's detail panel.
            HarmonyLib.AccessTools.Field(typeof(ThingDef),"descriptionDetailedCached")?.SetValue(Trainer,null);
        }
    }
}

public sealed class Tempered : Hediff
{
    public int Duration=2700;
    public override bool ShouldRemove => ageTicks>=Duration || base.ShouldRemove;
    public override string LabelInBrackets => Mathf.CeilToInt((Duration-ageTicks)/60f)+" s";
    private int lastNote=-300;
    public int LastBurn {get; private set;}=-200;
    public float Heat {get; private set;}
    internal Vector2 wind=new(-1,.27f);
    private Vector2 point;
    private bool tracking;
    private Map bound;

    private void Track()
    {
        if(!pawn.Spawned || pawn.Map==bound) return;
        bound=pawn.Map;
        bound.GetComponent<Mantles>().Add(this);
        tracking=false;
    }

    public override void PostAdd(DamageInfo? info)
    {
        base.PostAdd(info);
        Track();
        if(pawn.Spawned) TemperDefs.PSII_TKindle.PlayOneShot(pawn);
    }

    public override void Notify_Spawned()
    {
        base.Notify_Spawned();
        bound=null;
        Track();
    }

    public override void TickInterval(int delta)
    {
        base.TickInterval(delta);
        if(!pawn.Spawned){bound=null;return;}
        Track();
        if(ageTicks>=29 && ageTicks-delta<29) TemperDefs.PSII_TBind.PlayOneShot(pawn);
        if(ageTicks/6!=(ageTicks-delta)/6 || !tracking) Sample();
    }

    private void Sample()
    {
        Vector3 pos=pawn.DrawPos;
        var here=new Vector2(pos.x,pos.z);
        Vector2 motion=tracking ? (here-point) : Vector2.zero;
        tracking=true; point=here;
        // Environmental sampling drives the drawing only. Health always
        // uses the native stage factors, even with no map or camera.
        float hot=Mathf.InverseLerp(38,88,pawn.AmbientTemperature);
        Vector2 fromFire=Vector2.zero;
        foreach(var c in GenRadial.RadialCellsAround(pawn.Position,3.6f,true))
        {
            if(!c.InBounds(bound)) continue;
            var f=c.GetFirstThing(bound,ThingDefOf.Fire) as Fire;
            if(f==null || !GenSight.LineOfSight(pawn.Position,c,bound)) continue;
            var dif=here-new Vector2(c.x+.5f,c.z+.5f);
            float w=Mathf.Clamp01((3.9f-dif.magnitude)*.41f)*Mathf.Clamp01(f.fireSize+.44f);
            hot=Mathf.Max(hot,w);
            fromFire+=dif.normalized*w;
        }
        if(hot>.56f && Heat<=.56f && ageTicks>38) Ring();
        Heat=Mathf.Lerp(Heat,hot,hot>Heat?.48f:.23f);
        float side=pawn.Rotation==Rot4.West?1:-1;
        Vector2 desired=new Vector2(.51f*side,.23f)+fromFire.normalized*hot-motion*4.25f;
        wind=Vector2.Lerp(wind,Vector2.ClampMagnitude(desired,1.3f),.34f);
    }

    private void Ring()
    {
        // A sustained fire can deal frequent small burns. Leave space
        // between notes so several contacts form one audible response.
        if(!pawn.Spawned || ageTicks-lastNote<112) return;
        lastNote=ageTicks;
        TemperDefs.PSII_TStress.PlayOneShot(pawn);
    }

    public override void Notify_PawnPostApplyDamage(DamageInfo info,float totalDamageDealt)
    {
        base.Notify_PawnPostApplyDamage(info,totalDamageDealt);
        if(info.Def!=DamageDefOf.Burn && info.Def!=DamageDefOf.Flame) return;
        LastBurn=ageTicks;
        Ring();
    }

    public override void PostRemoved()
    {
        base.PostRemoved();
        if(pawn.Spawned && !pawn.Dead) TemperDefs.PSII_TRelease.PlayOneShot(pawn);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        // Hediff owns ageTicks. Save the audible cooldown as well, but
        // re-sample the scene on load rather than keeping stale flames.
        Scribe_Values.Look(ref Duration,"mantleDuration",2700);
        Scribe_Values.Look(ref lastNote,"temperNote",-300);
    }
}

[DefOf]
internal static class TemperDefs
{
    public static HediffDef PSII_Tempered=null;
    public static ShaderDef PSII_Mantle=null;
    public static SoundDef PSII_TKindle=null, PSII_TBind=null, PSII_TStress=null, PSII_TRelease=null;
    static TemperDefs()=>DefOfHelper.EnsureInitializedInCtor(typeof(TemperDefs));
}

