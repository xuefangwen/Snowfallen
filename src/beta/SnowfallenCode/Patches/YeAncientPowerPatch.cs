using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using SnowfallenMod.SnowfallenCode.Cards;
using SnowfallenMod.SnowfallenCode.Character;

namespace SnowfallenMod.SnowfallenCode.Patches;

[HarmonyPatch(typeof(DustyTome))]
public static class YeAncientPowerPatch
{
    [HarmonyPrefix,HarmonyPriority(Priority.First),HarmonyPatch(nameof(DustyTome.SetupForPlayer))]
    public static bool Setup(DustyTome __instance,Player player)
    {
        if(player.Character is not YeHuiLing)return true;
        __instance.AncientCard=ModelDb.Card<YeLeafRoot>().Id;return false;
    }
    [HarmonyPrefix,HarmonyPriority(Priority.First),HarmonyPatch(nameof(DustyTome.AfterObtained))]
    public static bool Obtain(DustyTome __instance,ref Task __result)
    {
        if(__instance.Owner.Character is not YeHuiLing)return true;
        __result=Grant(__instance);return false;
    }
    private static async Task Grant(DustyTome tome)
    {
        var card=tome.Owner.RunState.CreateCard<YeLeafRoot>(tome.Owner);
        CardCmd.Upgrade(card,CardPreviewStyle.HorizontalLayout);
        var added=await CardPileCmd.Add(card,PileType.Deck,CardPilePosition.Bottom,null,false);
        CardCmd.PreviewCardPileAdd(added,2f,CardPreviewStyle.HorizontalLayout);
    }
}
