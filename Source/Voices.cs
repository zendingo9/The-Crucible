using Verse;
using RimWorld;
using Verse.Sound;

namespace Crucible;

[DefOf]
internal static class ForgeVoices
{
    public static SoundDef PSII_Column = null, PSII_Inlay = null, PSII_Bellows = null;
    public static SoundDef PSII_Unlink = null, PSII_Close = null;
    static ForgeVoices()=>DefOfHelper.EnsureInitializedInCtor(typeof(ForgeVoices));
}

// Audio handles belong to a live world emitter, never to a save. The next
// active tick can resume a loop after loading without replaying the attack.
internal sealed class HeatVoice
{
    private Sustainer active;
    private SoundDef timbre;
    internal void Maintain(Thing at,SoundDef voice,float pressure)
    {
        if(voice!=timbre) Stop();
        if(active==null || active.Ended){
            active=voice.TrySpawnSustainer(SoundInfo.InMap(at,MaintenanceType.PerTick));
            timbre=voice;
        }
        if(active==null)return;
        active.externalParams["CruciblePressure"]=pressure;
        active.Maintain();
    }
    internal bool Stop(){
        bool hadVoice=timbre!=null;
        active?.End(); active=null; timbre=null;
        return hadVoice;
    }
}

