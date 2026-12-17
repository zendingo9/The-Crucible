using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.Sound;

namespace Crucible.Crimson;

public sealed class CastBeam : VEF.Abilities.Ability
{
    public override bool ValidateTarget(LocalTargetInfo target, bool showMessages = true)
    {
        if (!base.ValidateTarget(target, showMessages)) return false;
        if (Beam.CanStart(pawn, target.Pawn)) return true;
        if (showMessages) Messages.Message("Choose another standing pawn within 3–24 cells and clear sight. The caster must be free to channel.", MessageTypeDefOf.RejectInput, false);
        return false;
    }

    public override void Cast(params GlobalTargetInfo[] targets)
    {
        if (targets.Length != 1 || targets[0].Thing is not Pawn other || !Beam.CanStart(pawn, other)) return;
        base.Cast(targets);
        Beam.Begin(pawn, other);
    }
}

public sealed class Channel : JobDriver
{
    public override bool TryMakePreToilReservations(bool errorOnFailed) => true;
    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedOrNull(TargetIndex.A);
        this.FailOnDespawnedOrNull(TargetIndex.B);
        var hold = ToilMaker.MakeToil("ChannelBeam");
        hold.defaultCompleteMode = ToilCompleteMode.Never;
        hold.handlingFacing = true;
        hold.tickAction = () => pawn.rotationTracker.FaceTarget(job.targetB);
        yield return hold;
    }
}

public sealed class Beam : Thing
{
    private Pawn source, target;
    private bool sourceJoined;
    private float scale=1f;
    private int age, releaseAt = -1, lastImpact = -1000;
    private Vector3 left, right;
    private Sustainer drone;

    private static bool Standing(Pawn p) => p != null && p.Spawned && !p.Dead && !p.Downed;
    private static bool CanChannel(Pawn p) => Standing(p) && !p.InMentalState && !p.stances.stunner.Stunned;
    private bool Holding(Pawn p) => p?.CurJob?.def == Defs.PSII_Lance_Channel && p.CurJob.targetA.Thing == this;
    private static bool InReach(Pawn a, Pawn b)
    {
        float distance = a.Position.DistanceTo(b.Position);
        return distance >= 3 && distance <= 24 && GenSight.LineOfSight(a.Position,b.Position,a.Map);
    }
    internal static bool CanStart(Pawn caster, Pawn other)
    {
        if (!CanChannel(caster) || !Standing(other) || caster == other || caster.Map != other.Map || !InReach(caster,other)) return false;
        foreach (Beam beam in caster.Map.listerThings.ThingsOfDef(Defs.PSII_Lance_ChannelSite))
            if (beam.releaseAt < 0 && beam.source == caster) return false;
        return true;
    }

    internal static void Begin(Pawn caster, Pawn other)
    {
        var fresh = (Beam)ThingMaker.MakeThing(Defs.PSII_Lance_ChannelSite);
        fresh.source = caster;
        fresh.scale=Thermal.DamageScale(caster);
        fresh.target = other;
        fresh.UpdateEnds();
        GenSpawn.Spawn(fresh, ((caster.DrawPos + other.DrawPos)*0.5f).ToIntVec3(),caster.Map);
    }

    private void UpdateEnds()
    {
        left = source.DrawPos;
        right = target.DrawPos;
        Vector3 n = (right-left).Yto0().normalized;
        left += 0.50f*n;
    }
    private void Join(Pawn p,Pawn other)
    {
        p.jobs.StartJob(JobMaker.MakeJob(Defs.PSII_Lance_Channel,this,other),JobCondition.InterruptForced);
    }

    protected override void Tick()
    {
        base.Tick();
        age++;
        if (releaseAt >= 0)
        {
            if (age-releaseAt >= 36) Destroy();
            return;
        }
        if (!CanChannel(source) || !Standing(target) || source.Map != Map || target.Map != Map || !InReach(source,target))
        { Release(); return; }

        // VEF completes its warmup job before this controller claims the caster.
        // An ordinary target never receives a channel job.
        if (!sourceJoined)
        {
            Join(source,target);
            sourceJoined = true;
            Defs.PSII_Lance_Intake.PlayOneShot(source);
        }
        if (!Holding(source)) { Release(); return; }
        UpdateEnds();
        TickBeam();
    }

    internal const int First=36, Step=100, Final=First+3*Step;
    private const int Packet=50;
    private readonly HashSet<Thing> inLine=new();
    private List<Thing> contacts=new();
    private List<int> ticks=new();

    // Trace the same live grid sightline as the channel, not the animated
    // corona. Integrate one exposure per thing per tick. A large building
    // crossing several cells still only intercepts the beam once.
    private void ExposeLine()
    {
        inLine.Clear();
        foreach(var c in GenSight.PointsOnLineOfSight(source.Position,target.Position))
        {
            if(c==source.Position || c==target.Position) continue;
            foreach(var t in c.GetThingList(Map))
            {
                if(t==source || t==target || !t.Spawned)continue;
                if(t is Pawn p ? !p.Dead : t.def.useHitPoints &&
                    t.def.category is ThingCategory.Item or ThingCategory.Plant or ThingCategory.Building)
                    inLine.Add(t);
            }
        }
        foreach(var t in inLine)
            if(!contacts.Contains(t)){contacts.Add(t);ticks.Add(0);}
        Flush(false);
    }
    // Batch fractions before vanilla injury rounding, including partial
    // packets on exit or interruption. At 100% this is 6 x 3 raw burn.
    private void Flush(bool end)
    {
        for(int i=contacts.Count-1;i>=0;i--)
        {
            Thing t=contacts[i];
            bool here=t!=null && t.Spawned && t.Map==Map && t is not Pawn{Dead:true};
            if(!end && here && inLine.Contains(t) && ++ticks[i]<Packet) continue;
            int count=ticks[i];
            contacts.RemoveAt(i);ticks.RemoveAt(i);
            if(here && count>0)
                t.TakeDamage(new DamageInfo(DamageDefOf.Burn,18f*scale*count/(Final-First),
                    .24f,(right-left).Yto0().AngleFlat(),source,intendedTarget:target));
        }
    }

    private void TickBeam()
    {
        if (age >= 23) MaintainDrone(Defs.PSII_Lance_GoldTone, age/(float)Final);
        if(age>=First && age<Final) ExposeLine();
        if (age < First || (age-First)%Step != 0) return;
        int pulse = (age-First)/Step;
        bool final = pulse == 3;
        lastImpact = age;
        Defs.PSII_Lance_GoldHit.PlayOneShot(target);
        if(final) ForgeVoices.PSII_Close.PlayOneShot(target);
        Vector3 direction = (target.DrawPos-source.DrawPos).Yto0();
        var info = new DamageInfo(DamageDefOf.Burn,6+2*pulse,.24f,direction.AngleFlat(),source);
        Thermal.Lance(target,info,pulse,scale);
        if (final || !Standing(target)) Release();
    }

    private void MaintainDrone(SoundDef sound,float pressure)
    {
        if (drone == null || drone.Ended) drone = sound.TrySpawnSustainer(SoundInfo.InMap(this,MaintenanceType.PerTick));
        if (drone == null) return;
        drone.externalParams["LanceIntensity"] = Mathf.Clamp01(pressure);
        drone.Maintain();
    }
    private void EndDrone() { drone?.End(); drone = null; }
    private void Release()
    {
        releaseAt = age;
        Flush(true);
        EndDrone();
        if (Holding(source)) source.jobs.EndCurrentJob(JobCondition.Succeeded);
    }
    public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
    {
        EndDrone();
        base.DeSpawn(mode);
    }

    protected override void DrawAt(Vector3 drawLoc,bool flip=false)
    {
        if ((right-left).sqrMagnitude <= 0.01f) return;
        CurrentFilm.Draw(left,right,age,releaseAt,thingIDNumber,age-lastImpact);
    }
    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref contacts,"intervening",LookMode.Reference);
        Scribe_Collections.Look(ref ticks,"exposureTicks",LookMode.Value);
        if(Scribe.mode==LoadSaveMode.PostLoadInit && (contacts==null || ticks==null || contacts.Count!=ticks.Count))
        { contacts=new();ticks=new(); }
        Scribe_Values.Look(ref scale,"crimsonStrength",1f);
        Scribe_References.Look(ref source,"source"); Scribe_References.Look(ref target,"target");
        Scribe_Values.Look(ref age,"age");
        Scribe_Values.Look(ref sourceJoined,"sourceJoined");
        Scribe_Values.Look(ref releaseAt,"releaseAt",-1); Scribe_Values.Look(ref lastImpact,"lastImpact",-1000);
        Scribe_Values.Look(ref left,"left"); Scribe_Values.Look(ref right,"right");
    }
}

[DefOf]
internal static class Defs
{
    public static ThingDef PSII_Lance_ChannelSite = null;
    public static JobDef PSII_Lance_Channel = null;
    public static ShaderDef PSII_Lance_CurrentFilm = null;
    public static SoundDef PSII_Lance_Intake = null, PSII_Lance_GoldTone = null, PSII_Lance_GoldHit = null;
    static Defs() => DefOfHelper.EnsureInitializedInCtor(typeof(Defs));
}
