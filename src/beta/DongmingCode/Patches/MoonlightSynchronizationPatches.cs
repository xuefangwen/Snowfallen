using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;
using MegaCrit.Sts2.Core.Runs;
using SnowfallenMod.DongmingCode.Mechanics;

namespace SnowfallenMod.DongmingCode.Patches;

// Native combat actions execute deterministically on every peer. Do not send
// extra gain/spend messages (which would apply each command twice). Include
// an immutable capture in the native checksum, divergence packet and binary
// replay so a moonlight-only divergence is visible to the existing machinery.
internal static class MoonlightSnapshot
{
    private sealed class Data { public int[] Amounts = []; }
    private static readonly ConditionalWeakTable<NetFullCombatState, Data> States = new();
    internal static int[] Get(NetFullCombatState state) => States.GetOrCreateValue(state).Amounts;
    internal static void Set(NetFullCombatState state, int[] amounts) =>
        States.GetOrCreateValue(state).Amounts = amounts.ToArray();
}

[HarmonyPatch(typeof(NetFullCombatState), nameof(NetFullCombatState.FromRun))]
internal static class MoonlightSnapshotCapturePatch
{
    private static void Postfix(IRunState runState, NetFullCombatState __result) =>
        MoonlightSnapshot.Set(__result, runState.Players.Select(MoonlightMechanics.Amount).ToArray());
}

[HarmonyPatch(typeof(NetFullCombatState), nameof(NetFullCombatState.Serialize))]
internal static class MoonlightSnapshotWritePatch
{
    private static void Postfix(NetFullCombatState __instance, PacketWriter writer)
    {
        int[] amounts = MoonlightSnapshot.Get(__instance);
        writer.WriteInt(amounts.Length);
        foreach (int amount in amounts) writer.WriteInt(amount);
    }
}

[HarmonyPatch(typeof(NetFullCombatState), nameof(NetFullCombatState.Deserialize))]
internal static class MoonlightSnapshotReadPatch
{
    private static void Postfix(NetFullCombatState __instance, PacketReader reader)
    {
        int count = reader.ReadInt();
        if (count < 0 || count > 32) throw new InvalidDataException("Invalid moonlight snapshot player count.");
        int[] amounts = new int[count];
        for (int i = 0; i < count; i++) amounts[i] = reader.ReadInt();
        MoonlightSnapshot.Set(__instance, amounts);
    }
}

[HarmonyPatch(typeof(NetFullCombatState), nameof(NetFullCombatState.Anonymized))]
internal static class MoonlightSnapshotAnonymizePatch
{
    private static void Postfix(NetFullCombatState __instance, NetFullCombatState __result) =>
        MoonlightSnapshot.Set(__result, MoonlightSnapshot.Get(__instance));
}

[HarmonyPatch(typeof(NetFullCombatState), nameof(NetFullCombatState.ToString))]
internal static class MoonlightSnapshotDiagnosticPatch
{
    private static void Postfix(NetFullCombatState __instance, ref string __result) =>
        __result += "\nMoonlight (native player order): " + string.Join(",", MoonlightSnapshot.Get(__instance));
}

