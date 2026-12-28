using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using System.Reflection;

namespace SnowfallenMod.SnowfallenCode.Orange;

// Native retain/innate text is inserted before the localized body. Move only the
// existing toss line after formatting, retaining every other native/custom line.
[HarmonyPatch]
public static class OrangeTossKeywordPositionPatch
{
    public static MethodBase TargetMethod() => AccessTools.GetDeclaredMethods(typeof(CardModel))
        .Single(method => method.Name == "GetDescriptionForPile" && method.GetParameters().Length == 3);
    [HarmonyPostfix]
    public static void Postfix(CardModel __instance, ref string __result)
    {
        if (__instance is not OrangeCard { TossCard: true }) return;
        string keyword = "[gold]" + new LocString("cards", "SNOWFALLENMOD-CHENG_ZI_PAO_YING_BI.title").GetFormattedText() + "[/gold]。";
        var lines = __result.Split('\n').ToList();
        int index = lines.FindIndex(line => line.Trim() == keyword);
        if (index <= 0) return;
        string existing = lines[index];
        lines.RemoveAt(index);
        lines.Insert(0, existing);
        __result = string.Join('\n', lines);
    }
}
