#nullable enable
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Saves.Runs;
using SnowfallenMod.SnowfallenCode.Cards;
using SnowfallenMod.SnowfallenCode.Mechanics;

namespace SnowfallenMod.SnowfallenCode.Powers;

public sealed class HarvestTrackerPower : YeHuiLingPower
{
    private sealed record PendingDebuff(PowerModel Power,decimal Amount,Creature? Applier,YeVineUnit Vine);
    private sealed class RuntimeData {public Stack<PendingDebuff> Pending {get;}=[]; public YePendingGrowth Growth {get;}=new();}
    protected override object InitInternalData()=>new RuntimeData();
    [SavedProperty] public string PendingGrowth {get=>GetInternalData<RuntimeData>().Growth.Save();set=>GetInternalData<RuntimeData>().Growth.Load(value);}
    [SavedProperty] public int MatureCount {get;set;}
    public void AddGrowth(IEnumerable<CardModel> cards)
    {
        var pending=GetInternalData<RuntimeData>().Growth.Cards(Owner.Player!);
        foreach(var card in cards){pending[card]=pending.GetValueOrDefault(card)+1;card.GiveSingleTurnRetain();}
    }
    public void RefreshFlowerCosts()
    {
        foreach(var card in Owner.Player!.PlayerCombatState!.AllCards.OfType<YeTimeFlower>())
        {
            // 只补上尚未应用的成熟折扣，保留润物无声等其他来源的费用变化。
            int delta=MatureCount-card.MatureDiscountApplied;
            if(delta>0) card.EnergyCost.AddThisCombat(-2*delta);
            card.MatureDiscountApplied=MatureCount;
        }
    }
    [SavedProperty] public int TotalHarvests {get;set;}
    [SavedProperty] public int Sunshine {get;set;}
    [SavedProperty] public int ExtraTurns {get;set;}
    [SavedProperty] public string BurySchedule {get;set;}="[]";
    [SavedProperty] public string EnergySchedule {get;set;}="[]";
    [SavedProperty] public int ReviveUntilTurn {get;set;}=-1;
    [SavedProperty] public string ReviveVines {get;set;}="[]";
    public override PowerType Type=>PowerType.Buff;
    public override PowerStackType StackType=>PowerStackType.Single;
    protected override bool IsVisibleInternal=>false;
    public override bool TryModifyPowerAmountReceived(PowerModel power,Creature target,decimal amount,Creature? applier,out decimal modifiedAmount)
    {
        modifiedAmount=amount;
        if(target!=Owner || Owner.Player is null || amount==0 || power.GetTypeForAmount(amount)!=PowerType.Debuff) return false;
        // Preserve the established Artifact priority; this also handles stacking existing powers.
        if(power.IsVisible && Owner.Powers.OfType<MegaCrit.Sts2.Core.Models.Powers.ArtifactPower>().Any()) return false;
        var vine=YeVineMechanics.Units(Owner.Player).FirstOrDefault(v=>!v.DebuffIntercepted);
        if(vine is null) return false;
        vine.DebuffIntercepted=true;
        GetInternalData<RuntimeData>().Pending.Push(new(power,amount,applier,vine));
        modifiedAmount=0;
        return true;
    }
    public override async Task AfterModifyingPowerAmountReceived(PowerModel power)
    {
        var queue=GetInternalData<RuntimeData>().Pending;
        if(!queue.TryPeek(out var pending) || !ReferenceEquals(pending.Power,power)) return;
        queue.Pop();
        if(pending.Vine.Creature.IsDead) return;
        var copy=(PowerModel)pending.Power.ClonePreservingMutability();
        await PowerCmd.Apply(new BlockingPlayerChoiceContext(),copy,pending.Vine.Creature,pending.Amount,pending.Applier,null);
    }
    // 兼容之前已排队的额外回合；新卡统一使用原版 ExtraTurnPower。
    public override bool ShouldTakeExtraTurn(Player player)=>player==Owner.Player && ExtraTurns>0;
    public override Task AfterTakingExtraTurn(Player player)
    { if(player==Owner.Player && ExtraTurns>0) ExtraTurns--; return Task.CompletedTask; }
    public override async Task AfterFlush(PlayerChoiceContext ctx,Player player,IReadOnlyCollection<CardModel> flushed,IReadOnlyCollection<CardModel> retained)
    {
        if(player!=Owner.Player || Owner.IsDead || MegaCrit.Sts2.Core.Combat.CombatManager.Instance.IsOverOrEnding) return;
        var pending=GetInternalData<RuntimeData>().Growth.Cards(player);
        foreach(var entry in pending.Where(p=>p.Key.Pile?.Type==PileType.Hand).ToArray())
        {entry.Key.EnergyCost.AddThisCombat(-entry.Value);HarvestMechanics.Refresh(entry.Key);}
        pending.Clear();
        foreach(var attack in player.PlayerCombatState!.AllCards.OfType<YeHuiLingAttack>().ToArray())
        {
            if(attack.Kind==YeAttack.Root) attack.GrowthDamage+=attack.IsUpgraded?3:1;
            if(attack.Kind==YeAttack.MountainBreath && attack.IsUpgraded) attack.GrowthDamage++;
            HarvestMechanics.Refresh(attack);
        }
        foreach(var sprout in HarvestMechanics.Hand(player).OfType<YeSprout>().ToArray())
        {
            if(sprout.Keywords.Contains(CardKeyword.Ethereal)) continue;
            sprout.GrowAtTurnEnd();
            await HarvestMechanics.Count(ctx,sprout);
        }
        Sunshine=0;
        await YeAbilityMechanics.TurnEnd(ctx,player);
        await YeVineMechanics.AttackAll(ctx,player);
        await YeVineMechanics.GrantEndTurnBlock(player);
        foreach(var power in Owner.Powers.OfType<YeColdSpringPower>())power.EndBlock=Owner.Block;
    }
    public override async Task AfterPlayerTurnStart(PlayerChoiceContext ctx,Player player)
    {
        if(player!=Owner.Player) return;
        await YeAbilityMechanics.TurnStart(ctx,player);
        YeVineMechanics.RefreshDisplay(player);
        var turns=System.Text.Json.JsonSerializer.Deserialize<List<int>>(EnergySchedule)??[];
        int turn=player.PlayerCombatState!.TurnNumber;
        var bury=System.Text.Json.JsonSerializer.Deserialize<List<int>>(BurySchedule)??[];
        int due=2*turns.Count(t=>t<=turn)+bury.Count(t=>t<=turn);
        BurySchedule=System.Text.Json.JsonSerializer.Serialize(bury.Where(t=>t>turn));
        EnergySchedule=System.Text.Json.JsonSerializer.Serialize(turns.Where(t=>t>turn));
        if(due>0) await PlayerCmd.GainEnergy(due,player);
        if(ReviveUntilTurn>=0 && player.PlayerCombatState!.TurnNumber>ReviveUntilTurn)
        {
            var records=System.Text.Json.JsonSerializer.Deserialize<List<int>>(ReviveVines)??[];
            ReviveVines="[]"; ReviveUntilTurn=-1;
            foreach(int hp in records.AsEnumerable().Reverse()) await YeVineMechanics.Summon(ctx,player,null,hp);
        }
    }
    public override async Task AfterCardChangedPiles(CardModel card,PileType old,AbstractModel? source)
    {
        if(card.Owner==Owner.Player && card is YeHuiLingAttack attack && attack.Kind==YeAttack.MountainBreath && !attack.IsUpgraded && card.Pile?.Type==PileType.Discard && old!=PileType.Discard)
        {attack.GrowthDamage++;HarvestMechanics.Refresh(attack);}
        if(card.Owner!=Owner.Player || Sunshine<=0 || card is not YeMaturePlant || card.Pile?.Type!=PileType.Hand || old is PileType.Hand or PileType.None) return;
        await PlayerCmd.GainEnergy(Sunshine,Owner.Player);
    }
    public override async Task AfterCardEnteredCombat(CardModel card)
    {
        if(card.Owner==Owner.Player && card is YeTimeFlower) RefreshFlowerCosts();
        if(card.Owner==Owner.Player && card is YeMaturePlant && Sunshine>0)
            await PlayerCmd.GainEnergy(Sunshine,Owner.Player);
    }
    public override async Task AfterDeath(PlayerChoiceContext ctx,Creature creature,CardModel? source,bool prevented,float length)
    {
        if(prevented || creature.Monster is not YeVineUnit || creature.PetOwner!=Owner.Player || ReviveUntilTurn<0) return;
        var records=System.Text.Json.JsonSerializer.Deserialize<List<int>>(ReviveVines)??[];
        records.Add(creature.MaxHp);
        ReviveVines=System.Text.Json.JsonSerializer.Serialize(records);
        await Task.CompletedTask;
    }
}
