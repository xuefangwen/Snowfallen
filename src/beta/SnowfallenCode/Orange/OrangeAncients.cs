#nullable enable
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
namespace SnowfallenMod.SnowfallenCode.Orange;

[HarmonyPatch(typeof(TouchOfOrobas),nameof(TouchOfOrobas.GetUpgradedStarterRelic))]
public static class OrangeStarterUpgrade
{
    public static bool Prefix(RelicModel starterRelic,ref RelicModel? __result)
    {if(starterRelic is not OrangeFateCoin || starterRelic is OrangeBlessedCoin)return true;__result=ModelDb.Relic<OrangeBlessedCoin>().ToMutable();return false;}
}
[HarmonyPatch(typeof(ArchaicTooth))]
public static class OrangeAncientAttack
{
    [HarmonyPrefix,HarmonyPriority(Priority.First),HarmonyPatch(nameof(ArchaicTooth.SetupForPlayer))]
    public static bool Setup(ArchaicTooth __instance,Player player,ref bool __result)
    {
        var starter=player.Deck.Cards.OfType<OrangeA1>().FirstOrDefault();if(starter is null)return true;
        __instance.SetupForTests(starter.ToSerializable(),Upgrade(starter).ToSerializable());__result=true;return false;
    }
    [HarmonyPrefix,HarmonyPriority(Priority.First),HarmonyPatch(nameof(ArchaicTooth.AfterObtained))]
    public static bool Obtain(ArchaicTooth __instance,ref Task __result)
    {
        var starter=__instance.Owner.Deck.Cards.OfType<OrangeA1>().FirstOrDefault();if(starter is null)return true;
        __result=CardCmd.Transform(starter,Upgrade(starter));return false;
    }
    private static CardModel Upgrade(CardModel starter)
    {
        var card=starter.Owner.RunState.CreateCard<OrangeA26>(starter.Owner);
        if(starter.IsUpgraded)CardCmd.Upgrade(card);
        if(starter.Enchantment is {} e)CardCmd.Enchant((EnchantmentModel)e.ClonePreservingMutability(),card,e.Amount);
        return card;
    }
}
[HarmonyPatch(typeof(DustyTome))]
public static class OrangeAncientAbility
{
    [HarmonyPrefix,HarmonyPriority(Priority.First),HarmonyPatch(nameof(DustyTome.SetupForPlayer))]
    public static bool Setup(DustyTome __instance,Player player)
    {if(player.Character is not ChengZi)return true;__instance.AncientCard=ModelDb.Card<OrangeP14>().Id;return false;}
    [HarmonyPrefix,HarmonyPriority(Priority.First),HarmonyPatch(nameof(DustyTome.AfterObtained))]
    public static bool Obtain(DustyTome __instance,ref Task __result)
    {if(__instance.Owner.Character is not ChengZi)return true;__result=Grant(__instance);return false;}
    private static async Task Grant(DustyTome tome)
    {
        var card=tome.Owner.RunState.CreateCard<OrangeP14>(tome.Owner);CardCmd.Upgrade(card);
        var added=await CardPileCmd.Add(card,PileType.Deck,CardPilePosition.Bottom,null,false);
        CardCmd.PreviewCardPileAdd(added,2f,CardPreviewStyle.HorizontalLayout);
    }
}
