#nullable enable
using System.Text.Json;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using SnowfallenMod.SnowfallenCode.Powers;

namespace SnowfallenMod.SnowfallenCode.Orange;

public abstract class OrangePower:YeHuiLingPower
{
    public override PowerType Type=>PowerType.Buff;
    public override PowerStackType StackType=>PowerStackType.Counter;
}
public abstract class OrangeDecayingPower:OrangePower
{
    public override async Task AfterSideTurnEnd(PlayerChoiceContext ctx,CombatSide side,IEnumerable<Creature> participants)
    {if(side==Owner.Side)await PowerCmd.Decrement(this);}
}
public sealed class OrangeBleed:OrangeDecayingPower
{
    public override PowerType Type=>PowerType.Debuff;
    public override decimal ModifyHpLostBeforeOsty(Creature target,decimal amount,ValueProp props,Creature? dealer,CardModel? cardSource, DamagePreviewTiming timing)
        => target==Owner && amount>0 && props.HasFlag(ValueProp.Move)?amount+decimal.Floor(Amount/2):amount;
    public override bool TryModifyPowerAmountReceived(PowerModel power,Creature target,decimal amount,Creature? applier,out decimal modifiedAmount)
    {
        modifiedAmount=amount;
        if(target!=Owner || power is not OrangeBleed || amount<=0)return false;
        int cap=20+(applier is null?0:10*OrangeMechanics.Amount<OrangeBloodthirst>(applier));
        modifiedAmount=Math.Max(0,Math.Min(amount,cap-Amount));return modifiedAmount!=amount;
    }
}
public sealed class OrangeResist:OrangeDecayingPower
{
    public override decimal ModifyDamageAdditive(Creature? target,decimal amount,ValueProp props,Creature? dealer,CardModel? source,CardPlay? play)
        =>target==Owner && props.HasFlag(ValueProp.Move)?-Amount:0;
}
public sealed class OrangeBreach:OrangePower
{
    public override PowerType Type=>PowerType.Debuff;
    [SavedProperty] public bool Armed {get;set;}
    [SavedProperty] public int Threshold {get;set;}=4;
    public override bool TryModifyPowerAmountReceived(PowerModel power,Creature target,decimal amount,Creature? applier,out decimal modifiedAmount)
    {
        modifiedAmount=amount;
        if(target!=Owner || power is not OrangeBreach || amount<=0)return false;
        int cap=8;
        modifiedAmount=Math.Max(0,Math.Min(amount,cap-Amount));return modifiedAmount!=amount;
    }
    private sealed class BreachState {public bool Consumed;}
    protected override object InitInternalData()=>new BreachState();
    public override Task BeforeCardPlayed(CardPlay play){GetInternalData<BreachState>().Consumed=false;return Task.CompletedTask;}
    public override Task AfterCardPlayed(PlayerChoiceContext ctx,CardPlay play)
    {Armed=Amount>=Threshold;return Task.CompletedTask;}
    public override async Task AfterDamageReceived(PlayerChoiceContext ctx,Creature target,DamageResult result,ValueProp props,Creature? dealer,CardModel? source)
    {
        if(target!=Owner || GetInternalData<BreachState>().Consumed || !Armed || !props.HasFlag(ValueProp.Move) || dealer?.Player is not {} player || source?.Type!=CardType.Attack || Owner.IsDead)return;
        Armed=false;GetInternalData<BreachState>().Consumed=true;
        int bleed=OrangeMechanics.Amount<OrangeBleed>(Owner);
        decimal multiplier=source is OrangeCard {Group:0,Index:23} card?(card.IsUpgraded?2m:1.5m):1m;
        await OrangeMechanics.RemoveLayers(ctx,Owner,typeof(OrangeBreach),Threshold);
        await CreatureCmd.Damage(ctx,Owner,(30+bleed*2)*multiplier,ValueProp.Move,dealer,null,null);
        var blood=Owner.Powers.OfType<OrangeBleed>().FirstOrDefault();
        if(blood is not null)await PowerCmd.Remove(blood);
        int insight=OrangeMechanics.Amount<OrangeInsight>(player.Creature);
        if(insight>0){await PlayerCmd.GainEnergy(insight,player);await CardPileCmd.Draw(ctx,OrangeMechanics.Amount<OrangeInsightDraw>(player.Creature),player);}
    }
}
public sealed class OrangeBounty:OrangePower
{
    private sealed class State {public Creature? Killer;}
    protected override object InitInternalData()=>new State();
    public override PowerType Type=>PowerType.Debuff;
    [SavedProperty] public int Bonus {get;set;}
    public override Task AfterDamageReceived(PlayerChoiceContext ctx,Creature target,DamageResult result,ValueProp props,Creature? dealer,CardModel? source)
    {if(target==Owner && result.UnblockedDamage>0)GetInternalData<State>().Killer=dealer;return Task.CompletedTask;}
    public override async Task AfterDeath(PlayerChoiceContext ctx,Creature creature,CardModel? source,bool prevented,float length)
    {
        if(creature!=Owner || prevented)return;
        var killer=source?.Owner ?? GetInternalData<State>().Killer?.Player;
        if(killer is null)return;
        await PlayerCmd.GainGold(Amount*10+Bonus,killer);
        int n=OrangeMechanics.Amount<OrangeHunter>(killer.Creature);
        if(n>0){await PlayerCmd.GainEnergy(n,killer);await CardPileCmd.Draw(ctx,n,killer);}
    }
}
public sealed class OrangeCruel:OrangePower;
public sealed class OrangeBloodthirst:OrangePower;
public sealed class OrangeEaster:OrangePower;
public sealed class OrangeInsight:OrangePower;
public sealed class OrangeInsightDraw:OrangePower {protected override bool IsVisibleInternal=>false;}
public sealed class OrangeScheme:OrangePower;
public sealed class OrangeSurvival:OrangeCoinAbility;
public sealed class OrangeFunding:OrangePower;
public sealed class OrangeStrategy:OrangePower;
public sealed class OrangePlans:OrangePower;
public sealed class OrangeMoney:OrangePower
{
    protected override IEnumerable<MegaCrit.Sts2.Core.Localization.DynamicVars.DynamicVar> CanonicalVars =>
        [new MegaCrit.Sts2.Core.Localization.DynamicVars.DynamicVar("Remainder",0)];
    public void RefreshGold(){DynamicVars["Remainder"].BaseValue=GoldRemainder;InvokeDisplayAmountChanged();}
    [SavedProperty] public int GoldRemainder {get;set;}
    [SavedProperty] public int LastGold {get;set;}
    public override Task AfterApplied(Creature? applier,CardModel? source){LastGold=Owner.Player!.Gold;RefreshGold();return Task.CompletedTask;}
    public override async Task AfterGoldGained(Player player)
    {
        if(player!=Owner.Player || !OrangeMechanics.MoneyActive(player))return;
        int gained=Math.Max(0,player.Gold-LastGold);LastGold=player.Gold;
        GoldRemainder+=gained;int n=GoldRemainder/5;GoldRemainder%=5;
        if(n>0)await OrangeMechanics.Coins(player,n*Amount);
        RefreshGold();
    }
}
public sealed class OrangeHunter:OrangePower
{
    public override async Task AfterCreatureAddedToCombat(Creature creature)
    {
        if(Owner.Player is not {} player || Owner.IsDead || Amount<=0 ||
           creature.Monster is null || creature.Side==Owner.Side || !creature.IsAlive ||
           creature.CombatState!=Owner.CombatState)return;
        await OrangeMechanics.Bounty(new BlockingPlayerChoiceContext(),player,creature,Amount,null);
    }
}
public sealed class OrangeReforge:OrangePower;
public sealed class OrangeLuck:OrangeCoinAbility;
public sealed class OrangeSerrated:OrangePower;
public sealed class OrangeIntel:OrangePower
{public override decimal ModifyMaxEnergy(Player p,decimal amount)=>p==Owner.Player?amount+Amount:amount;}

public sealed class OrangeTracker:OrangePower
{
    protected override bool IsVisibleInternal=>false;
    [SavedProperty] public int Tosses {get;set;}
    [SavedProperty] public int TurnTosses {get;set;}
    [SavedProperty] public int RelicTosses {get;set;}
    [SavedProperty] public bool RelicUsed {get;set;}
    [SavedProperty] public bool LuckUsed {get;set;}
    [SavedProperty] public bool CoinUsed {get;set;}
    public bool Transferring {get;set;}
    [SavedProperty] public bool GainedBleed {get;set;}
    [SavedProperty] public int PlanTurns {get;set;}
    [SavedProperty] public bool LostGold {get;set;}
    [SavedProperty] public bool Hurt {get;set;}
    [SavedProperty] public int ForcedFace {get;set;}
    [SavedProperty] public int Doubles {get;set;}
    [SavedProperty] public bool FateBoth {get;set;}
    [SavedProperty] public int Attacks {get;set;}
    [SavedProperty] public int Bleeds {get;set;}
    [SavedProperty] public string Treasures {get;set;}="[]";
    [SavedProperty] public int TreasureCoins {get;set;}
    [SavedProperty] public int BleedApplications {get;set;}
    private sealed class State
    {
        public Stack<CardModel> Current {get;}=new();
        public List<PlayEntry> History {get;}=new();
        public Stack<PlayEntry?> Pending {get;}=new();
    }
    private sealed record PlayEntry(CardModel Card)
    {
        public bool Completed {get;set;}
    }
    public IEnumerable<CardModel> PlayHistory=>GetInternalData<State>().History.Where(entry=>entry.Completed).Select(entry=>entry.Card);
    protected override object InitInternalData()=>new State();
    public bool HasCurrentCard=>GetInternalData<State>().Current.Count>0;
    public override bool TryModifyPowerAmountReceived(PowerModel power,Creature target,decimal amount,Creature? applier,out decimal modifiedAmount)
    {
        modifiedAmount=amount;
        if(applier!=Owner || amount<=0)return false;
        int cap=power is OrangeBleed?20+10*OrangeMechanics.Amount<OrangeBloodthirst>(Owner):power is OrangeBreach?8:int.MaxValue;
        if(cap==int.MaxValue)return false;
        int existing=power is OrangeBleed?OrangeMechanics.Amount<OrangeBleed>(target):OrangeMechanics.Amount<OrangeBreach>(target);
        modifiedAmount=Math.Max(0,Math.Min(amount,cap-existing));return modifiedAmount!=amount;
    }

    public override Task BeforeCardPlayed(CardPlay play)
    {
        if(play.Card.Owner!=Owner.Player)return Task.CompletedTask;
        GetInternalData<State>().Current.Push(play.Card);
        var state=GetInternalData<State>();
        PlayEntry? entry=play.IsFirstInSeries && play.Card is not OrangeC18?new(play.Card):null;
        state.Pending.Push(entry);
        if(entry is not null)state.History.Add(entry);
        return Task.CompletedTask;
    }
    public override async Task AfterCardPlayed(PlayerChoiceContext ctx,CardPlay play)
    {
        if(play.Card.Owner!=Owner.Player)return;
        if(play.Card is OrangeCard {Group:2})
        {
            if(!CoinUsed)
            {int n=OrangeMechanics.Amount<OrangeSurvival>(Owner);if(n>0)await CreatureCmd.Heal(Owner,n);}
            CoinUsed=true;
        }
        if(play.Card.Type==CardType.Attack)Attacks++;
        var state=GetInternalData<State>();
        state.Current.TryPop(out _);
        if(state.Pending.TryPop(out var entry) && entry is not null)entry.Completed=true;
        await SyncCoinBuffs(ctx);
    }
    public async Task SyncCoinBuffs(PlayerChoiceContext ctx)
    {
        async Task Sync<T>(int amount) where T:PowerModel
        {
            var existing=Owner.Powers.OfType<T>().FirstOrDefault();
            if(amount<=0){if(existing is not null)await PowerCmd.Remove(existing);}
            else if(existing is null)await PowerCmd.Apply<T>(ctx,Owner,amount,Owner,null);
            else if(existing.Amount!=amount)existing.SetAmount(amount);
        }
        await Sync<OrangeFateHeads>(!FateBoth && ForcedFace==1?1:0);
        await Sync<OrangeFateTails>(!FateBoth && ForcedFace==2?1:0);
        await Sync<OrangeFateBoth>(FateBoth?1:0);
        await Sync<OrangeDuet>(Doubles);
        foreach(var ability in Owner.Powers.OfType<OrangeCoinAbility>())ability.Refresh();
    }
    public override decimal ModifyPowerAmountGivenAdditive(PowerModel power,Creature giver,decimal amount,Creature? target,CardModel? source)
        =>!Transferring && giver==Owner && power is OrangeBleed && amount>0 && Bleeds<OrangeMechanics.Amount<OrangeCruel>(Owner)?1:0;
    public override Task AfterPowerAmountChanged(PlayerChoiceContext ctx,PowerModel power,decimal amount,Creature? applier,CardModel? source)
    {if(power is OrangeBleed && power.Owner==Owner && amount>0)GainedBleed=true;if(!Transferring && applier==Owner && power is OrangeBleed && amount>0)Bleeds++;return Task.CompletedTask;}
    public override Task AfterDamageReceived(PlayerChoiceContext ctx,Creature target,DamageResult result,ValueProp props,Creature? dealer,CardModel? source)
    {if(target==Owner && result.UnblockedDamage>0)Hurt=true;return Task.CompletedTask;}
    public override async Task AfterDamageGiven(PlayerChoiceContext ctx,Creature? dealer,DamageResult result,ValueProp props,Creature target,CardModel? source)
    {
        if(dealer==Owner && props.HasFlag(ValueProp.Move) && source?.Type==CardType.Attack && Attacks<OrangeMechanics.Amount<OrangeSerrated>(Owner))await OrangeMechanics.Bleed(ctx,target,1,Owner.Player!,source);
    }
    public async Task RelicProc(PlayerChoiceContext ctx,OrangeFateCoin relic)
    {
        int cap=relic is OrangeBlessedCoin?3:6;
        if(RelicUsed || RelicTosses<cap)return;
        RelicTosses-=cap;RelicUsed=true;
        foreach(var e in Owner.CombatState!.HittableEnemies.ToArray())await OrangeMechanics.Break(ctx,e,1,Owner.Player!,null);
        foreach(var b in Owner.CombatState!.HittableEnemies.SelectMany(e=>e.Powers.OfType<OrangeBreach>()).Where(_=>GetInternalData<State>().Current.Count==0))
            if(b.Amount>=(OrangeMechanics.Amount<OrangeStrategy>(Owner)>0?3:4))b.Armed=true;
    }
    public override async Task AfterPlayerTurnStart(PlayerChoiceContext ctx,Player p)
    {
        if(p!=Owner.Player)return;
        GetInternalData<State>().History.Clear();
        TurnTosses=0;RelicUsed=false;LuckUsed=false;CoinUsed=false;LostGold=false;GainedBleed=false;Hurt=false;Attacks=0;Bleeds=0;
        await SyncCoinBuffs(ctx);
        int treasure=TreasureCoins;TreasureCoins=0;if(treasure>0)await OrangeMechanics.Coins(p,treasure);
        var relic=OrangeFateCoin.Find(p);if(relic is not null)await RelicProc(ctx,relic);
        if(p.Relics.OfType<OrangeRevolver>().Any())
        {int face=await OrangeMechanics.Toss(ctx,p,null);if((face&1)!=0)await OrangeMechanics.Apply<VigorPower>(ctx,Owner,2,p);if((face&2)!=0)await OrangeMechanics.Apply<StretchPower>(ctx,Owner,2,p);}
        int n=OrangeMechanics.Amount<OrangeFunding>(Owner);if(n>0)await OrangeMechanics.Coins(p,n);
        n=OrangeMechanics.Amount<OrangePlans>(Owner);if(n>0){PlanTurns++;await OrangeMechanics.Bleed(ctx,Owner,n,p,null);if(PlanTurns%2==0)await OrangeMechanics.Apply<OrangeResist>(ctx,Owner,n,p);}
        for(int i=0;i<OrangeMechanics.Amount<OrangeScheme>(Owner);i++)
        {var source=OrangeMechanics.Hand(p).FirstOrDefault();if(source is not null)await OrangeMechanics.Transform(ctx,source,PileType.Hand);}
        n=OrangeMechanics.Amount<OrangeIntel>(Owner);
        if(n>0)foreach(var e in Owner.CombatState!.HittableEnemies.ToArray())await OrangeMechanics.Break(ctx,e,n,p,null);
        await SyncCoinBuffs(ctx);
    }
    public override async Task AfterSideTurnEnd(PlayerChoiceContext ctx,CombatSide side,IEnumerable<Creature> participants)
    {
        if(side!=Owner.Side)return;
        var p=Owner.Player!;
        var pending=JsonSerializer.Deserialize<List<int>>(Treasures)??[];Treasures="[]";
        if(!Hurt && pending.Count>0)
        {await OrangeMechanics.Apply<EnergyNextTurnPower>(ctx,Owner,pending.Count,p);TreasureCoins+=pending.Sum();}
    }
}

// Remaining per-turn uses belong to the ability itself; zero means already used.
public abstract class OrangeCoinAbility:OrangePower
{
    protected override IEnumerable<MegaCrit.Sts2.Core.Localization.DynamicVars.DynamicVar> CanonicalVars =>
        [new MegaCrit.Sts2.Core.Localization.DynamicVars.DynamicVar("Ready",1)];
    public void Refresh()
    {
        var tracker=Owner.Powers.OfType<OrangeTracker>().FirstOrDefault();
        bool used=this is OrangeLuck ? tracker?.LuckUsed==true : tracker?.CoinUsed==true;
        DynamicVars["Ready"].BaseValue=used?0:1;
        InvokeDisplayAmountChanged();
    }
    public override Task AfterApplied(Creature? applier,CardModel? source){Refresh();return Task.CompletedTask;}
}
// Removing a pending buff also cancels the corresponding pending effect.
public abstract class OrangePendingCoinPower:OrangePower
{
    public override Task AfterRemoved(Creature oldOwner)
    {
        var tracker=oldOwner.Powers.OfType<OrangeTracker>().FirstOrDefault();
        if(tracker is null)return Task.CompletedTask;
        if(this is OrangeDuet)tracker.Doubles=0;
        if(this is OrangeFateBoth)tracker.FateBoth=false;
        if(this is OrangeFateHeads && tracker.ForcedFace==1 && !tracker.FateBoth)tracker.ForcedFace=0;
        if(this is OrangeFateTails && tracker.ForcedFace==2 && !tracker.FateBoth)tracker.ForcedFace=0;
        return Task.CompletedTask;
    }
}
public sealed class OrangeFateHeads:OrangePendingCoinPower;
public sealed class OrangeFateTails:OrangePendingCoinPower;
public sealed class OrangeFateBoth:OrangePendingCoinPower;
public sealed class OrangeDuet:OrangePendingCoinPower;

public sealed class OrangeTemporaryResist:OrangePower
{
    public override decimal ModifyDamageAdditive(Creature? target,decimal amount,ValueProp props,Creature? dealer,CardModel? source,CardPlay? play)
        =>target==Owner && props.HasFlag(ValueProp.Move)?-Amount:0;
    public override async Task AfterSideTurnEnd(PlayerChoiceContext ctx,CombatSide side,IEnumerable<Creature> participants)
    {if(side==Owner.Side)await PowerCmd.Remove(this);}
}
public sealed class OrangeTreasureNext:OrangePower
{
    public override async Task AfterPlayerTurnStart(PlayerChoiceContext ctx,Player p)
    {if(p==Owner.Player){await OrangeMechanics.Coins(p,Amount);await PowerCmd.Remove(this);}}
}
