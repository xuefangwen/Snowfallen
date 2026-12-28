using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace SnowfallenMod.SnowfallenCode.Powers;

public abstract class EndlessLifePowerBase : SnowfallenPower
{
    [SavedProperty] public int AccumulatedHpLoss { get; set; }
    [SavedProperty] public int LastKnownHp { get; set; }
    [SavedProperty] public int TriggersThisTurn { get; set; }
    private bool _resolving;
    protected abstract int MaxTriggersPerTurn { get; }

    public override async Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side,
        IReadOnlyList<Creature> creatures, ICombatState combatState)
    {
        // 沿用每个阵营回合开始时刷新次数的规则，累计失血跨回合保留并立即结算积压。
        TriggersThisTurn = 0;
        LastKnownHp = Owner.CurrentHp;
        await ResolveAccumulatedLoss(choiceContext);
    }
    protected abstract decimal HealingPerStack { get; }
    protected abstract decimal StrengthPerStack { get; }
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override Task BeforeApplied(Creature target, decimal amount, Creature applier, CardModel cardSource)
    {
        LastKnownHp = target.CurrentHp;
        return Task.CompletedTask;
    }

    internal void RecordHpChange(int currentHp)
    {
        AccumulatedHpLoss += Math.Max(0, LastKnownHp - currentHp);
        LastKnownHp = currentHp;
    }

    internal void RecordCommittedHpChange(int previousHp, int currentHp)
    {
        LastKnownHp = previousHp;
        RecordHpChange(currentHp);
    }

    // Temporary max-HP expiration clamps HP without damage or an HP-change hook.
    internal void SynchronizeHpWithoutLoss() => LastKnownHp = Owner.CurrentHp;

    internal bool TakeTrigger()
    {
        if (AccumulatedHpLoss < 20 || TriggersThisTurn >= MaxTriggersPerTurn) return false;
        TriggersThisTurn++;
        AccumulatedHpLoss -= 20;
        return true;
    }

    public override Task AfterCurrentHpChanged(Creature creature, decimal delta)
    {
        if (creature != Owner) return Task.CompletedTask;
        return ResolveAccumulatedLoss(new BlockingPlayerChoiceContext());
    }

    private async Task ResolveAccumulatedLoss(PlayerChoiceContext context)
    {
        if (_resolving || Owner.IsDead) return;
        _resolving = true;
        try
        {
            while (!Owner.IsDead && TakeTrigger())
            {
                Flash();
                await PowerCmd.Apply<StrengthPower>(context, Owner, StrengthPerStack * Amount, Owner, null);
                await CreatureCmd.Heal(Owner, HealingPerStack * Amount);
            }
        }
        finally { _resolving = false; }
    }
}

public class EndlessLifePower : EndlessLifePowerBase
{
    protected override int MaxTriggersPerTurn => 1;
    protected override decimal HealingPerStack => 4m;
    protected override decimal StrengthPerStack => 2m;
}

public class UpgradedEndlessLifePower : EndlessLifePowerBase
{
    protected override int MaxTriggersPerTurn => 2;
    protected override decimal HealingPerStack => 6m;
    protected override decimal StrengthPerStack => 2m;
}
