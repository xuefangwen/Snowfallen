#nullable enable
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using SnowfallenMod.SnowfallenCode.Mechanics;
using SnowfallenMod.SnowfallenCode.Extensions;

namespace SnowfallenMod.SnowfallenCode.Powers;

public class YeHarvestEnchantment:CustomEnchantmentModel
{
    private decimal _paperDamage;
    protected override string CustomIconPath=>"power.png".PowerImagePath();
    public override bool HasExtraCardText=>true;
    public override bool CanEnchantCardType(CardType type)=>true;
    public override Task BeforeCardPlayed(CardPlay play)
    {
        if(play.Card==Card) _paperDamage=0;
        return Task.CompletedTask;
    }
    public void RecordPaperDamage(decimal value)=>_paperDamage+=Math.Max(0,Math.Floor(value));
    public override async Task OnPlay(PlayerChoiceContext ctx,CardPlay? play)
    {
        if(play is null) return;
        await HarvestMechanics.Harvest(ctx,Card,new[]{new HarvestEffect("Damage",_paperDamage)});
    }
}
public class YeFrostEnchantment:CustomEnchantmentModel
{
    protected override string CustomIconPath=>"power.png".PowerImagePath();
    public override bool HasExtraCardText=>true;
    public override bool CanEnchantCardType(CardType type)=>type==CardType.Status;
    public override bool CanEnchant(CardModel card)
    {
        // 原版 CanEnchant 在检查类型钩子前直接拒绝状态牌。
        // 寒凝仅为本模组的新芽/成株开放例外，不放宽其他状态牌或附魔的限制。
        return card is SnowfallenMod.SnowfallenCode.Cards.YePlantCard
            && (card.Enchantment is null || (IsStackable && card.Enchantment.GetType()==GetType()));
    }
}
