using System.Threading;
using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;

namespace SnowfallenMod.SnowfallenCode.Patches;

// Fusion is an end-of-turn hook, so its two selections must not undo that turn's commitment.
internal static class EmberFusionSelectionScope
{
    private static readonly AsyncLocal<Player> Current = new();
    internal static bool IsActiveFor(Player player) => player is not null && ReferenceEquals(Current.Value, player);
    internal static IDisposable Enter(Player player) => new Scope(player);
    private sealed class Scope : IDisposable
    {
        private readonly Player _previous;
        public Scope(Player player) { _previous = Current.Value; Current.Value = player; }
        public void Dispose() => Current.Value = _previous;
    }
}

[HarmonyPatch]
public static class EmberFusionEndTurnPatch
{
    [HarmonyPrepare]
    private static bool Prepare() => AccessTools.Method(typeof(CardSelectCmd), "UndoEndTurnIfNecessary") is not null;

    private static IEnumerable<MethodBase> TargetMethods()
    {
        var method = AccessTools.Method(typeof(CardSelectCmd), "UndoEndTurnIfNecessary");
        if (method is not null) yield return method;
    }

    [HarmonyPrefix]
    public static bool Prefix(Player player) => !EmberFusionSelectionScope.IsActiveFor(player);
}
