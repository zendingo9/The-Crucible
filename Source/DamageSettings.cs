using System;
using UnityEngine;
using Verse;

namespace Crucible;

internal enum DamageRule { Original, Linear, Custom, Fixed }

public sealed class DamageSettings : ModSettings
{
    internal DamageRule Rule;
    // Integer percentages keep slider steps exact across locales and restarts.
    internal int Start = 200;
    internal int Ceiling = 300;

    internal void Restore()
    {
        Rule = DamageRule.Original;
        Start = 200;
        Ceiling = 300;
    }

    public override void ExposeData()
    {
        Scribe_Values.Look(ref Rule, "damageRule", DamageRule.Original);
        Scribe_Values.Look(ref Start, "startPercent", 200);
        Scribe_Values.Look(ref Ceiling, "ceilingPercent", 300);
        if (Scribe.mode == LoadSaveMode.LoadingVars)
        {
            if (!Enum.IsDefined(Rule)) Rule = DamageRule.Original;
            Start = Math.Clamp(Start, 100, 500);
            Ceiling = Math.Clamp(Ceiling, Start, 1000);
        }
    }

    internal float Multiplier(float sensitivity)
    {
        if (!(sensitivity > 0f)) return 0f;
        switch (Rule)
        {
            case DamageRule.Fixed: return 1f;
            case DamageRule.Linear: return float.IsFinite(sensitivity) ? sensitivity : Thermal.Scale(sensitivity);
            case DamageRule.Custom:
                if (Start == 200 && Ceiling == 300) return Thermal.Scale(sensitivity);
                float start = Start / 100f;
                if (sensitivity <= start) return sensitivity;
                // This continuation starts with slope one, then approaches the
                // selected ceiling. Matching the two controls makes a hard cap.
                float span = (Ceiling - Start) / 100f;
                if (span == 0f) return start;
                return start + span / (1f + span / (sensitivity - start));
            default: return Thermal.Scale(sensitivity);
        }
    }
}

public sealed class CrucibleMod : Mod
{
    internal static DamageSettings Settings { get; private set; }
    private int example = 500;
    private Vector2 scroll;

    public CrucibleMod(ModContentPack content) : base(content)
    {
        Settings = GetSettings<DamageSettings>();
    }

    public override string SettingsCategory() => "The Crucible";

    public override void DoSettingsWindowContents(Rect inRect)
    {
        const float height = 520f;
        bool scrolling = inRect.height < height || inRect.width < 775f;
        Rect panel = scrolling ? new Rect(0, 0, Mathf.Max(775, inRect.width - 18), height) : inRect;
        var oldFont = Text.Font;
        var oldAnchor = Text.Anchor;
        var oldColor = GUI.color;
        if (scrolling) Widgets.BeginScrollView(inRect, ref scroll, panel);
        GUI.BeginGroup(panel);
        try
        {
            float width = panel.width;
            float half = (width - 18) / 2;
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleLeft;
            if (Widgets.ButtonText(new Rect(width - 172, 0, 172, 36), "Restore defaults"))
                Settings.Restore();
            Heading(0, 0, width - 180, "Psychic sensitivity and damage");
            Widgets.Label(new Rect(0, 38, width, 30), "Applies to all casters in every colony. Active casts keep their strength until they end or switch modes.");
            Rules(half);
            Preview(half + 18, half);
            Widgets.Label(new Rect(0, 479, width, 38), "Costs, healing, protection, field sizes and the Core’s defensive strike keep their usual values.");
        }
        finally
        {
            Text.Font = oldFont;
            Text.Anchor = oldAnchor;
            GUI.color = oldColor;
            GUI.EndGroup();
            if (scrolling) Widgets.EndScrollView();
        }
    }

    private static void Heading(float x, float y, float width, string label)
    {
        Text.Font = GameFont.Medium;
        Widgets.Label(new Rect(x, y, width, 36), label);
        Text.Font = GameFont.Small;
    }

    private static void Rules(float width)
    {
        void Option(float y, DamageRule rule, string label, string detail)
        {
            Rect row = new(0, y, width, 59);
            if (Settings.Rule == rule) Widgets.DrawHighlightSelected(row);
            Widgets.DrawHighlightIfMouseover(row);
            if (Widgets.RadioButtonLabeled(new Rect(10, y, width - 20, 59), "", Settings.Rule == rule))
                Settings.Rule = rule;
            Widgets.Label(new Rect(12, y + 3, width - 48, 26), label);
            Muted(new Rect(12, y + 27, width - 48, 26), detail);
        }
        Option(81, DamageRule.Original, "Original", "Diminishing returns above 200%, approaching 3×.");
        Option(144, DamageRule.Linear, "Linear", "Damage rises in direct proportion, with no cap.");
        Option(207, DamageRule.Fixed, "Fixed", "Use base damage at any positive sensitivity.");
        Option(270, DamageRule.Custom, "Custom", "Choose where gains slow and their upper limit.");
        if (Settings.Rule == DamageRule.Custom)
        {
            Settings.Start = Slider(12, 338, width - 24, "Diminishing returns begin", Settings.Start, 100, 500, false);
            Settings.Ceiling = Slider(12, 399, width - 24, "Damage ceiling", Math.Max(Settings.Ceiling, Settings.Start), Settings.Start, 1000, true);
            Muted(new Rect(12, 450, width - 20, 26), Settings.Ceiling == Settings.Start
                ? "Damage stops increasing at this limit."
                : $"Set the ceiling to {Settings.Start / 100f:0.##}× for a hard cap.");
        }
    }

    private static int Slider(float x, float y, float width, string label, int value, int min, int max, bool factor)
    {
        int result = Mathf.RoundToInt(Widgets.HorizontalSlider(new Rect(x, y + 26, width, 24), value, min, max, true, roundTo: 25f));
        Widgets.Label(new Rect(x, y, width - 80, 26), label);
        Right(x + width, y, factor ? $"{result / 100f:0.##}×" : $"{result}%");
        return result;
    }

    private static void Right(float edge, float y, string label)
    {
        Text.Anchor = TextAnchor.MiddleRight;
        Widgets.Label(new Rect(edge - 85, y, 85, 26), label);
        Text.Anchor = TextAnchor.MiddleLeft;
    }

    private static void Muted(Rect rect, string label)
    {
        var color = GUI.color;
        GUI.color = new Color(.77f, .8f, .84f);
        Widgets.Label(rect, label);
        GUI.color = color;
    }

    private void Preview(float x, float width)
    {
        Widgets.DrawMenuSection(new Rect(x, 81, width, 394));
        x += 16;
        width -= 32;
        Heading(x, 90, width, "Damage preview");
        example = Slider(x, 132, width, "Example sensitivity", example, 25, 1000, false);
        float value = example / 100f;
        float original = Thermal.Scale(value), chosen = Settings.Multiplier(value);
        void Row(float y, string label, string left, string right)
        {
            Widgets.Label(new Rect(x, y, width - 160, 26), label);
            Right(x + width - 85, y, left);
            Right(x + width, y, right);
        }
        void Hit(float y, string label, float amount) =>
            Row(y, label, $"{amount * original:0.##}", $"{amount * chosen:0.##}");
        Row(194, "Effect", "Original", "Selected");
        Widgets.DrawLineHorizontal(x, 223, width);
        Widgets.DrawHighlight(new Rect(x - 4, 229, width + 8, 29));
        Row(230, "Multiplier", $"{original:0.##}×", $"{chosen:0.##}×");
        Hit(261, "Cinderbrand", 8);
        Hit(292, "Prominence · edge", 21);
        Hit(323, "Stoke · one strike", 24);
        Hit(354, "Crimson Lance · full beam", 36);
        Hit(385, "Caldera · full eruption", 153.6f);
        Widgets.DrawLineHorizontal(x, 418, width);
        Muted(new Rect(x, 423, width, 46), "Damage to a pawn before armour and resistances. The example slider only changes this preview.");
    }
}
