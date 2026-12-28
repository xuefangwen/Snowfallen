using System.Runtime.CompilerServices;
using System.Text.Json;
using BaseLib.Patches.Saves;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Saves.Runs;
using SnowfallenMod.DongmingCode.Cards;
using SnowfallenMod.DongmingCode.Relics;
using SnowfallenMod.SnowfallenCode.Cards;
namespace SnowfallenMod.DongmingCode.Mechanics;

public sealed class FlipUpgradeState
{
    public bool Enhanced { get; set; }
    public int EnthralledUses { get; set; }
    public bool EnthralledWaivedIncrease { get; set; }
    public int DebtDiscards { get; set; }
    public int NormalityPlays { get; set; }
    public int NormalityTurn { get; set; } = -1;
    public int WitherHealing { get; set; }
    public bool RottenWood { get; set; }
}
public static class FlipUpgradeMechanics
{
    private static readonly ConditionalWeakTable<CardModel, FlipUpgradeState> States = new();
    private static bool _initialized;
    public static void Initialize()
    {
        if (_initialized) return;
        _initialized = true;
        ExtendedSaveHandlers<CardModel, SerializableCard>.RegisterSave<string>(
            "Snowfallen.DongmingFlip.v1",
            card => States.TryGetValue(card, out var state) ? JsonSerializer.Serialize(state) : "",
            (card, text) => { if (string.IsNullOrEmpty(text)) return; States.Remove(card); States.Add(card, JsonSerializer.Deserialize<FlipUpgradeState>(text)!); },
            (text, writer) => writer.WriteString(text), reader => reader.ReadString());
    }
    public static FlipUpgradeState Get(CardModel card) => States.GetValue(card, _ => new());
    public static bool IsCombatCopy(CardModel card) => card.IsMutable && card.Owner?.PlayerCombatState is not null && card.Pile?.Type != PileType.Deck;
    // 百科用不可变模板判断升级开关；预览及读档使用无归属副本。
    // 有归属的牌仍只允许战斗副本升级，不开放牌组/营火的实际升级。
    public static int MaxCombatUpgradeLevel(CardModel card) =>
        !card.IsMutable || card.Owner is null || IsCombatCopy(card) ? 1 : 0;
    public static bool Enhanced(CardModel card) => card.IsUpgraded || (card.IsMutable && States.TryGetValue(card, out var s) && s.Enhanced);
    public static decimal Value(CardModel card, decimal normal, decimal upgraded) => Enhanced(card) ? upgraded : normal;
    public static void UpgradeFromRelic(CardModel card)
    {
        if ((card is PurifiedVanillaCard or WuYuChengXian || card is DongmingExclusiveCurse { CurrentMoonPhase: MoonPhase.Bright }) && IsCombatCopy(card) && card.Owner.Relics.Any(r => r is ShadowMoonNecklace) && !card.IsUpgraded && card.IsUpgradable)
            CardCmd.Upgrade(card);
    }
    // 卓绝仍按原规则每回合计数；同一翻转链中的旧面不能写回过期计数。
    public static FlipUpgradeState SynchronizeNormalityCounter(PurifiedNormality card)
    {
        var state = Get(card);
        int turn = card.Owner.PlayerCombatState.TurnNumber;
        if (state.NormalityTurn != turn)
        {
            state.NormalityPlays = state.NormalityTurn < 0
                ? Math.Max(state.NormalityPlays, card.CardsPlayedThisTurn) : 0;
            state.NormalityTurn = turn;
        }
        card.CardsPlayedThisTurn = state.NormalityPlays;
        return state;
    }
    public static void Transfer(CardModel original, CardModel target)
    {
        var state = Get(original);
        state.Enhanced |= original.IsUpgraded;
        if (original is PurifiedDebt debt) state.DebtDiscards = Math.Max(state.DebtDiscards, debt.DiscardCount);
        if (original is PurifiedNormality normal) SynchronizeNormalityCounter(normal);
        if (original is PurifiedWither wither) { state.WitherHealing = wither.HealingAmount; state.RottenWood = wither.RottenWoodEthereal; }
        States.Remove(target); States.Add(target, state);
        if (target is PurifiedDebt d) d.DiscardCount = state.DebtDiscards;
        if (target is PurifiedNormality n) SynchronizeNormalityCounter(n);
        if (target is PurifiedWither w && state.RottenWood) { w.RottenWoodEthereal = true; w.HealingAmount = 5; }
        else if (target is PurifiedWither w2 && state.WitherHealing > 0) w2.HealingAmount = state.WitherHealing;
        if (state.Enhanced && target is PurifiedVanillaCard && target is not PurifiedAscendersBane && !target.IsUpgraded && target.IsUpgradable) CardCmd.Upgrade(target);
        UpgradeFromRelic(target);
        if (target is PurifiedEnthralled) target.EnergyCost.SetThisCombat(Math.Max(0, state.EnthralledUses - (state.EnthralledWaivedIncrease ? 1 : 0)));
    }
}




