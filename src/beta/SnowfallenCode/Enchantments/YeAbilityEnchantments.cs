#nullable enable
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Saves.Runs;
using SnowfallenMod.SnowfallenCode.Cards;
using SnowfallenMod.SnowfallenCode.Extensions;

namespace SnowfallenMod.SnowfallenCode.Powers;

public class YeGaleEnchantment:CustomEnchantmentModel
{
    [SavedProperty] public int LastTurn {get;set;}=-1;
    protected override string CustomIconPath=>"power.png".PowerImagePath();
    public override bool HasExtraCardText=>true;
    public override bool CanEnchantCardType(CardType type)=>true;
    public override bool CanEnchant(CardModel card)=>card.Enchantment is null;
    public override async Task OnPlay(PlayerChoiceContext ctx,CardPlay? play)
    {
        int turn=Card.Owner.PlayerCombatState!.TurnNumber;
        if(LastTurn==turn)return;
        LastTurn=turn;
        await CardPileCmd.Draw(ctx,1,Card.Owner);
    }
}
public class YeSpringEnchantment:YeHarvestEnchantment
{
    private decimal? _plantDamage;
    public int CommandDepth {get;set;}
    public bool HasPlantDamage=>_plantDamage.HasValue;
    public override async Task BeforeCardPlayed(CardPlay play)
    {
        await base.BeforeCardPlayed(play);
        if(play.Card!=Card)return;
        CommandDepth=0;
        _plantDamage=Card is YePlantCard plant?plant.PaperTotalDamage(play.Target):null;
    }
    public override async Task OnPlay(PlayerChoiceContext ctx,CardPlay? play)
    {
        if(play is null)return;
        if(_plantDamage.HasValue)
            await SnowfallenMod.SnowfallenCode.Mechanics.HarvestMechanics.Harvest(ctx,Card,
                new[]{new SnowfallenMod.SnowfallenCode.Mechanics.HarvestEffect("Damage",_plantDamage.Value)});
        else await base.OnPlay(ctx,play);
    }
    public override bool CanEnchant(CardModel card)=>card.Enchantment is null;
}
