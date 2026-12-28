using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using SnowfallenMod.DongmingCode.Mechanics;
namespace SnowfallenMod.DongmingCode.Powers;

public class NingYueStatusPower : DongmingPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    protected virtual bool Choose => false;
    public override async Task AfterPlayerTurnStart(PlayerChoiceContext c, Player player)
    {
        if (player != Owner.Player) return;
        int count = Amount;
        for (int i = 0; i < count && Owner.IsAlive && !CombatManager.Instance.IsOverOrEnding; i++)
            await NovemberMechanics.CreatePurifiedStatus(c, player, Choose);
    }
}
public sealed class NingYueStatusUpgradedPower : NingYueStatusPower
{
    protected override bool Choose => true;
}
public sealed class HuiShuangMarksPower : DongmingPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override async Task AfterSideTurnEnd(PlayerChoiceContext c, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side == Owner.Side && participants.Contains(Owner) && Owner.IsAlive)
            await PowerCmd.Apply<XuShiYinPower>(c, Owner, Amount, Owner, null);
    }
}

