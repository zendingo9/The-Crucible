using RimWorld;
using UnityEngine;
using Verse;

namespace Crucible.Obsidian;

[DefOf]
internal static class AnnealStates
{
    public static HediffDef PSII_Reforge=null, PSII_Stoke=null;
    static AnnealStates()=>DefOfHelper.EnsureInitializedInCtor(typeof(AnnealStates));
}

public sealed class AnnealState:Hediff
{
    public override string LabelInBrackets=>pawn is Core c && c.Connected ?
        (c.Hot ? $"{c.StrikeDamage:0.#} blunt" : $"{c.Bond:P0} reinforced") : null;
}

// Ordinary body-part bars always read healthy on a Core. Use a native
// inspection tab with the actual shell and link, without fictitious injuries.
public sealed class ITab_CoreHealth:ITab
{
    public ITab_CoreHealth()
    {
        size=new Vector2(444,326);
        labelKey="TabHealth";
    }
    // Vanilla draws "Healthy" from organic body parts above the selected
    // pawn's inspect string even with a custom tab. Redirect that one row
    // for this class only. Do not change summaryHealth or combat AI.
    internal static bool DrawIntegrity(WidgetRow __0,Thing __1,Texture2D ___HealthTex,Texture2D ___BarBGTex)
    {
        if(__1 is not Core c)return true;
        __0.FillableBar(93,16,c.Integrity/Mathf.Max(1,c.Maximum),$"{c.Integrity:0.#} / {c.Maximum:0}",___HealthTex,___BarBGTex);
        return false;
    }

    protected override void FillTab()
    {
        if(SelPawn is not Core c)return;
        GameFont font=Text.Font;
        TextAnchor anchor=Text.Anchor;
        Color color=GUI.color;
        bool active=c.Connected, stoke=active&&c.Hot, repair=active&&!c.Hot;
        Color accent=repair?new Color(1f,.75f,.43f):stoke?new Color(1f,.5f,.58f):new Color(.68f,.81f,.92f);
        float missing=Mathf.Max(0,c.Maximum-c.Integrity);
        void Row(int y,string title,string value,bool highlight=false)
        {
            GUI.color=new Color(.76f,.8f,.85f);
            Text.Anchor=TextAnchor.MiddleLeft;
            Widgets.Label(new Rect(16,y,152,26),title);
            GUI.color=highlight?accent:Color.white;
            Text.Anchor=TextAnchor.MiddleRight;
            Widgets.Label(new Rect(164,y,y==10?245:264,26),value);
        }
        void Bar(int y,float amount)
        {
            Widgets.DrawBoxSolid(new Rect(16,y,412,6),new Color(.1f,.1f,.1f));
            Widgets.DrawBoxSolid(new Rect(16,y,412*Mathf.Clamp01(amount),6),accent);
        }
        try
        {
            Text.Font=GameFont.Small;
            Row(10,"Shell integrity",$"{c.Integrity:0.0} / {c.Maximum:0.#}",true);
            Bar(41,c.Integrity/Mathf.Max(1,c.Maximum));
            Row(53,"Damage",missing>0?$"{missing:0.0} missing":"Intact");
            Row(79,"Repair",!repair?"Inactive":missing>0?$"+{c.RepairRate:0.#} integrity/s":$"Full  ·  {c.RepairRate:0.#}/s available",repair);
            GUI.color=Color.gray;Widgets.DrawLineHorizontal(16,113,412);
            Row(121,"Anneal",active?$"{c.Mode}  ·  {c.Rate:0.#} base heat/s":"Unassisted",active);
            Row(147,"Reinforcement",repair?$"{c.Bond:P0}":"Inactive",repair);
            Bar(179,c.Bond);
            Row(191,"Damage reduction",$"{c.Resistance(false):P1} other  ·  {c.Resistance(true):P1} heat");
            Row(217,"Melee",stoke?$"{c.StrikeDamage:0.#} blunt  ·  {Core.Penetration:P0} penetration":$"{c.PlatePower:0.#} base blunt  ·  defensive",stoke);
            Row(243,"Order",c.Order);
            GUI.color=new Color(.76f,.8f,.85f);
            Text.Anchor=TextAnchor.MiddleLeft;
            Widgets.Label(new Rect(16,273,412,44),stoke ?
                "Pursuit active. Ending Stoke restores the prior defensive order. No repairs or reinforcement." : repair ?
                "Protection builds over four seconds. Breaking the link ends reinforcement and repairs immediately." :
                "Guard and Hold use the plates defensively. Reforge repairs the shell. Stoke enables pursuit.");
        }
        finally{Text.Font=font;Text.Anchor=anchor;GUI.color=color;}
    }
}
