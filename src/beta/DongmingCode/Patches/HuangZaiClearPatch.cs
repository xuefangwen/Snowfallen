using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using SnowfallenMod.DongmingCode.Mechanics;

namespace SnowfallenMod.DongmingCode.Patches;

[HarmonyPatch(typeof(PowerCmd), nameof(PowerCmd.ModifyAmount))]
internal static class HuangZaiClearAmountPatch
{
    private static void Prefix(PowerModel power, ref decimal offset)
    {
        if (offset < 0 && power is DoomPower && HuangZaiClearMechanics.IsActive(power.Owner))
            offset = -offset;
    }
}

[HarmonyPatch(typeof(PowerCmd), nameof(PowerCmd.Remove), new[] { typeof(PowerModel) })]
internal static class HuangZaiClearAllPatch
{
    private static bool Prefix(PowerModel power, ref Task __result)
    {
        if (power is not DoomPower || !HuangZaiClearMechanics.IsActive(power.Owner)) return true;
        __result = PowerCmd.Apply<DoomPower>(new ThrowingPlayerChoiceContext(), power.Owner,
            power.Amount, power.Owner, null);
        return false;
    }
}
