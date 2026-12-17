using System.Collections.Generic;
using RimWorld;
using Crucible;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.Sound;
using DrawProperty = Waylith.Rendering.DrawProperty;
using DrawPropertyBlock = Waylith.Rendering.DrawPropertyBlock;
using V4 = System.Numerics.Vector4;

namespace Caldera;

public sealed class OpenCaldera : VEF.Abilities.Ability
{
    private bool Exposed(IntVec3 c) => pawn.Spawned && c.IsValid && c.InBounds(pawn.Map) && !c.Roofed(pawn.Map);

    public override bool ValidateTarget(LocalTargetInfo target, bool showMessages = true)
    {
        if (!base.ValidateTarget(target, showMessages)) return false;
        if (Exposed(target.Cell)) return true;
        if (showMessages) Messages.Message("Caldera needs open sky.", MessageTypeDefOf.RejectInput, false);
        return false;
    }

    public override void Cast(params GlobalTargetInfo[] targets)
    {
        if (targets.Length != 1 || targets[0].Map != pawn.Map || !Exposed(targets[0].Cell)) return;
        base.Cast(targets);
        var vent = (Vent)ThingMaker.MakeThing(Defs.PSII_CalderaVent);
        vent.caller = pawn;
        // The final stat already includes VPE upgrades. Keep the committed
        // strength across load, equipment changes and loss of the caster.
        vent.intensity=Thermal.DamageScale(pawn);
        GenSpawn.Spawn(vent, targets[0].Cell, pawn.Map);
    }
}

public sealed class Vent : Thing
{
    internal Pawn caller;
    private int age;
    // Material construction on the first draw held up the initial impact in
    // native captures. Resolve the shared shaders after defs load instead.
    [StaticConstructorOnStartup]
    private static class Layers
    {
        internal static readonly Material Crust, Plume, Ejecta;
        static Layers()
        {
            Crust = new Material(Defs.PSII_Crust) { renderQueue = 3101 };
            Crust.SetTexture("_Rock", ContentFinder<Texture2D>.Get("Caldera/Scoria"));
            Plume = new Material(Defs.PSII_Plume) { renderQueue = 3161 };
            Plume.SetTexture("_Fire", ContentFinder<Texture2D>.Get("Caldera/Mantle"));
            Ejecta = new Material(Defs.PSII_Ejecta) { renderQueue = 3162 };
        }
    }
    private readonly HeatVoice column = new();
    private Mesh shards;
    private static readonly int Stage = Shader.PropertyToID("_Stage");
    private readonly DrawProperty[] properties = new DrawProperty[1];

    // Six initial and ten expanded contacts, one every 34 ticks.
    // Map the original film to this clock with normal-speed ignition,
    // rupture and collapse. The dormant scar has its original lifetime.
    internal const int Start=24, Interval=34, Rupture=Start+6*Interval, Collapse=Start+16*Interval;
    private float FilmAge => age switch {
        <=42 => age,
        <=213 => 42+(age-42)*75f/171f,
        <=252 => age-96,
        <=544 => 156+(age-252)*129f/292f,
        _ => age-(Collapse-309)
    };
    internal float intensity=1f;
    private readonly List<Thing> exposed=new();
    private readonly HashSet<Thing> visited=new();

    protected override void Tick()
    {
        base.Tick();
        ++age;
        // The sustained pressure ends on the visual collapse even at higher speeds.
        if(age>=Start && age<Collapse) column.Maintain(this, ForgeVoices.PSII_Column,age<Rupture?0f:1f);
        if(age==Collapse) column.Stop();
        switch (age)
        {
            case 1: Defs.PSII_Ignition.PlayOneShot(this); break;
            case 22: Shake(.11f); break;
            case Rupture-9: Defs.PSII_Rupture.PlayOneShot(this); break;
            case Rupture: Shake(.32f); break;
            case Collapse: Defs.PSII_Collapse.PlayOneShot(this); break;
            case Collapse+219: Destroy(); return;
        }
        // Saving the absolute age avoids reapplying the last interval on load.
        if (age>=Start && age<Collapse && (age-Start)%Interval==0)
            Scorch();
    }

    private void Shake(float amount)
    {
        if (Find.CurrentMap==Map && Find.CameraDriver.MapPosition.DistanceTo(Position)<23)
            Find.CameraDriver.shaker.DoShake(amount);
    }

    private static bool Eligible(Thing thing)
    {
        if (thing is Pawn p) return !p.Dead;
        if (!thing.def.useHitPoints) return false;
        return thing.def.category is ThingCategory.Building or ThingCategory.Plant or ThingCategory.Item;
    }

    private void Scorch()
    {
        bool expanded=age>=Rupture;
        bool kindle=age==Start || expanded && (age-Rupture)%(3*Interval)==0;
        // Three hotter flame fronts within the sustained eruption, at
        // ages 262, 364 and 466. Let Flame handle its own ignition checks.
        bool flare=expanded && (age-Rupture)%(3*Interval)==Interval;
        float dose=(!expanded?7f:flare?22f:12f)*intensity;
        Map map=Map;
        // Snapshot every occupied cell before any damage mutates cover or
        // spawns drops. Each open part of a multi-cell thing offers exposure,
        // but each distinct thing is charged only once in this interval.
        foreach(var cell in GenRadial.RadialCellsAround(Position,expanded?8f:5f,true))
        {
            if (!cell.InBounds(map)) continue;
            var roof=cell.GetRoof(map);
            if (roof?.isThickRoof==true || !GenSight.LineOfSight(Position,cell,map,true)) continue;
            foreach(var t in cell.GetThingList(map))
            {
                if (!Eligible(t)) continue;
                // An exterior wall supports the roof it protects. The wall's
                // exposed face still takes the hit, sheltered contents do not.
                if (roof!=null && !(t is Building && t.def.Fillage==FillCategory.Full)) continue;
                if (visited.Add(t)) exposed.Add(t);
            }
        }
        foreach (var t in exposed)
        {
            if (!t.Spawned || t.Map!=map) continue;
            if (t is Pawn p)
            {
                if (p.Dead) continue;
                // Contact heat and intermittent tongues of flame use the game's
                // own injury, armour and ignition rules. Flame alone can ignite.
                // Reduce exposure to living targets only. Thermal fracture of
                // terrain and objects retains the original impulse.
                Thermal.Contact(p,caller,dose*.8f,flare);
                if (!p.Spawned || p.Dead) continue;
                // No permanent stagger lock. A pawn can run out of the field.
                if (!p.Downed && (age==Start || age==Rupture))
                    p.stances.stagger.StaggerFor(30);
            }
            else
            {
                // Burn scales structure damage by flammability. Direct thermal
                // fracture must still work on stone, separate from ignition.
                t.TakeDamage(new DamageInfo(Defs.PSII_ThermalFracture,
                    dose*(t.def.category==ThingCategory.Building?2.5f:1.5f),instigator:caller));
            }
        }
        // Resolve surviving fuel after damage. The first impulse also catches
        // grass while it is still alive. Only fire can reach the outer ring.
        if(kindle)
        {
            foreach(var cell in GenRadial.RadialCellsAround(Position,expanded?9f:5f,true))
            {
                if(!cell.InBounds(map) || cell.Roofed(map) || !GenSight.LineOfSight(Position,cell,map,true))continue;
                bool rim=cell.DistanceToSquared(Position)>64;
                float chance=age==Start || age==Rupture ? (rim?.12f:.15f) : (rim?.045f:.06f);
                Thermal.IgniteCell(map,cell,caller,chance);
            }
        }
        exposed.Clear();
        visited.Clear();
    }

    protected override void DrawAt(Vector3 drawLoc, bool flip = false)
    {
        Vector3 c = Position.ToVector3Shifted();
        properties[0] = DrawProperty.Vector(Stage, new V4(c.x, c.z, FilmAge / 60f, thingIDNumber % 127));
        var block = new DrawPropertyBlock(properties);
        // Grass otherwise covers the entire crater in wet biomes. Draw above
        // low foliage but beneath the pawns walking across the cooling rock.
        c.y = AltitudeLayer.BuildingBelowTop.AltitudeFor();
        if (FilmAge >= 123)
            Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(c, Quaternion.identity, new Vector3(21,1,21)), Layers.Crust, 0, null, 0, block);
        if (FilmAge >= 459) return; // Only the underlying relief remains after 7.65 s.
        c.y = AltitudeLayer.MoteOverhead.AltitudeFor();
        Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(c + new Vector3(0,0,6), Quaternion.identity, new Vector3(44,1,56)), Layers.Plume, 0, null, 0, block);
        if (FilmAge < 435)
        {
            // One seeded batch per cast. Ballistics run in the vertex shader,
            // independent of render rate, pause and culling. Waylith exposes the
            // material clock to fragments only. Carry it on the unused Y basis.
            shards ??= Debris.Bake(thingIDNumber);
            Graphics.DrawMesh(shards, Matrix4x4.TRS(c, Quaternion.identity, new Vector3(1, 1 + FilmAge / 60f, 1)), Layers.Ejecta, 0, null, 0, block);
        }
    }

    internal void ReleaseMesh()
    {
        if (shards != null) UnityEngine.Object.Destroy(shards);
        shards = null;
    }

    public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
    {
        ReleaseMesh();
        column.Stop();
        base.DeSpawn(mode);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_References.Look(ref caller, "caller");
        Scribe_Values.Look(ref age, "age");
        Scribe_Values.Look(ref intensity,"calderaIntensity",1f);
    }
}

[DefOf]
internal static class Defs
{
    public static DamageDef PSII_ThermalFracture = null;
    public static ThingDef PSII_CalderaVent = null;
    public static ShaderDef PSII_Crust = null, PSII_Plume = null, PSII_Ejecta = null;
    public static SoundDef PSII_Ignition = null, PSII_Rupture = null, PSII_Collapse = null;
    static Defs() => DefOfHelper.EnsureInitializedInCtor(typeof(Defs));
}
