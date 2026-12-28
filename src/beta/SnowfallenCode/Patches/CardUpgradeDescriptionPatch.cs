using HarmonyLib;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using SnowfallenMod.DongmingCode.Cards;
using SnowfallenMod.SnowfallenCode.Cards;
using System.Reflection;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using SnowfallenMod.SnowfallenCode.Mechanics;

namespace SnowfallenMod.SnowfallenCode.Patches;

[HarmonyPatch(typeof(CardModel), "get_Description")]
public static class CardUpgradeDescriptionPatch
{
    private static readonly PropertyInfo VariableIndexer =
        typeof(LocString).GetProperty(
            "Item",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
        ?? throw new MissingMemberException(typeof(LocString).FullName, "Item");

    [HarmonyPostfix]
    public static void Postfix(CardModel __instance, ref LocString __result)
    {
        if (__instance is Ember ember)
        {
            LocString emberDescription = new(
                "cards",
                __instance is Annotation
                    ? "SNOWFALLENMOD-XUE_FANG_PI_ZHU.description"
                    : "SNOWFALLENMOD-XUE_FANG_YU_JIN.description");
            emberDescription.AddVariablesFrom(__result);
            decimal growth = EmberMechanics.DiscardGrowth(ember);
            SetVariable(emberDescription, "Growth", new DynamicVar("Growth", growth));
            SetVariable(emberDescription, "DiscardGrowthEffect", __instance is Annotation && growth > 0m
                ? $"\n进入弃牌堆时伤害增加{growth:0}。" : string.Empty);
            SetVariable(emberDescription, "DamageTarget", ember.IsAoe
                ? "对所有敌人"
                : string.Empty);
            ApplyFusionEffectLines(
                emberDescription,
                ember.ExhaustBlock,
                ember.VulnerableOnPlay,
                ember.WeakOnPlay,
                ember.AppliesTwist,
                ember.ExtraDrawOnPlay,
                ember.ReplayCount);
            SetVariable(emberDescription, "FusionSubjectEffect",
                ember.IsFusionSubject
                    ? "\n【融合主体】本次选择的弃牌堆余烬会依次消耗并融合到此牌。"
                    : string.Empty);
            __result = emberDescription;
            return;
        }

        if (__instance is WordsFlying wordsFlying)
        {
            LocString wordsFlyingDescription = new(
                "cards",
                "SNOWFALLENMOD-XUE_FANG_YAN_FEN_FEI.description");
            wordsFlyingDescription.AddVariablesFrom(__result);
            decimal growth = EmberMechanics.DiscardGrowth(wordsFlying);
            SetVariable(wordsFlyingDescription, "DiscardGrowthEffect", growth > 0m
                ? $"\n进入弃牌堆时伤害增加{growth:0}。" : string.Empty);
            ApplyFusionEffectLines(
                wordsFlyingDescription,
                wordsFlying.PlayBlock,
                wordsFlying.VulnerableOnPlay,
                wordsFlying.WeakOnPlay,
                wordsFlying.AppliesTwist,
                wordsFlying.ExtraDrawOnPlay,
                wordsFlying.ReplayCount);
            SetVariable(wordsFlyingDescription, "FusionSubjectEffect",
                wordsFlying.IsFusionSubject
                    ? "\n【融合主体】本次选择的消耗牌堆余烬会依次融合到此牌。"
                    : string.Empty);
            __result = wordsFlyingDescription;
            return;
        }

        if (!__instance.IsUpgraded)
        {
            return;
        }

        string locEntryKey = __instance switch
        {
            PickUpFirewood => "SNOWFALLENMOD-XUE_FANG_SHI_XIN.description.upgraded",
            BurnBook => "SNOWFALLENMOD-XUE_FANG_FEN_SHU.description.upgraded",
            AzureRiver => "SNOWFALLENMOD-XUE_FANG_WEI_JIANG_SHUI.description.upgraded",
            Preface => "SNOWFALLENMOD-XUE_FANG_XU_YAN.description.upgraded",
            AcceptMandate => "SNOWFALLENMOD-XUE_FANG_CHENG_MING.description.upgraded",
            LiaoYue => "SNOWFALLENMOD-DONG_MING_LIAO_YUE.description.upgraded",
            JinChangJie => "SNOWFALLENMOD-DONG_MING_JIN_CHANG_JIE.description.upgraded",
            CengNing => "SNOWFALLENMOD-DONG_MING_CENG_NING.description.upgraded",
            EJie => "SNOWFALLENMOD-DONG_MING_E_JIE.description.upgraded",
            _ => string.Empty
        };
        if (string.IsNullOrEmpty(locEntryKey))
        {
            return;
        }

        LocString replacement = new("cards", locEntryKey);
        replacement.AddVariablesFrom(__result);
        __result = replacement;
    }

    /// <summary>
    /// Builds the ember effect lines in the agreed order: block, debuffs
    /// (vulnerable/weak/twist), draw, then replay. Each line carries its own
    /// leading newline so an absent effect leaves no blank row behind.
    /// </summary>
    private static void ApplyFusionEffectLines(
        LocString description,
        decimal block,
        int vulnerable,
        int weak,
        bool appliesTwist,
        int extraDraw,
        int replayCount)
    {
        SetVariable(description, "BlockEffect", block > 0m
            ? $"\n获得{block:0}点格挡。"
            : string.Empty);

        List<string> debuffs = [];
        if (vulnerable > 0)
        {
            debuffs.Add($"{vulnerable}层易伤");
        }
        if (weak > 0)
        {
            debuffs.Add($"{weak}层虚弱");
        }
        if (appliesTwist)
        {
            debuffs.Add("1层扭转");
        }
        SetVariable(description, "DebuffEffect", debuffs.Count > 0
            ? $"\n施加{string.Join("、", debuffs)}。"
            : string.Empty);

        SetVariable(description, "DrawEffect", extraDraw > 0
            ? $"\n打出后抽{extraDraw}张牌。"
            : string.Empty);

        SetVariable(description, "ReplayEffect", replayCount > 0
            ? $"\n重放{replayCount}。"
            : string.Empty);
    }

    internal static void ApplyDiscardGrowthArgs(LocString description, IEmberCard ember)
    {
        decimal growth = EmberMechanics.DiscardGrowth(ember);
        if (ember is Ember) SetVariable(description, "Growth", new DynamicVar("Growth", growth));
        if (ember is Annotation or WordsFlying)
            SetVariable(description, "DiscardGrowthEffect", growth > 0m
                ? $"\n进入弃牌堆时伤害增加{growth:0}。" : string.Empty);
    }

    private static void SetVariable(
        LocString locString,
        string name,
        object value)
    {
        VariableIndexer.SetValue(locString, value, [name]);
    }
}

