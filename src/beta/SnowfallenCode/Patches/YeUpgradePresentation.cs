#nullable enable
using HarmonyLib;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Entities.Cards;
using SnowfallenMod.SnowfallenCode.Cards;
using System.Globalization;
using System.Reflection;

namespace SnowfallenMod.SnowfallenCode.Patches;

// 只在原版升级预览的描述生成期间标色，普通升级牌的描述不永久染绿。
[HarmonyPatch(typeof(CardModel),nameof(CardModel.GetDescriptionForUpgradePreview))]
public static class YeUpgradePresentation
{
    private static readonly AsyncLocal<int> Depth=new();
    public static string Number(decimal current,decimal original)=>
        Text(current.ToString(CultureInfo.InvariantCulture),current!=original);
    public static string Text(string text,bool changed=true)=>Depth.Value>0 && changed && text.Length>0
        ? "[green]"+text+"[/green]":text;
    [HarmonyPrefix]
    public static void Prefix(CardModel __instance)
    {if(__instance is YeHuiLingCard) Depth.Value++;}
    [HarmonyFinalizer]
    public static void Finalizer(CardModel __instance)
    {if(__instance is YeHuiLingCard) Depth.Value--;}
    [HarmonyPostfix]
    public static void Postfix(CardModel __instance,ref string __result)
    {
        if(__instance is not YeHuiLingCard || !__instance.IsUpgraded) return;
        // 仅比较本卡升级所改变的词条，不把战斗中附加/移除的词条误认成升级收益。
        CardKeyword[] addedKeywords=__instance switch {
            YeSunshine or YeWildfire or YeTimeFlower or YeSpringGrass=>[CardKeyword.Retain],
            YeMountainMist or YeColdSpring or YeFlock=>[CardKeyword.Innate],_=>[]};
        CardKeyword[] removedKeywords=__instance switch {
            YeRipen or YeTwitch=>[CardKeyword.Exhaust],YeRestart or YeWorldSeed or YeSwallow=>[CardKeyword.Ethereal],_=>[]};
        var keywordText=AccessTools.Method(AccessTools.TypeByName("MegaCrit.Sts2.Core.Entities.Cards.CardKeywordExtensions"),"GetCardText");
        foreach(var added in addedKeywords.Where(__instance.Keywords.Contains))
        {
            string text=(string)keywordText.Invoke(null,new object[]{added})!;
            __result=__result.Replace(text,"[green]"+text.Replace("[gold]","").Replace("[/gold]","")+"[/green]");
        }
        // 被移除的词条在右侧已不存在，用明确的绿色短句说明升级变化。
        foreach(var removed in removedKeywords.Where(k=>!__instance.Keywords.Contains(k)))
        {
            string text=(string)keywordText.Invoke(null,new object[]{removed})!;
            text=text.Replace("[gold]","").Replace("[/gold]","").TrimEnd('。','.');
            __result+="\n[green]不再"+text+"。[/green]";
        }
    }
}
