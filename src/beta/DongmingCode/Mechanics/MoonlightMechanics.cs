using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using SnowfallenMod.DongmingCode.Enchantments;
using SnowfallenMod.DongmingCode.Powers;

namespace SnowfallenMod.DongmingCode.Mechanics;

public static class MoonlightMechanics
{
    // A combat-state key gives each player an independent balance and makes a
    // new/reloaded battle start at zero. Nothing is stored on the run/deck.
    private sealed class Balance { public int Amount; public Action Changed; }
    private static readonly ConditionalWeakTable<PlayerCombatState, Balance> Balances = new();
    private static readonly System.Reflection.MethodInfo NotifyStateChanged =
        AccessTools.Method(typeof(CombatStateTracker), "NotifyCombatStateChanged");

    public static int Amount(Player player) => player.PlayerCombatState is { } state &&
        Balances.TryGetValue(state, out var balance) ? balance.Amount : 0;

    public static void Subscribe(PlayerCombatState state, Action listener) =>
        Balances.GetOrCreateValue(state).Changed += listener;

    public static void Unsubscribe(PlayerCombatState state, Action listener)
    {
        if (Balances.TryGetValue(state, out var balance)) balance.Changed -= listener;
    }

    private static void Set(PlayerCombatState state, int amount)
    {
        var balance = Balances.GetOrCreateValue(state);
        if (balance.Amount == amount) return;
        balance.Amount = amount;
        balance.Changed?.Invoke();
        NotifyStateChanged.Invoke(CombatManager.Instance.StateTracker, ["MoonlightChanged"]);
    }

    public static void Clear(Player player)
    {
        if (player.PlayerCombatState is { } state) Set(state, 0);
        CanXingMechanics.Clear(player);
    }

    public static async Task Gain(Player player, decimal amount)
    {
        if (amount <= 0m || player.PlayerCombatState is not { } state ||
            CombatManager.Instance.ShouldSkipCombatEffect) return;
        int before = Amount(player);
        Set(state, (int)Math.Min(int.MaxValue, before + amount));
        int gained = Amount(player) - before;
        if (gained > 0)
            foreach (var power in player.Creature.Powers.OfType<NingYuePower>().ToArray())
            {
                await power.AfterMoonlightGained(gained, player);
                power.InvokeExecutionFinished();
            }
    }

    public static Task Spend(Player player, decimal amount)
    {
        if (amount > 0m && player.PlayerCombatState is { } state &&
            !CombatManager.Instance.ShouldSkipCombatEffect)
            Set(state, (int)Math.Max(0m, Amount(player) - amount));
        return Task.CompletedTask;
    }

    // Reserve synchronously before any resource-spend hook can yield. A failed
    // reservation never changes either resource (or the card's X capture).
    internal static bool TryReserve(Player player, int amount)
    {
        if (player.PlayerCombatState is not { } state || amount < 0 || Amount(player) < amount)
            return false;
        Set(state, Amount(player) - amount);
        return true;
    }

    internal static async Task AfterSpent(Player player, int amount)
    {
        if (amount <= 0 || CombatManager.Instance.ShouldSkipCombatEffect) return;
        foreach (var power in player.Creature.Powers.OfType<CanXingPower>().ToArray())
        {
            await power.AfterMoonlightSpent(amount, player);
            power.InvokeExecutionFinished();
        }
    }

    public static int CountCursedCards(Player player) =>
        player.Deck.Cards.Count(IsCursedCard);

    public static bool IsCursedCard(CardModel card) =>
        card.Type == CardType.Curse ||
        card.Enchantment is DongmingCurseEnchantment;
}

