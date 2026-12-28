using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using SnowfallenMod.SnowfallenCode.Animation;
using SnowfallenMod.SnowfallenCode.Powers;

namespace SnowfallenMod.SnowfallenCode.Patches;

// UI only: no commands, model mutation, delays or per-frame polling.
[HarmonyPatch(typeof(NHealthBar), nameof(NHealthBar.SetCreature))]
internal static class FrostHealthBarPatch
{
    [HarmonyPrepare]
    private static bool Prepare() => AccessTools.Property(typeof(NHealthBar), nameof(NHealthBar.HpBarContainer)) != null;

    [HarmonyPostfix]
    private static void Postfix(NHealthBar __instance, Creature creature)
    {
        var container = __instance.HpBarContainer;
        if (container == null || container.GetNodeOrNull(FrostHealthBarOverlay.NodeName) != null) return;
        var frame = new FrostHealthBarBinding { Name = FrostHealthBarOverlay.NodeName };
        container.AddChild(frame);
        // Keep native HP text (including its outline) above the frost decoration.
        if (container.GetNodeOrNull<Control>("HpLabel") is { } label)
            container.MoveChild(frame, label.GetIndex());
        frame.ConfigureAmountLabel(__instance.GetNode<Label>("%BlockLabel"));
        frame.Bind(creature);
    }
}

public partial class FrostHealthBarBinding : FrostHealthBarOverlay
{
    private Creature _creature;
    private bool _subscribed;

    public void Bind(Creature creature)
    {
        _creature = creature;
        Subscribe();
        Refresh();
    }

    public override void _EnterTree() { Subscribe(); }
    public override void _ExitTree()
    {
        if (!_subscribed) return;
        _creature.PowerApplied -= OnPower;
        _creature.PowerRemoved -= OnPower;
        _creature.PowerIncreased -= OnIncrease;
        _creature.PowerDecreased -= OnDecrease;
        _creature.Died -= OnLifeChanged;
        _creature.Revived -= OnLifeChanged;
        _creature.CurrentHpChanged -= OnHpChanged;
        _creature.MaxHpChanged -= OnHpChanged;
        _subscribed = false;
    }

    private void Subscribe()
    {
        if (_creature == null || _subscribed || !IsInsideTree()) return;
        _creature.PowerApplied += OnPower;
        _creature.PowerRemoved += OnPower;
        _creature.PowerIncreased += OnIncrease;
        _creature.PowerDecreased += OnDecrease;
        _creature.Died += OnLifeChanged;
        _creature.Revived += OnLifeChanged;
        _creature.CurrentHpChanged += OnHpChanged;
        _creature.MaxHpChanged += OnHpChanged;
        _subscribed = true;
        Refresh();
    }

    private void OnPower(PowerModel power) { if (power is FrostPower) Refresh(); }
    private void OnIncrease(PowerModel power, int amount, bool silent) => OnPower(power);
    private void OnDecrease(PowerModel power, bool silent) => OnPower(power);
    private void OnLifeChanged(Creature creature) => Refresh();
    private void OnHpChanged(int oldValue, int delta) => Refresh();
    private void Refresh()
    {
        int amount = _creature?.Powers.OfType<FrostPower>().FirstOrDefault()?.Amount ?? 0;
        SetState(amount, _creature?.CurrentHp ?? 0, _creature?.MaxHp ?? 0);
        Visible = _creature != null && !_creature.IsDead && amount > 0;
    }
}
