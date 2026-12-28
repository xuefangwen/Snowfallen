using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Powers;

namespace SnowfallenMod.DongmingCode.Powers;

public sealed class QingHuiNextTurnVigorPower : DongmingPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext context, Player player)
    {
        if (player != Owner.Player) return;
        int amount = Amount;
        await PowerCmd.Remove(this);
        await PowerCmd.Apply<VigorPower>(context, Owner, amount, Owner, null);
    }
}
