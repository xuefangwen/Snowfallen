#nullable enable
using BaseLib.Utils;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Models;
using SnowfallenMod.SnowfallenCode.Relics;
namespace SnowfallenMod.SnowfallenCode.Orange;

[Pool(typeof(OrangeRelicPool))]
public abstract class OrangeRelic:YeHuiLingRelics;
public class OrangeFateCoin:OrangeRelic
{
    public override RelicRarity Rarity=>RelicRarity.Starter;
    public static OrangeFateCoin? Find(Player p)=>p.Relics.OfType<OrangeFateCoin>().OrderByDescending(r=>r is OrangeBlessedCoin).FirstOrDefault();
    public override async Task BeforeCombatStart()=>await OrangeMechanics.Ensure(new MegaCrit.Sts2.Core.GameActions.Multiplayer.BlockingPlayerChoiceContext(),Owner);
    public override decimal ModifyMerchantPrice(Player p,MerchantEntry item,decimal cost)
        =>p==Owner && Find(p)==this && item is MerchantRelicEntry?cost*1.2m:cost;
    public override async Task AfterPotionProcured(PotionModel potion)
    {if(potion.Owner==Owner && Find(Owner)==this)await PlayerCmd.GainGold(10,Owner);}
    public override async Task AfterCardChangedPiles(CardModel card,PileType oldPileType,AbstractModel? clonedBy)
    {if(card.Owner==Owner && card.Pile?.Type==PileType.Deck && oldPileType!=PileType.Deck && Find(Owner)==this)await PlayerCmd.GainGold(10,Owner);}
}
public sealed class OrangeBlessedCoin:OrangeFateCoin {public override RelicRarity Rarity=>RelicRarity.Ancient;}
public sealed class OrangeRevolver:OrangeRelic {public override RelicRarity Rarity=>RelicRarity.Shop;}
public sealed class OrangePeel:OrangeRelic {public override RelicRarity Rarity=>RelicRarity.Uncommon;}
public sealed class OrangeBullet:OrangeRelic {public override RelicRarity Rarity=>RelicRarity.Uncommon;}

// Relic acquisition has no global hook in this Beta. Wrap the exact Obtain overload, preserving its awaited result.
[HarmonyPatch(typeof(RelicCmd),nameof(RelicCmd.Obtain),[typeof(RelicModel),typeof(Player),typeof(int)])]
public static class OrangeRelicObtainedPatch
{
    public static void Postfix(Player player,ref Task<RelicModel> __result)=>__result=Award(__result,player);
    private static async Task<RelicModel> Award(Task<RelicModel> original,Player player)
    {
        var relic=await original;
        // Initial relic is granted through player initialization, not an acquisition reward.
        if(OrangeFateCoin.Find(player) is not null)await PlayerCmd.GainGold(10,player);
        return relic;
    }
}

[HarmonyPatch(typeof(PlayerCmd),nameof(PlayerCmd.LoseGold))]
public static class OrangeGoldLossPatch
{
    public static bool Prefix(decimal amount,Player player,out int __state,ref Task __result)
    {
        __state=player.Gold;
        if(amount>0 && OrangeMechanics.MoneyActive(player)){__result=PlayerCmd.GainGold(amount,player);return false;}
        return true;
    }
    public static void Postfix(Player player,int __state,ref Task __result)=>__result=Record(__result,player,__state);
    private static async Task Record(Task original,Player p,int before)
    {await original;if(p.Gold<before && p.Creature.Powers.OfType<OrangeTracker>().FirstOrDefault() is {} t)t.LostGold=true;}
}
