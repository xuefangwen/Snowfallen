using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using SnowfallenMod.DongmingCode.Powers;

namespace SnowfallenMod.DongmingCode.Mechanics;

internal static class HuangZaiClearMechanics
{
    internal static bool IsActive(Creature owner) => owner is not null &&
        owner.Powers.OfType<HuangZaiBianPower>().Any(p => p.ActiveForms > 0) &&
        !owner.Powers.OfType<HuangZaiBianPower>().Any(p => p.InternalDoomChange);

    internal static async Task<bool> Convert(PlayerChoiceContext context, Creature owner, decimal amount, CardModel source)
    {
        if (amount <= 0 || !IsActive(owner)) return false;
        await PowerCmd.Apply<DoomPower>(context, owner, amount, owner, source);
        return true;
    }
}
