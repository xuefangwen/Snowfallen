using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.UI;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.addons.mega_text;
using SnowfallenMod.DongmingCode.Mechanics;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using SnowfallenMod.DongmingCode.Cards;
using SnowfallenMod.DongmingCode.Character;

namespace SnowfallenMod.SnowfallenCode.Patches;

[HarmonyPatch(typeof(NCard), nameof(NCard.UpdateVisuals))]
public static class DongmingCardMoonlightVisualPatch
{
    private const string VanillaStarIcon = "res://images/packed/sprite_fonts/star_icon.png";
    private const string MoonIcon = "res://Snowfallen/Images/Charui/Moonlight/moon_text_icon.png";
    private static readonly FieldInfo StarIconField = AccessTools.Field(typeof(NCard), "_starIcon");
    private static readonly FieldInfo UnplayableStarIconField = AccessTools.Field(typeof(NCard), "_unplayableStarIcon");
    private static readonly FieldInfo DescriptionLabelField = AccessTools.Field(typeof(NCard), "_descriptionLabel");

    [HarmonyPostfix]
    public static void Postfix(NCard __instance)
    {
        CardModel? model = __instance.Model;

        // Card-library entries are canonical card prototypes and do not have a
        // mutable Owner.  Reading CardModel.Owner here throws
        // CanonicalModelException while the encyclopedia grid is being built.
        // Identify Dongming cards by their model type instead; this works for
        // both normal in-run cards and canonical library cards.
        if (model is not DongmingCard)
            return;

        Texture2D? icon = ResourceLoader.Load<Texture2D>(MoonIcon);
        if (icon is not null)
        {
            (StarIconField?.GetValue(__instance) as TextureRect)?.Set("texture", icon);
            (UnplayableStarIconField?.GetValue(__instance) as TextureRect)?.Set("texture", icon);
        }

        if (DescriptionLabelField?.GetValue(__instance) is MegaCrit.Sts2.addons.mega_text.MegaRichTextLabel label)
        {
            label.Text = label.Text.Replace(VanillaStarIcon, MoonIcon);
        }
    }
}

[HarmonyPatch(typeof(NCard), "UpdateStarCostVisuals")]
internal static class DongmingMoonlightCostVisualPatch
{
    private static readonly FieldInfo LabelField = AccessTools.Field(typeof(NCard), "_starLabel");
    private static readonly FieldInfo IconField = AccessTools.Field(typeof(NCard), "_starIcon");
    private static readonly FieldInfo UnplayableField = AccessTools.Field(typeof(NCard), "_unplayableStarIcon");
    private static readonly FieldInfo PretendField = AccessTools.Field(typeof(NCard), "_pretendCardCanBePlayed");

    internal static void Postfix(NCard __instance, PileType pileType)
    {
        if (__instance.Model is not DongmingCard moon || !moon.HasMoonlightCost ||
            __instance.Visibility != ModelVisibility.Visible) return;
        if (LabelField.GetValue(__instance) is not MegaLabel label ||
            IconField.GetValue(__instance) is not TextureRect icon) return;
        int cost = moon.GetMoonlightCostWithModifiers();
        label.SetTextAutoSize(moon.HasMoonlightCostX ? "X" : cost.ToString());
        icon.Visible = true;
        icon.Texture = ResourceLoader.Load<Texture2D>("res://Snowfallen/Images/Charui/Moonlight/moon_text_icon.png");
        bool inHand = pileType == PileType.Hand && moon.IsMutable && moon.Owner?.PlayerCombatState is not null;
        bool insufficient = inHand && cost > MoonlightMechanics.Amount(moon.Owner);
        bool pretend = (bool)PretendField.GetValue(__instance)!;
        Color color = insufficient && !pretend ? StsColors.red :
            inHand && cost < moon.CanonicalMoonlightCost ? StsColors.green : StsColors.cream;
        Color outline = insufficient && !pretend ? StsColors.unplayableEnergyCostOutline :
            inHand && cost < moon.CanonicalMoonlightCost ? StsColors.energyGreenOutline : StsColors.defaultStarCostOutline;
        label.AddThemeColorOverride("font_color", color);
        label.AddThemeColorOverride("font_outline_color", outline);
        if (UnplayableField.GetValue(__instance) is TextureRect unplayable)
        {
            unplayable.Texture = icon.Texture;
            unplayable.Visible = inHand && !moon.CanPlay(out var reason, out _) &&
                (reason & (UnplayableReason.EnergyCostTooHigh | UnplayableReason.StarCostTooHigh)) == 0;
        }
    }
}

[HarmonyPatch(typeof(NCard), "UpdateStarCostText")]
internal static class DongmingMoonlightCostTextPatch
{
    private static void Postfix(NCard __instance) =>
        DongmingMoonlightCostVisualPatch.Postfix(__instance, __instance.DisplayingPile);
}

