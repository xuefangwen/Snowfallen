using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using SnowfallenMod.DongmingCode.Mechanics;

namespace SnowfallenMod.DongmingCode.Powers;

public class YuBuNextTurnPower : DongmingPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    protected virtual bool Upgraded => false;
    public override async Task AfterPlayerTurnStart(PlayerChoiceContext context, Player player)
    {
        if (player != Owner.Player) return;
        int count = Amount;
        await PowerCmd.Remove(this);
        for (int i = 0; i < count; i++)
            await NovemberMechanics.ChooseTarot(context, player, Upgraded);
    }
}

public sealed class YuBuPlusNextTurnPower : YuBuNextTurnPower
{
    protected override bool Upgraded => true;
}
