using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using SnowfallenMod.DongmingCode.Cards;
using SnowfallenMod.DongmingCode.Mechanics;

namespace SnowfallenMod.DongmingCode.Patches;

internal static class MoonlightPayment
{
    internal sealed record Reservation(DongmingCard Card, int Amount);

    internal static Reservation Prepare(DongmingCard card)
    {
        var state = card.Owner.PlayerCombatState ?? throw new InvalidOperationException("No active combat state.");
        int cost = Math.Max(0, card.GetMoonlightCostWithModifiers());
        int captured = card.HasMoonlightCostX ? MoonlightMechanics.Amount(card.Owner) : cost;
        // Use the native check, including BaseLib additional-resource checks,
        // before reserving anything. Native energy/Stars payment then runs
        // normally, including any BaseLib async resource-spend extensions.
        if (!state.HasEnoughResourcesFor(card, out _) || !MoonlightMechanics.TryReserve(card.Owner, cost))
            throw new InvalidOperationException("Insufficient resources; no resources were spent.");
        card.CapturedMoonlight = captured;
        card.LastMoonlightSpent = cost;
        CanXingMechanics.BeginResourceSpend(card);
        return new Reservation(card, cost);
    }

    internal static Task<(int, int)> Complete(Task<(int, int)> nativePayment, Reservation reservation)
    {
        return CanXingMechanics.CompleteResourceSpend(AfterNative(), reservation.Card);
        async Task<(int, int)> AfterNative()
        {
            var result = await nativePayment;
            await MoonlightMechanics.AfterSpent(reservation.Card.Owner, reservation.Amount);
            return result;
        }
    }
}

[HarmonyPatch(typeof(PlayerCombatState), nameof(PlayerCombatState.HasEnoughResourcesFor))]
internal static class MoonlightAffordabilityPatch
{
    private static void Postfix(CardModel card, ref UnplayableReason reason, ref bool __result)
    {
        if (card is not DongmingCard moon) return;
        // The native resource-cost flag is retained for hand/queue UI, but
        // its balance comparison and displayed icon are entirely separate.
        if (moon.GetMoonlightCostWithModifiers() > MoonlightMechanics.Amount(card.Owner))
        {
            reason |= UnplayableReason.StarCostTooHigh;
            __result = false;
        }
    }
}

[HarmonyPatch(typeof(CardModel), nameof(CardModel.SpendResources))]
internal static class MoonlightSpendPatch
{
    private static bool Prefix(CardModel __instance, ref Task<(int, int)> __result, out MoonlightPayment.Reservation __state)
    {
        __state = null;
        if (__instance is not DongmingCard moon) return true;
        try { __state = MoonlightPayment.Prepare(moon); return true; }
        catch (InvalidOperationException ex) { __result = Task.FromException<(int, int)>(ex); return false; }
    }

    private static void Postfix(MoonlightPayment.Reservation __state, ref Task<(int, int)> __result)
    { if (__state is not null) __result = MoonlightPayment.Complete(__result, __state); }
}

[HarmonyPatch(typeof(CardModel), nameof(CardModel.CostsEnergyOrStars))]
internal static class MoonlightHasResourceCostPatch
{
    private static void Postfix(CardModel __instance, bool includeGlobalModifiers, ref bool __result)
    {
        if (__instance is DongmingCard moon && !moon.HasMoonlightCostX)
            __result |= (includeGlobalModifiers ? moon.GetMoonlightCostWithModifiers() : moon.CurrentMoonlightCost) > 0;
    }
}

[HarmonyPatch]
internal static class MoonlightAutoPlayPatch
{
    private static MethodBase TargetMethod() => AccessTools.Method(typeof(CardCmd), nameof(CardCmd.AutoPlay))
        .GetCustomAttribute<AsyncStateMachineAttribute>()!.StateMachineType.GetMethod("MoveNext", BindingFlags.Instance | BindingFlags.NonPublic)!;

    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod)
    {
        int captures = 0;
        var card = AccessTools.Field(__originalMethod.DeclaringType, "card");
        var skip = AccessTools.Field(__originalMethod.DeclaringType, "skipXCapture");
        foreach (var instruction in instructions)
        {
            yield return instruction;
            if (!instruction.Calls(AccessTools.PropertyGetter(typeof(Player), nameof(Player.PlayerCombatState)))) continue;
            // This is the native X-capture point, after play/target validation
            // and any awaits. Capturing in an AutoPlay prefix would run too
            // early, including for blocked plays or delayed target selection.
            captures++;
            yield return new CodeInstruction(OpCodes.Ldarg_0);
            yield return new CodeInstruction(OpCodes.Ldfld, card);
            yield return new CodeInstruction(OpCodes.Ldarg_0);
            yield return new CodeInstruction(OpCodes.Ldfld, skip);
            yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(MoonlightAutoPlayPatch), nameof(Capture)));
        }
        if (captures != 1) throw new InvalidOperationException("Native autoplay X-capture path changed; refusing an unsafe moonlight patch.");
    }

    private static void Capture(CardModel card, bool skipXCapture)
    {
        if (card is not DongmingCard moon || skipXCapture) return;
        moon.CapturedMoonlight = moon.HasMoonlightCostX ? MoonlightMechanics.Amount(card.Owner)
            : Math.Max(0, moon.GetMoonlightCostWithModifiers());
        moon.LastMoonlightSpent = 0;
    }
}

[HarmonyPatch(typeof(Player), nameof(Player.AfterCombatEnd))]
internal static class MoonlightCombatEndPatch
{
    private static void Postfix(Player __instance) => MoonlightMechanics.Clear(__instance);
}

[HarmonyPatch(typeof(Player), nameof(Player.ResetCombatState))]
internal static class MoonlightCombatResetPatch
{
    private static void Prefix(Player __instance) => MoonlightMechanics.Clear(__instance);
}

[HarmonyPatch(typeof(CardModel), nameof(CardModel.SetToFreeThisTurn))]
internal static class MoonlightFreeTurnPatch
{
    private static void Postfix(CardModel __instance)
    { if (__instance is DongmingCard moon) moon.SetMoonlightCostThisTurn(0); }
}

[HarmonyPatch(typeof(CardModel), nameof(CardModel.SetToFreeThisCombat))]
internal static class MoonlightFreeCombatPatch
{
    private static void Postfix(CardModel __instance)
    { if (__instance is DongmingCard moon) moon.SetMoonlightCostThisCombat(0); }
}

[HarmonyPatch(typeof(CardModel), nameof(CardModel.EndOfTurnCleanup))]
internal static class MoonlightTurnCleanupPatch
{
    private static void Postfix(CardModel __instance)
    { if (__instance is DongmingCard moon) moon.CleanupMoonlightCosts(true); }
}

[HarmonyPatch(typeof(CardModel), nameof(CardModel.OnPlayWrapper))]
internal static class MoonlightPlayCleanupPatch
{
    private static void Postfix(CardModel __instance, ref Task __result)
    { if (__instance is DongmingCard moon) __result = Complete(__result, moon); }
    private static async Task Complete(Task task, DongmingCard moon)
    {
        await task;
        moon.CleanupMoonlightCosts(false);
    }
}
