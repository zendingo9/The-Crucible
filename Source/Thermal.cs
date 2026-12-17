using RimWorld;
using Verse;
using UnityEngine;

namespace Crucible;

internal static class Thermal
{
    // The final stat already includes VPE upgrades, traits and apparel.
    // VPE remains responsible for its focus, heat and eligibility rules.
    internal static float Scale(Pawn pawn)=>Scale(pawn?.psychicEntropy?.PsychicSensitivity ?? 1f);
    // Only offensive casts use the player's damage rule. In particular,
    // uncapped damage must never become an uncapped area or duration.
    internal static float DamageScale(Pawn pawn)
    {
        float sensitivity = pawn?.psychicEntropy?.PsychicSensitivity ?? 1f;
        return CrucibleMod.Settings?.Multiplier(sensitivity) ?? Scale(sensitivity);
    }

    internal static float Scale(float sensitivity)
    {
        if (!(sensitivity>0f)) return 0f;
        return sensitivity<=2f ? sensitivity : 3f-1f/(sensitivity-1f);
    }
    static bool Protected(Pawn p)=>p.health?.hediffSet.HasHediff(TemperDefs.PSII_Tempered)==true;

    // Native cell chance includes terrain and the most flammable occupant.
    // One roll per cell, irrespective of stack size. Native fire owns spread.
    internal static void IgniteCell(Map map,IntVec3 cell,Pawn source,float chance)
    {
        if(cell.GetFirstThing(map,ThingDefOf.Fire)!=null)return;
        float fuel=FireUtility.ChanceToStartFireIn(cell,map);
        if(fuel>0 && Rand.Chance(chance*Mathf.Clamp01(fuel)))
            FireUtility.TryStartFireIn(cell,map,.32f,source);
    }

    internal static void Kindle(Pawn p, Pawn source, float damage)
    {
        if (damage<=0 || p.Dead || !p.Spawned || Protected(p)) return;
        if (Rand.Chance(.25f*FireUtility.ChanceToAttachFireFromEvent(p)))
            FireUtility.TryAttachFire(p,.2f,source);
    }

    // The native Flame worker checks this probability inside TakeDamage.
    // Restrict immunity to the pawn receiving this Caldera contact. Keep
    // Flame intact for genes, heat armor and every other damage modifier.
    [System.ThreadStatic] static Pawn protectedContact;
    internal static void Contact(Pawn target, Pawn caster, float dose, bool flare)
    {
        var previous=protectedContact;
        protectedContact=flare && Protected(target) ? target : null;
        try {
            target.TakeDamage(new DamageInfo(flare?DamageDefOf.Flame:DamageDefOf.Burn,dose,.12f,-1,caster));
        }
        finally { protectedContact=previous; }
    }
    internal static void GuardIgnition(Thing __0,ref float __result)
    {
        if (protectedContact!=null && __0==protectedContact) __result=0f;
    }

    internal static DamageWorker.DamageResult Lance(Thing target,DamageInfo info,int pulse,float scale)
    {
        info.SetAmount((6+2*pulse)*scale);
        var result=target.TakeDamage(info);
        if (pulse==3 && target is Pawn pawn) Kindle(pawn,info.Instigator as Pawn,result.totalDamageDealt);
        return result;
    }
}

