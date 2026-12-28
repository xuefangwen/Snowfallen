#pragma warning disable STS001
#nullable enable
using BaseLib.Utils.Attributes;
using BaseLib.Utils;
using SnowfallenMod.SnowfallenCode.CardPools;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.CardRewardAlternatives;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.TestSupport;
using MegaCrit.Sts2.Core.ValueProps;

namespace SnowfallenMod.SnowfallenCode.Orange;

[Pool(typeof(SnowfallenHiddenCardPool))]
[CustomID("SNOWFALLENMOD-CHENG_ZI_BA_MIAN_TOU")]
public sealed class OrangeS30():OrangeCard(1,30,1,CardRarity.Rare,TargetType.Self);
[CustomID("SNOWFALLENMOD-CHENG_ZI_SHI_GUANG_YING_BI")]
public sealed class OrangeC18():OrangeCard(2,18,0,CardRarity.Token,TargetType.Self);
[CustomID("SNOWFALLENMOD-CHENG_ZI_E_MO_YING_BI")]
public sealed class OrangeC19():OrangeCard(2,19,0,CardRarity.Token,TargetType.Self);

public sealed class OrangeEightSidedDie:OrangeRelic
{
    public override RelicRarity Rarity=>RelicRarity.Event;
    public override async Task AfterObtained()
        => await CardPileCmd.Add(Owner.RunState.CreateCard(ModelDb.Card<OrangeS30>(),Owner),PileType.Deck);
}

public sealed class OrangeDiceEnergy:OrangePower
{
    public override decimal ModifyMaxEnergy(Player player,decimal amount)=>player==Owner.Player?amount+Amount:amount;
}

internal static class OrangeV11
{
    public static int BleedCount(Player player)=>player.Creature.Powers.OfType<OrangeTracker>().FirstOrDefault()?.BleedApplications??0;

    public static void CountBleed(Player applier)
    {
        var combat=applier.Creature.CombatState;
        if(combat is null)return;
        foreach(var player in combat.Players)
        {
            var tracker=player.Creature.Powers.OfType<OrangeTracker>().FirstOrDefault();
            if(tracker is null)continue;
            tracker.BleedApplications++;
            if(player.PlayerCombatState is not null)
                foreach(var card in player.PlayerCombatState.AllCards.OfType<OrangeA20>())card.RefreshBleedCost();
        }
    }

    public static async Task Roll(PlayerChoiceContext ctx,OrangeCard card,int forced,bool both)
    {
        var player=card.Owner;
        if(card.IsUpgraded)await OrangeMechanics.Coins(player,3);
        List<int> codes=[0];
        for(int bit=0;bit<3;bit++)
        {
            if(CombatManager.Instance.IsOverOrEnding)return;
            int faces=await OrangeMechanics.Toss(ctx,player,card,bit==0?forced:0,bit==0 && both);
            codes=codes.SelectMany(code=>Enumerable.Range(0,2)
                .Where(value=>(faces & (value==1?1:2))!=0).Select(value=>2*code+value)).ToList();
        }
        foreach(int code in codes)
        {
            if(code==7)
                for(int effect=0;effect<7;effect++)await ResolveRoll(ctx,card,effect);
            else await ResolveRoll(ctx,card,code);
        }
    }

    private static async Task ResolveRoll(PlayerChoiceContext ctx,OrangeCard card,int code)
    {
        if(CombatManager.Instance.IsOverOrEnding)return;
        var p=card.Owner;
        var enemies=p.Creature.CombatState!.HittableEnemies.ToArray();
        switch(code)
        {
            case 0:await OrangeMechanics.BleedMany(ctx,enemies,20,p,card);break;
            case 1:await OrangeMechanics.Apply<OrangeResist>(ctx,p.Creature,10,p,card);break;
            case 2:await OrangeMechanics.Apply<ExtraTurnPower>(ctx,p.Creature,1,p,card);break;
            case 3:
                foreach(var enemy in enemies.Where(e=>e.IsAlive))
                    await CreatureCmd.Damage(ctx,enemy,decimal.Ceiling(enemy.CurrentHp/2m),ValueProp.Unpowered,p.Creature,card,null);
                break;
            case 4:
                using(RunManager.Instance.CardSelectorStack.PushSelector(p,new RandomSelector(p)))
                    for(int i=0;i<10 && !CombatManager.Instance.IsOverOrEnding;i++)
                        await CardCmd.AutoPlay(ctx,OrangeMechanics.MakeCoin(p),null);
                break;
            case 5:
                await OrangeMechanics.Apply<OrangeDiceEnergy>(ctx,p.Creature,1,p,card);
                await PlayerCmd.GainEnergy(1,p);
                break;
            case 6:
                foreach(var enemy in enemies)await OrangeMechanics.Break(ctx,enemy,8,p,card);
                break;
        }
    }

    public static async Task Replay(PlayerChoiceContext ctx,Player player,IReadOnlyList<CardModel> history,bool coins)
    {
        using var selector=RunManager.Instance.CardSelectorStack.PushSelector(player,new RandomSelector(player));
        foreach(var original in history)
        {
            if(CombatManager.Instance.IsOverOrEnding)break;
            if(original is OrangeC18 || (original is OrangeCard {Group:2})!=coins)continue;
            await CardCmd.AutoPlay(ctx,original.CreateClone(),null);
        }
    }

    public static async Task ConvertHand(PlayerChoiceContext ctx,OrangeCard card,int count)
    {
        var player=card.Owner;
        var choices=await CardSelectCmd.FromHand(ctx,player,
            new CardSelectorPrefs(CardSelectorPrefs.TransformSelectionPrompt,0,count),null,card);
        foreach(var chosen in choices.ToArray())
        {
            bool upgraded=chosen.IsUpgraded;
            await CardCmd.Exhaust(ctx,chosen);
            await OrangeMechanics.Coins(player,1,upgraded);
        }
    }

    private sealed class RandomSelector(Player player):ICardSelector
    {
        public Task<IEnumerable<CardModel>> GetSelectedCards(IEnumerable<CardModel> options,int minSelect,int maxSelect)
        {
            var remaining=options.ToList();
            List<CardModel> selected=[];
            int count=Math.Min(maxSelect,remaining.Count);
            for(int i=0;i<count;i++)
            {
                var card=player.RunState.Rng.CombatCardGeneration.NextItem(remaining)!;
                selected.Add(card);
                remaining.Remove(card);
            }
            return Task.FromResult<IEnumerable<CardModel>>(selected);
        }

        public CardRewardSelection GetSelectedCardReward(IReadOnlyList<CardCreationResult> options,IReadOnlyList<CardRewardAlternative> alternatives)
            => throw new InvalidOperationException("Combat replay cannot select a card reward.");
    }
}
