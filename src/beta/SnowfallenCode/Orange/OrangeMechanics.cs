#nullable enable
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using MegaCrit.Sts2.Core.CardSelection;
using SnowfallenMod.SnowfallenCode.Mechanics;

namespace SnowfallenMod.SnowfallenCode.Orange;

public static class OrangeMechanics
{
    public static int Amount<T>(Creature c) where T:PowerModel => (int)(c.Powers.OfType<T>().FirstOrDefault()?.Amount??0);
    public static async Task<OrangeTracker> Ensure(PlayerChoiceContext ctx,Player p,CardModel? source=null)
        => p.Creature.Powers.OfType<OrangeTracker>().FirstOrDefault() ?? (await PowerCmd.Apply<OrangeTracker>(ctx,p.Creature,1,p.Creature,source))!;
    public static async Task Apply<T>(PlayerChoiceContext ctx,Creature target,int n,Player p,CardModel? source=null) where T:PowerModel
    {if(n>0 && target.IsAlive)await PowerCmd.Apply<T>(ctx,target,n,p.Creature,source);}
    public static async Task<bool> Pay(Player p,int n)
    {
        if(p.Gold<n && !MoneyActive(p))return false;
        await PlayerCmd.LoseGold(n,p);
        
        return true;
    }
    public static bool MoneyActive(Player p)=>CombatManager.Instance.IsInProgress && Amount<OrangeMoney>(p.Creature)>0;
    public static async Task<bool> ConsumeCoin(PlayerChoiceContext ctx,CardModel source)
    {
        if(CombatManager.Instance.IsOverOrEnding)return false;
        var coin=await Select(ctx,source,Hand(source.Owner).Where(c=>c is OrangeCard {Group:2}));
        if(coin is null)return false;
        await CardCmd.Exhaust(ctx,coin);return true;
    }
    public static async Task<int> RemoveLayers(PlayerChoiceContext ctx,Creature target,Type type,int max)
    {
        var power=target.Powers.FirstOrDefault(p=>p.GetType()==type);
        int n=Math.Min(max,power?.Amount??0);
        if(power is null || n<=0)return 0;
        if(n>=power.Amount)await PowerCmd.Remove(power);else await PowerCmd.ModifyAmount(ctx,power,-n,null,null);
        return n;
    }
    public static async Task TransferBleed(PlayerChoiceContext ctx,Player p,Creature target,int max)
    {
        int cap=20+10*Amount<OrangeBloodthirst>(p.Creature);
        int n=Math.Min(max,Math.Min(Amount<OrangeBleed>(p.Creature),Math.Max(0,cap-Amount<OrangeBleed>(target))));
        if(n<=0)return;
        var tracker=await Ensure(ctx,p);tracker.Transferring=true;
        try{await RemoveLayers(ctx,p.Creature,typeof(OrangeBleed),n);await Bleed(ctx,target,n,p,null);}
        finally{tracker.Transferring=false;}
    }
    public static List<CardModel> Hand(Player p)=>PileType.Hand.GetPile(p).Cards.ToList();
    public static async Task<CardModel?> Select(PlayerChoiceContext ctx,CardModel source,IEnumerable<CardModel> options,bool optional=false)
    {
        var cards=options.Where(c=>c.Owner==source.Owner && !c.HasBeenRemovedFromState).ToArray();
        if(cards.Length==0)return null;
        return (await CardSelectCmd.FromSimpleGrid(ctx,cards,source.Owner,new CardSelectorPrefs(CardSelectorPrefs.TransformSelectionPrompt,optional?0:1,1))).FirstOrDefault();
    }
    public static CardModel MakeCoin(Player p,bool upgraded=false,int? index=null)
    {
        var canonical=index.HasValue?OrangeCards.Coins[index.Value]:p.RunState.Rng.CombatCardGeneration.NextItem(OrangeCards.Coins);
        var card=p.Creature.CombatState!.CreateCard(canonical!,p);
        if(upgraded || Amount<OrangeReforge>(p.Creature)>0)CardCmd.Upgrade(card);
        return card;
    }
    public static async Task Coins(Player p,int n,bool upgraded=false,int? index=null)
    {for(int i=0;i<n;i++)await CardPileCmd.AddGeneratedCardToCombat(MakeCoin(p,upgraded,index),PileType.Hand,p);}
    public static async Task Transform(PlayerChoiceContext ctx,CardModel source,PileType pile)
    {
        var selected=await Select(ctx,source,pile.GetPile(source.Owner).Cards);
        if(selected is not null)await CardCmd.Transform(selected,MakeCoin(source.Owner,selected.IsUpgraded));
    }
    public static async Task UpgradeRandom(Player p,PileType pile)
    {
        var choices=pile.GetPile(p).Cards.Where(c=>c.CurrentUpgradeLevel<c.MaxUpgradeLevel).ToArray();
        if(choices.Length>0)CardCmd.Upgrade(p.RunState.Rng.CombatCardGeneration.NextItem(choices)!);
        await Task.CompletedTask;
    }
    // A face result is a bit mask: 1=heads, 2=tails, 3=both. One toss is counted once even when both faces resolve.
    public static async Task<int> Toss(PlayerChoiceContext ctx,Player p,CardModel? source,int forced=0,bool both=false)
    {
        var t=await Ensure(ctx,p,source);t.Tosses++;t.TurnTosses++;
        foreach(var prep in p.PlayerCombatState!.AllCards.OfType<OrangeS26>())prep.RefreshTossCost();
        foreach(var rain in p.PlayerCombatState!.AllCards.OfType<OrangeA17>())
        {rain.SyncTossDamage(t.Tosses);HarvestMechanics.Refresh(rain);}
        int face=forced!=0?forced:(p.RunState.Rng.CombatCardGeneration.NextItem(new[]{true,false})?1:2);
        if(both || (Amount<OrangeLuck>(p.Creature)>0 && !t.LuckUsed)){face=3;t.LuckUsed=true;}
        if(p.Relics.OfType<OrangePeel>().Any())await CreatureCmd.GainBlock(p.Creature,1,ValueProp.Unpowered,null);
        if(p.Relics.OfType<OrangeBullet>().Any())
        {
            var enemies=p.Creature.CombatState!.HittableEnemies.ToArray();
            if(enemies.Length>0)await CreatureCmd.Damage(ctx,p.RunState.Rng.CombatTargets.NextItem(enemies)!,1,ValueProp.Unpowered,p.Creature,null,null);
        }
        var relic=OrangeFateCoin.Find(p);
        if(relic is not null){t.RelicTosses++;await t.RelicProc(ctx,relic);}
        await t.SyncCoinBuffs(ctx);
        return face;
    }
    public static async Task Bounty(PlayerChoiceContext ctx,Player player,Creature target,int stacks,CardModel? source)
    {
        if(stacks<=0 || !target.IsAlive)return;
        var power=await PowerCmd.Apply<OrangeBounty>(ctx,target,stacks,player.Creature,source);
        if(power is not null)power.Bonus+=5*stacks*Amount<OrangeEaster>(player.Creature);
    }
    public static async Task Bleed(PlayerChoiceContext ctx,Creature enemy,int n,Player p,CardModel? source)
        => await BleedMany(ctx,[enemy],n,p,source);
    public static async Task BleedMany(PlayerChoiceContext ctx,IEnumerable<Creature> targets,int n,Player p,CardModel? source)
    {
        var living=targets.Where(e=>e.IsAlive).ToArray();
        if(living.Length>0 && n>0 && source is not OrangeA20)OrangeV11.CountBleed(p);
        foreach(var e in living)await Apply<OrangeBleed>(ctx,e,n,p,source);
    }
    public static async Task Break(PlayerChoiceContext ctx,Creature enemy,int n,Player p,CardModel? source)
    {
        await Apply<OrangeBreach>(ctx,enemy,n,p,source);
        var tracker=p.Creature.Powers.OfType<OrangeTracker>().FirstOrDefault();
        var breach=enemy.Powers.OfType<OrangeBreach>().FirstOrDefault();
        if(breach is not null)breach.Threshold=Amount<OrangeStrategy>(p.Creature)>0?3:4;
        if(source is null && tracker?.HasCurrentCard!=true && breach is not null && breach.Amount>=(Amount<OrangeStrategy>(p.Creature)>0?3:4))breach.Armed=true;
    }
    public static async Task Cleanse(PlayerChoiceContext ctx,Player p,Creature target,PowerType type,int count)
    {
        for(int i=0;i<count;i++)
        {
            var list=target.Powers.Where(x=>x.Type==type && x.IsVisible).ToArray();
            if(list.Length==0)break;
            decimal max=list.Max(x=>x.Amount);
            var chosen=p.RunState.Rng.CombatTargets.NextItem(list.Where(x=>x.Amount==max).ToArray());
            await PowerCmd.Remove(chosen);
        }
    }
}
