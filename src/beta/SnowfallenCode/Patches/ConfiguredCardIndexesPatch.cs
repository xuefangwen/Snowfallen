using HarmonyLib;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using SnowfallenMod.SnowfallenCode.Mechanics;

namespace SnowfallenMod.SnowfallenCode.Patches;

[HarmonyPatch(typeof(CardModel), "get_HoverTips")]
public static class ConfiguredCardIndexesPatch
{
    [HarmonyPostfix]
    public static void Postfix(CardModel __instance, ref IEnumerable<IHoverTip> __result) =>
        __result = CardIndexMechanics.Append(__instance, __result);
}

// Patch the local set before native global combat hooks run. Never mutate the stored set.
[HarmonyPatch(typeof(CardModel), "GetKeywordsWithSources")]
public static class ConfiguredLocalKeywordsPatch
{
    [HarmonyTranspiler]
    public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var getter = AccessTools.PropertyGetter(typeof(CardModel), "LocalKeywords");
        foreach (var instruction in instructions)
        {
            if (instruction.Calls(getter))
            {
                instruction.opcode = System.Reflection.Emit.OpCodes.Call;
                instruction.operand = AccessTools.Method(typeof(ConfiguredLocalKeywordsPatch), nameof(ReadLocal));
            }
            yield return instruction;
        }
    }
    public static HashSet<MegaCrit.Sts2.Core.Entities.Cards.CardKeyword> ReadLocal(CardModel card)
    {
        var original = (HashSet<MegaCrit.Sts2.Core.Entities.Cards.CardKeyword>)AccessTools.PropertyGetter(typeof(CardModel), "LocalKeywords").Invoke(card, null);
        return CardIndexMechanics.LocalKeywords(card, original).ToHashSet();
    }
}

[HarmonyPatch(typeof(MegaCrit.Sts2.Core.Localization.LocTable), "GetRawText")]
public static class ConfiguredCardTextPatch
{
    [HarmonyPostfix]
    public static void Postfix(string ____name, string key, ref string __result)
    { __result = CardIndexMechanics.TextInTable(____name,key,__result); }
}

[HarmonyPatch(typeof(MegaCrit.Sts2.Core.Multiplayer.PeerVersionInfo), "LocalDefault")]
public static class ConfiguredCardGameplayVersionPatch
{
    [HarmonyPostfix]
    public static void Postfix(ref MegaCrit.Sts2.Core.Multiplayer.PeerVersionInfo __result)
    {
        string hash = CardIndexMechanics.GameplayFingerprint();
        if (hash.Length == 0) return;
        __result.gameplayAffectingMods = new List<string>(__result.gameplayAffectingMods ?? []);
        __result.gameplayAffectingMods.Add("SnowfallenCardKeywords:" + hash);
    }
}

// Cloning must copy native local keywords, not materialize the configured overlay.
[HarmonyPatch(typeof(CardModel), "DeepCloneFields")]
public static class ConfiguredCardClonePatch
{
    [HarmonyPrefix]
    public static void Prefix(out bool __state)
    { __state = CardIndexMechanics.SuppressConfiguredKeywords; CardIndexMechanics.SuppressConfiguredKeywords = true; }
    [HarmonyFinalizer]
    public static void Finalizer(bool __state) => CardIndexMechanics.SuppressConfiguredKeywords = __state;
}

[HarmonyPatch(typeof(MegaCrit.Sts2.Core.Localization.LocString), "GetFormattedText")]
public static class ConfiguredDisplayVariablesPatch
{
    [HarmonyPrefix]
    public static bool Prefix(MegaCrit.Sts2.Core.Localization.LocString __instance, ref string __result)
    { if(!CardIndexMechanics.FormatDisplay(__instance,out var text))return true;__result=text;return false; }
}

[HarmonyPatch]
public static class ConfiguredCardPortraitPatch
{
    public static IEnumerable<System.Reflection.MethodBase> TargetMethods()
    { yield return AccessTools.PropertyGetter(typeof(CardModel),"Portrait");yield return AccessTools.PropertyGetter(typeof(CardModel),"BigPortrait"); }
    [HarmonyPrefix]
    public static bool Prefix(CardModel __instance, ref Godot.Texture2D __result)
    { var portrait=CardIndexMechanics.CustomPortrait(__instance);if(portrait==null)return true;__result=portrait;return false; }
}

// Small non-virtual getters can be inlined into UI callers before Harmony patches.
// Apply the configured texture at the render node too, including pooled library/hand cards.
[HarmonyPatch(typeof(MegaCrit.Sts2.Core.Nodes.Cards.NCard), "UpdatePortrait")]
public static class ConfiguredCardPortraitNodePatch
{
    [HarmonyPostfix]
    public static void Postfix(MegaCrit.Sts2.Core.Nodes.Cards.NCard __instance)
    {
        if(__instance.Model==null)return;
        var texture=CardIndexMechanics.CustomPortrait(__instance.Model);
        if(texture!=null)__instance.SetPortraitTexture(texture);
    }
}

[HarmonyPatch(typeof(MegaCrit.Sts2.Core.Nodes.Cards.NCard), "SetPortraitTexture")]
public static class ConfiguredCardPortraitTexturePatch
{
    [HarmonyPrefix]
    public static void Prefix(MegaCrit.Sts2.Core.Nodes.Cards.NCard __instance,ref Godot.Texture2D texture)
    {
        if(__instance.Model==null)return;
        var custom=CardIndexMechanics.CustomPortrait(__instance.Model);
        if(custom!=null)texture=custom;
    }
}
