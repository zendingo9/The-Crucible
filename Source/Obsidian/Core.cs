using System;
using System.Collections.Generic;
using System.Linq;
using Verse;
using Verse.AI;
using Verse.Sound;
using RimWorld;
using VanillaPsycastsExpanded;
using UnityEngine;
namespace Crucible.Obsidian;

public sealed class Core:Pawn
{
    public const int Reach=18;
    public Pawn Owner;
    public float Integrity,Maximum;
    private float channelScale=1f;
    public int Life,Strength;
    public bool Hot;
    // Post always holds the saved defensive order, including during pursuit.
    public bool Hunt=>Hot&&Connected;
    internal float PlatePower=>def.tools[0].power;
    public IntVec3 Post=IntVec3.Invalid;
    public int Born,Hit=-1000,Slash=-1000,Switch=-1000,Repair=-1000;
    public Vector3 Pressure,Swipe,Glide;
    int ready,plan,windup;
    Pawn prey;
    IntVec3 goal=IntVec3.Invalid;
    bool sounded;
    readonly HeatVoice bondVoice=new();
    public int Now=>Find.TickManager.TicksGame;
    public bool Connected=>Owner!=null&&Owner.Spawned&&Owner.Psycasts()?.CurrentlyChanneling is Anneal a&&a.Linked(this);
    internal float Resistance(bool thermal)=>Mathf.Lerp(thermal?.48f:.16f,.68f,Bond);
    internal float RepairRate=>6f*channelScale;
    internal float StrikeDamage=>24f*channelScale;
    internal const float Penetration=.34f;
    internal const int Windup=14, Recovery=53;
    public float Rate=>Hot?3.6f:3f;
    public float Bond=>Connected&&!Hot?Mathf.Clamp01(Strength/240f):0;
    public string Order=>Hunt?"Attack":Post.IsValid?"Hold ground":"Guard";
    public string Mode=>!Connected?"Unassisted":Hot?"Stoke":"Reforge";
    public override string LabelNoCount=>"obsidian core";
    public override string LabelShort=>"obsidian core";
    public void Initialize(Pawn p){
        Owner=p;Born=Now;Life=5400;
        Integrity=Maximum=Mathf.Max(1,Mathf.Round(200*Thermal.Scale(p)));
    }
    public override void SpawnSetup(Map map,bool respawningAfterLoad){
        base.SpawnSetup(map,respawningAfterLoad);
        map.GetComponent<Furnace>().Living.Add(this);
        if(!respawningAfterLoad)ForgeDefs.PSII_Form.PlayOneShot(this);
    }
    public override void DynamicDrawPhaseAt(DrawPhase phase,Vector3 loc,bool flip=false){}
    protected override void DrawAt(Vector3 loc,bool flip=false){}
    public override void DeSpawn(DestroyMode mode=DestroyMode.Vanish){
        if(Spawned){
            StopLink();
            var show=Map.GetComponent<Furnace>();show.Living.Remove(this);
            if(!sounded)show.Break(this);
        }
        base.DeSpawn(mode);
    }
    public override void Kill(DamageInfo? dinfo=null,Hediff exactCulprit=null){
        if(!Destroyed)Destroy();
    }
    // One continuous shell. Catch incoming damage here to avoid organic
    // injuries, bleeding, independent healing and permanent body-part loss.
    public override void PreApplyDamage(ref DamageInfo dinfo,out bool absorbed){
        absorbed=true;
        if(!Spawned||Integrity<=0||dinfo.Amount<=0)return;
        float reduction=Resistance(dinfo.Def.armorCategory?.defName=="Heat");
        float loss=dinfo.Amount*(1f-reduction);
        Integrity=Mathf.Max(0,Integrity-loss);
        Pressure=dinfo.Instigator!=null&&dinfo.Instigator.Spawned?(dinfo.Instigator.DrawPos-DrawPos).Yto0().normalized:Vector3.right;
        if(Now-Hit>18)ForgeDefs.PSII_Ring.PlayOneShot(this);
        Hit=Now;plan=0;
        if(Integrity<=0){StopLink();if(!sounded){Map.GetComponent<Furnace>().Break(this);sounded=true;}}
    }
    public override void ExposeData(){
        base.ExposeData();
        Scribe_References.Look(ref Owner,"anchorPawn");
        Scribe_Values.Look(ref Integrity,"obsidianIntegrity");Scribe_Values.Look(ref Maximum,"obsidianMaximum");
        Scribe_Values.Look(ref Post,"obsidianPost",IntVec3.Invalid);
        Scribe_Values.Look(ref Life,"obsidianLife");Scribe_Values.Look(ref Born,"obsidianBorn");
        Scribe_Values.Look(ref channelScale,"channelStrength",1f);
        Scribe_Values.Look(ref Hot,"stoked");Scribe_Values.Look(ref Strength,"interlock");
        Scribe_Values.Look(ref ready,"nextContact");
        Scribe_Values.Look(ref windup,"contactAt");Scribe_References.Look(ref prey,"committedFoe");
    }
    public void ChangeChannel(bool stoke){
        if(!Connected)return;
        channelScale=stoke ? Thermal.DamageScale(Owner) : Thermal.Scale(Owner);
        Hot=stoke;Strength=0;
        SyncCondition(stoke?AnnealStates.PSII_Stoke:AnnealStates.PSII_Reforge);
        Switch=Now;
        (stoke?ForgeDefs.PSII_Vent:ForgeDefs.PSII_Fold).PlayOneShot(this);
        Replan();
    }
    // The shell is the only damage model. The channel hediff is a live
    // record of the link and never applies a second layer of modifiers.
    private bool conditionKnown;
    private HediffDef recorded;
    private void SyncCondition(HediffDef desired){
        if(conditionKnown && recorded==desired)return;
        foreach(var def in new[]{AnnealStates.PSII_Reforge,AnnealStates.PSII_Stoke}){
            var h=health.hediffSet.GetFirstHediffOfDef(def);
            if(h!=null && desired!=def)health.RemoveHediff(h);
            if(h==null && desired==def)health.AddHediff(def);
        }
        recorded=desired;
        conditionKnown=true;
    }
    internal void Disconnect(){
        SyncCondition(null);
        // The VPE finish action and the explicit cancel may both arrive.
        // Let the voice own a single release, never a second chime on death.
        if(bondVoice.Stop()&&Spawned&&Integrity>0)ForgeVoices.PSII_Unlink.PlayOneShot(this);
        if(!Hot&&Strength==0)return;
        Strength=0;Hot=false;Replan();
    }
    public void StopLink(){
        if(Owner?.CurJobDef==ForgeDefs.PSII_Annealing&&Owner.CurJob.targetA.Thing==this)
            Owner.jobs.EndCurrentJob(JobCondition.InterruptForced);
        Disconnect();
    }
    public void SustainTick(){
        bondVoice.Maintain(this,Hot?ForgeVoices.PSII_Bellows:ForgeVoices.PSII_Inlay,Bond);
        if(Hot)return;
        Strength=Math.Min(240,Strength+1);
        if(Integrity>=Maximum)return;
        Integrity=Mathf.Min(Maximum,Integrity+RepairRate/60f);
        if(Now-Repair>=42)Repair=Now;
    }
    public void Guard(){if(Hunt)return;Post=IntVec3.Invalid;Replan();}
    public bool CanHold(IntVec3 p)=>Spawned&&p.InBounds(Map)&&!p.Fogged(Map)&&p.Walkable(Map)&&
        (p==Position||p.GetFirstPawn(Map)==null)&&this.CanReach(p,PathEndMode.OnCell,Danger.Deadly);
    public void Hold(IntVec3 p){
        if(Hunt)return;
        if(!CanHold(p)){Messages.Message("The Core needs a reachable, unoccupied cell.",MessageTypeDefOf.RejectInput,false);return;}
        Post=p;Replan();
    }
    public void Attack(){
        if(!Connected||!Hot)return;
        // Request a fresh target without cancelling a committed strike.
        plan=0;goal=IntVec3.Invalid;
    }
    void Replan(){
        if(Spawned)pather.StopDead();
        goal=IntVec3.Invalid;plan=0;prey=null;windup=0;
    }
    public void Retry(){plan=Now+18;goal=IntVec3.Invalid;}
    public override string GetInspectString(){
        var s=$"{Order}   ·   {Mode}   ·   {(Life+59)/60} s\nIntegrity   {Integrity:0} / {Maximum:0}     ·     {Owner?.LabelShort}";
        if(Connected)s+=Hot?$"\nPursuing   ·   +{Rate:0.#} heat/s":$"\nInterlock {Bond:P0}   ·   +{Rate:0.#} heat/s   ·   {(Integrity>=Maximum?"Intact":$"Repair {RepairRate:0.#}/s")}";
        return s;
    }
    static Texture2D Icon(string key)=>ContentFinder<Texture2D>.Get("OC/"+key);
    Command_Action Button(string icon,string title,string note,Action action)=>new(){defaultLabel=title,defaultDesc=note,icon=Icon(icon),action=action};
    public Command_Action CancelButton()=>Button("End","End Anneal","Stop channeling immediately and return to the defensive order.",StopLink);
    public override IEnumerable<Gizmo> GetGizmos(){
        if(Faction!=Faction.OfPlayer)yield break;
        if(Hunt){
            yield return Button("Attack","Attack","Pursuit is active. Reassess nearby targets within the link. Ending Stoke restores the last defensive order.",Attack);
        }else{
            yield return Button("Guard","Guard","Screen the summoner. Stand and fight when engaged, then return.",Guard);
            yield return new Command_Target{defaultLabel="Hold",defaultDesc="Defend a reachable cell and strike enemies within reach. Do not pursue.",
                icon=Icon("Hold"),targetingParams=new TargetingParameters{canTargetLocations=true,canTargetBuildings=false,canTargetPawns=false,canTargetItems=false,validator=t=>CanHold(t.Cell)},
                action=t=>Hold(t.Cell)};
        }
        if(Connected){
            yield return Hot?Button("Reforge","Reforge","Return to the defensive order and begin repairs.",()=>ChangeChannel(false)):
                Button("Stoke","Stoke","Trade reinforcement and repair for pursuit and full-strength attacks.",()=>ChangeChannel(true));
            yield return CancelButton();
        }
        yield return Button("Dismiss","Dismiss Core","End the manifestation and its channel.",()=>{if(Spawned)Destroy();});
    }

    protected override void Tick(){
        base.Tick();
        if(!Spawned)return;
        if(Integrity<=0||Owner==null||!Owner.Spawned||Owner.Map!=Map||Owner.Dead||Downed||--Life<=0){Destroy();return;}
        if(!Connected)Disconnect();
        else if(!conditionKnown)SyncCondition(Hot?AnnealStates.PSII_Stoke:AnnealStates.PSII_Reforge);
        // Combat collision in PawnUtility depends on the nearby-hostile
        // flag. A watchful Core is braced even between AI scans.
        mindState.anyCloseHostilesRecently=true;
        Vector3 dir=pather.MovingNow?(pather.nextCell-Position).ToVector3().normalized:Vector3.zero;
        Glide=Vector3.Lerp(Glide,dir,.14f);
    }
    bool Enemy(Pawn x)=>x!=null&&x!=this&&x.Spawned&&x.Map==Map&&!x.Dead&&!x.Downed&&
        x.HostileTo(this)&&!x.Position.Fogged(Map)&&!InvisibilityUtility.IsHiddenFromPlayer(x);
    bool Touch(Pawn p)=>this.CanReachImmediate(p,PathEndMode.Touch)&&Position.DistanceToSquared(p.Position)<=2;
    bool Within(IntVec3 p)=>Owner.Position.DistanceToSquared(p)<=Reach*Reach&&GenSight.LineOfSight(Owner.Position,p,Map,true);
    // Resolve contact from the guardian, not the summoner. Re-evaluate
    // every scan so a withdrawing enemy cannot drag Guard away. An attacker
    // already within reach takes priority over a distant screening position.
    Pawn Contact(){
        Pawn best=null;
        int highest=-1;
        foreach(var cell in GenRadial.RadialCellsAround(Position,1.5f,true)){
            if(!cell.InBounds(Map))continue;
            foreach(var t in cell.GetThingList(Map)){
                if(t is not Pawn p||!Enemy(p)||!Touch(p))continue;
                var focus=p.CurJob?.targetA.Thing;
                int score=focus==Owner ? 3 : focus==this ? 2 : 1;
                if(score>highest){best=p;highest=score;}
            }
        }
        return best;
    }
    Pawn Pick(bool chase){
        Pawn best=null;
        float score=chase?400:110;
        foreach(var x in Map.mapPawns.AllPawnsSpawned){
            int d=(chase?Position:Owner.Position).DistanceToSquared(x.Position);
            if(d>=score||!Enemy(x)||!GenSight.LineOfSight(Position,x.Position,Map,true))continue;
            if(chase&&(!Within(x.Position)||!this.CanReach(x,PathEndMode.Touch,Danger.Deadly)))continue;
            best=x;score=d;
        }
        return best;
    }
    IntVec3 Screen(Pawn foe){
        var own=Owner.Position;
        if(foe==null&&Position.DistanceToSquared(own)<=4&&Position!=own)return Position;
        if(foe!=null&&Touch(foe)&&Position.DistanceToSquared(own)<=5)return Position;
        var best=Position;float score=float.MaxValue;
        foreach(var off in GenAdj.AdjacentCells){
            var cell=own+off;
            if(!cell.InBounds(Map)||!cell.Walkable(Map)||cell!=Position&&cell.GetFirstPawn(Map)!=null)continue;
            float cost=foe==null?cell.DistanceToSquared(Position):cell.DistanceToSquared(foe.Position)+.04f*cell.DistanceToSquared(Position);
            if(cost>=score||!this.CanReach(cell,PathEndMode.OnCell,Danger.Deadly))continue;
            best=cell;score=cost;
        }
        return best;
    }
    void Go(IntVec3 p){
        if(Position==p){if(pather.Moving)pather.StopDead();goal=p;return;}
        if(p==goal&&pather.Moving)return;
        goal=p;pather.StartPath(p,PathEndMode.OnCell);
    }
    public float Wind=>windup>Now?Mathf.Clamp01(1-(windup-Now)/(float)Windup):0;
    public void Act(){
        if(!Spawned||Owner==null||!Owner.Spawned||Owner.Map!=Map||Integrity<=0)return;
        if(Now-Born<38||stances.stunner.Stunned)return;
        if(windup!=0){
            if(!Enemy(prey)){prey=null;windup=0;plan=0;return;}
            if(Now<windup)return;
            windup=0;ready=Now+Recovery;
            if(Touch(prey)){
                Swipe=(prey.DrawPos-DrawPos).Yto0().normalized;
                Slash=Now;
                if(Hunt){
                    ForgeDefs.PSII_Surge.PlayOneShot(this);
                    prey.TakeDamage(new DamageInfo(DamageDefOf.Blunt,StrikeDamage,Penetration,instigator:this,intendedTarget:prey));
                }else{
                    // Native hit, dodge, armour and sound for a light plate
                    // strike. Keep the same windup/recovery as the heavy hit.
                    // Use the plate, never a contextual terrain attack.
                    var plate=verbTracker.AllVerbs.First(v=>v.tool==def.tools[0]);
                    meleeVerbs.TryMeleeAttack(prey,plate);
                }
            }
            prey=null;plan=0;
        }
        if(Now<plan)return;
        plan=Now+10;
        if(!Hunt&&Post.IsValid&&!Post.Walkable(Map)){Post=IntVec3.Invalid;Messages.Message("The Core's post is blocked. Returning to guard.",this,MessageTypeDefOf.NeutralEvent,false);}
        bool chase=Hunt;
        bool hold=!chase && Post.IsValid;
        if(hold && Post!=Position){
            // On return from Stoke a raider can be standing on the saved
            // post. Defend its edge instead of pushing through the raider.
            var intruder=Post.GetFirstPawn(Map);
            if(!Enemy(intruder)){Go(Post);return;}
            if(!Touch(intruder)){
                if(goal!=Post||!pather.Moving){
                    goal=Post;pather.StartPath(intruder,PathEndMode.Touch);
                }
                return;
            }
        }
        var foe=Contact() ?? (hold?null:Pick(chase));
        if(foe!=null)rotationTracker.FaceTarget(foe);
        if(foe!=null&&Touch(foe)){
            Go(Position);
            if(Now>=ready){
                prey=foe;windup=Now+Windup;
                Swipe=(foe.DrawPos-DrawPos).Yto0().normalized;
            }
            return;
        }
        // Close the last few cells on an enemy attacking the owner.
        // Otherwise screen normally. Only Stoke pursues a departing target.
        if(foe!=null && (chase || (foe.CurJob?.targetA.Thing==Owner &&
            foe.Position.DistanceToSquared(Owner.Position)<=36 &&
            Position.DistanceToSquared(Owner.Position)<=36 &&
            this.CanReach(foe,PathEndMode.Touch,Danger.Deadly)))){
            if(goal!=foe.Position||!pather.Moving){
                goal=foe.Position;pather.StartPath(foe,PathEndMode.Touch);
            }
        }
        else Go(hold?Post:Screen(foe));
    }
}
