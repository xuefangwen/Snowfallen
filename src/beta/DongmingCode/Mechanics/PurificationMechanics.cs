using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Enchantments;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using SnowfallenMod.DongmingCode.Cards;
using SnowfallenMod.DongmingCode.Enchantments;
using SnowfallenMod.DongmingCode.Powers;
using SnowfallenMod.DongmingCode.Relics;
using SnowfallenMod.SnowfallenCode.Cards;
using SnowfallenMod.SnowfallenCode.Extensions;
using VanillaVoid = MegaCrit.Sts2.Core.Models.Cards.Void;

namespace SnowfallenMod.DongmingCode.Mechanics;

public static class PurificationMechanics
{
    private static readonly HashSet<CardModel> TransformingCards =
        new(ReferenceEqualityComparer.Instance);
    private static readonly HashSet<CardModel> ExhaustingFromHand =
        new(ReferenceEqualityComparer.Instance);

    public static bool IsTransformable(CardModel card) =>
        card is IMoonPhaseCard or PurifiedVanillaCard ||
        card is Day0Curse or RottenWood ||
        IsSupportedVanillaCard(card) || card.GetType().Name == "Sadness" ||
        card.Enchantment is DongmingCurseEnchantment &&
        card.Type is CardType.Attack or CardType.Skill or CardType.Power;

    public static bool IsPurifiedCard(CardModel card) =>
        card is PurifiedVanillaCard;

    public static bool IsGeneratedPurifiedCard(CardModel card) =>
        card is PurifiedVanillaCard;

    public static IHoverTip GetOriginalHoverTip(PurifiedVanillaCard card) => card switch
    {
        PurifiedAscendersBane => HoverTipFactory.FromCard<AscendersBane>(),
        PurifiedBadLuck => HoverTipFactory.FromCard<BadLuck>(),
        PurifiedBeckon => HoverTipFactory.FromCard<Beckon>(),
        PurifiedBurn => HoverTipFactory.FromCard<Burn>(),
        PurifiedClumsy => HoverTipFactory.FromCard<Clumsy>(),
        PurifiedCurseOfTheBell => HoverTipFactory.FromCard<CurseOfTheBell>(),
        PurifiedDazed => HoverTipFactory.FromCard<Dazed>(),
        PurifiedDebris => HoverTipFactory.FromCard<Debris>(),
        PurifiedDebt => HoverTipFactory.FromCard<Debt>(),
        PurifiedDecay => HoverTipFactory.FromCard<Decay>(),
        PurifiedDoubt => HoverTipFactory.FromCard<Doubt>(),
        PurifiedEnthralled => HoverTipFactory.FromCard<Enthralled>(),
        PurifiedFolly => HoverTipFactory.FromCard<Folly>(),
        PurifiedFranticEscape => HoverTipFactory.FromCard<FranticEscape>(),
        PurifiedGreed => HoverTipFactory.FromCard<Greed>(),
        PurifiedGuilty => HoverTipFactory.FromCard<Guilty>(),
        PurifiedInfection => HoverTipFactory.FromCard<Infection>(),
        PurifiedInjury => HoverTipFactory.FromCard<Injury>(),
        PurifiedNormality => HoverTipFactory.FromCard<Normality>(),
        PurifiedPoorSleep => HoverTipFactory.FromCard<PoorSleep>(),
        PurifiedRegret => HoverTipFactory.FromCard<Regret>(),
        PurifiedShame => HoverTipFactory.FromCard<Shame>(),
        PurifiedSlimed => HoverTipFactory.FromCard<Slimed>(),
        PurifiedSoot => HoverTipFactory.FromCard<Soot>(),
        PurifiedSporeMind => HoverTipFactory.FromCard<SporeMind>(),
        PurifiedToxic => HoverTipFactory.FromCard<Toxic>(),
        PurifiedVoid => HoverTipFactory.FromCard<VanillaVoid>(),
        PurifiedWither => HoverTipFactory.FromCard<Wither>(),
        PurifiedWound => HoverTipFactory.FromCard<Wound>(),
        PurifiedWrithe => HoverTipFactory.FromCard<Writhe>(),
        _ => throw new InvalidOperationException($"No original hover tip for {card.GetType().FullName}.")
    };

    public static IHoverTip GetPurifiedHoverTip(CardModel card) => card switch
    {
        AscendersBane => HoverTipFactory.FromCard<PurifiedAscendersBane>(
            upgrade: card.IsMutable &&
                card.Owner?.Relics.Any(relic => relic is ShadowMoonNecklace) == true),
        BadLuck => HoverTipFactory.FromCard<PurifiedBadLuck>(),
        Beckon => HoverTipFactory.FromCard<PurifiedBeckon>(),
        Burn => HoverTipFactory.FromCard<PurifiedBurn>(),
        Clumsy => HoverTipFactory.FromCard<PurifiedClumsy>(),
        CurseOfTheBell => HoverTipFactory.FromCard<PurifiedCurseOfTheBell>(),
        Dazed => HoverTipFactory.FromCard<PurifiedDazed>(),
        Debris => HoverTipFactory.FromCard<PurifiedDebris>(),
        Debt => HoverTipFactory.FromCard<PurifiedDebt>(),
        Decay => HoverTipFactory.FromCard<PurifiedDecay>(),
        Doubt => HoverTipFactory.FromCard<PurifiedDoubt>(),
        Enthralled => HoverTipFactory.FromCard<PurifiedEnthralled>(),
        Folly => HoverTipFactory.FromCard<PurifiedFolly>(),
        FranticEscape => HoverTipFactory.FromCard<PurifiedFranticEscape>(),
        Greed => HoverTipFactory.FromCard<PurifiedGreed>(),
        Guilty => HoverTipFactory.FromCard<PurifiedGuilty>(),
        Infection => HoverTipFactory.FromCard<PurifiedInfection>(),
        Injury => HoverTipFactory.FromCard<PurifiedInjury>(),
        Normality => HoverTipFactory.FromCard<PurifiedNormality>(),
        PoorSleep => HoverTipFactory.FromCard<PurifiedPoorSleep>(),
        Regret => HoverTipFactory.FromCard<PurifiedRegret>(),
        Shame => HoverTipFactory.FromCard<PurifiedShame>(),
        Slimed => HoverTipFactory.FromCard<PurifiedSlimed>(),
        Soot => HoverTipFactory.FromCard<PurifiedSoot>(),
        SporeMind => HoverTipFactory.FromCard<PurifiedSporeMind>(),
        Toxic => HoverTipFactory.FromCard<PurifiedToxic>(),
        VanillaVoid => HoverTipFactory.FromCard<PurifiedVoid>(),
        RottenWood => HoverTipFactory.FromCard<PurifiedWither>(),
        Wither => HoverTipFactory.FromCard<PurifiedWither>(),
        Wound => HoverTipFactory.FromCard<PurifiedWound>(),
        Writhe => HoverTipFactory.FromCard<PurifiedWrithe>(),
        _ => null
    };

    public static bool IsSupportedVanillaCard(CardModel card) => card is
        AscendersBane or BadLuck or Beckon or Burn or Clumsy or
        CurseOfTheBell or Dazed or Debris or Debt or Decay or Doubt or
        Enthralled or Folly or FranticEscape or Greed or Guilty or Infection or
        Injury or Normality or PoorSleep or Regret or Shame or Slimed or Soot or
        SporeMind or Toxic or VanillaVoid or Wither or Wound or Writhe;

    public static async Task Transform(PlayerChoiceContext choiceContext, CardModel card)
    {
        await TransformAndGetResults(choiceContext, card);
    }

    // 返回本次翻转的确切结果，避免把翻转联动生成或抽到的其他牌误当成目标。
    internal static async Task<IReadOnlyList<CardModel>> TransformAndGetResults(
        PlayerChoiceContext choiceContext, CardModel card)
    {
        IReadOnlyList<CardModel> results = Array.Empty<CardModel>();
        CardModel generated = null;
        if (card.Enchantment is DongmingCurseEnchantment &&
            card.Type is CardType.Attack or CardType.Skill or CardType.Power)
        {
            CardCmd.ClearEnchantment(card);
            MoonPhaseMechanics.RefreshCardVisuals(card);
            results = new[] { card };
        }
        else if (card is IMoonPhaseCard moonPhaseCard)
        {
            moonPhaseCard.ToggleMoonPhase();
            if (moonPhaseCard.CurrentMoonPhase == MoonPhase.Bright && card is DongmingExclusiveCurse)
                FlipUpgradeMechanics.UpgradeFromRelic(card);
            results = new[] { card };
        }
        else if (card is PurifiedVanillaCard purified)
            generated = await ReplaceWithOriginal(choiceContext, purified);
        else if (card is RottenWood wood)
            generated = await ReplaceRottenWood(choiceContext, wood);
        else if (card is Day0Curse day0Curse)
            generated = await ReplaceDay0Curse(choiceContext, day0Curse);
        else if (card.GetType().Name == "Sadness")
        {
            bool upgraded = card.IsUpgraded || card.Owner.Relics.Any(relic => relic is ShadowMoonNecklace);
            results = await FlipUpgradeEffects.ConvertSadnessWithResults(choiceContext, card, upgraded ? 2 : 1);
        }
        else if (IsSupportedVanillaCard(card))
            generated = await ReplaceWithPurified(choiceContext, card);

        if (generated is not null) results = new[] { generated };
        if (results.Count > 0) await GrantTransformationReward(choiceContext, card);
        return results;
    }

    private static async Task GrantTransformationReward(
        PlayerChoiceContext choiceContext, CardModel card)
    {
        Player owner = card.Owner;
        // Every successful transformation emits exactly one combat flip notification,
        // including enchantment removal and DAY0 conversions.
        await MoonPhaseMechanics.NotifyCombatPhaseFlip(card, choiceContext);
        await MoonlightMechanics.Gain(owner, 1m);
        await PowerCmd.Apply<DoomPower>(
            choiceContext,
            owner.Creature,
            3m,
            owner.Creature,
            card);
    }

    public static async Task TransformTwice(
        PlayerChoiceContext choiceContext,
        CardModel card)
    {
        Player owner = card.Owner;
        HashSet<CardModel> before = new(
            PileType.Hand.GetPile(owner).Cards,
            ReferenceEqualityComparer.Instance);
        await Transform(choiceContext, card);

        CardModel second = card.Pile?.Type == PileType.Hand
            ? card
            : PileType.Hand.GetPile(owner).Cards
                .FirstOrDefault(candidate => !before.Contains(candidate));
        if (second is not null && IsTransformable(second))
            await Transform(choiceContext, second);
    }

    public static async Task SelectAndTransform(
        PlayerChoiceContext choiceContext,
        Player owner,
        CardModel source,
        int maximum,
        bool optional)
    {
        List<CardModel> candidates = PileType.Hand.GetPile(owner).Cards
            .Where(card => !ReferenceEquals(card, source))
            .Where(IsTransformable)
            .ToList();
        int max = Math.Min(maximum, candidates.Count);
        if (max <= 0)
        {
            return;
        }

        int minimum = optional ? 0 : max;
        CardSelectorPrefs prefs = new(
            DongmingSkillMechanics.FlipSelectionPrompt("cards", $"{source.Id.Entry}.selectionScreenPrompt"),
            minimum,
            max)
        {
            Cancelable = optional,
            RequireManualConfirmation = true
        };
        IEnumerable<CardModel> selected = await CardSelectCmd.FromHand(
            choiceContext,
            owner,
            prefs,
            candidates.Contains,
            source);
        foreach (CardModel selectedCard in selected.Distinct().ToList())
        {
            await Transform(choiceContext, selectedCard);
        }
    }

    public static void MarkExhaustingFromHand(CardModel card)
    {
        if (card is PurifiedVanillaCard && card.Pile?.Type == PileType.Hand)
        {
            ExhaustingFromHand.Add(card);
        }
    }

    public static bool ConsumeExhaustedFromHand(CardModel card) =>
        ExhaustingFromHand.Remove(card);

    public static bool ConsumeTransforming(CardModel card) =>
        TransformingCards.Remove(card);

    // 返回确切的新实例，避免把翻转联动额外生成或抽到的牌误当作本次翻转结果。
    internal static async Task<PurifiedVanillaCard> TransformStatus(
        PlayerChoiceContext context, CardModel original)
    {
        if (original is PurifiedVanillaCard || original.Type != CardType.Status ||
            !IsSupportedVanillaCard(original)) return null;
        var generated = await ReplaceWithPurified(context, original);
        if (generated is not null) await GrantTransformationReward(context, original);
        return generated;
    }

    internal static async Task TransformSadnessForCuoHui(
        PlayerChoiceContext context, CardModel original)
    {
        int joyCount = original.Owner.Relics.Any(relic => relic is ShadowMoonNecklace) ? 4 : 2;
        if (await FlipUpgradeEffects.ConvertSadness(context, original, joyCount))
            await GrantTransformationReward(context, original);
    }

    // 错辉自行指定两次效果；搬入消耗堆不能再触发一次燃锋/腐毒的手牌消耗效果。
    internal static async Task ExhaustWithoutPurifiedEffect(
        PlayerChoiceContext context, CardModel card)
    {
        if (card.Pile?.Type == PileType.Exhaust) return;
        TransformingCards.Add(card);
        try { await CardCmd.Exhaust(context, card, false, false); }
        finally
        {
            TransformingCards.Remove(card);
            ExhaustingFromHand.Remove(card);
        }
    }

    // 翻转替换旧实例时直接移出战斗，不进入消耗堆，也不触发消耗事件。
    // 局外牌组及已脱离战斗牌堆的实例不在此入口处理。
    internal static async Task<bool> RemoveForTransformation(CardModel card)
    {
        if (card.Pile is not { IsCombatPile: true }) return false;
        await CardPileCmd.RemoveFromCombat(card);
        return card.Pile is null;
    }

    private static async Task<PurifiedVanillaCard> ReplaceWithPurified(
        PlayerChoiceContext choiceContext,
        CardModel original)
    {
        Player owner = original.Owner;
        if (original.Enchantment is DongmingCurseEnchantment)
        {
            CardCmd.ClearEnchantment(original);
        }

        if (!await RemoveForTransformation(original)) return null;

        PurifiedVanillaCard generated = CreatePurified(original, owner);
        FlipUpgradeMechanics.Transfer(original, generated);
        await CardPileCmd.AddGeneratedCardToCombat(
            generated,
            PileType.Hand,
            owner,
            CardPilePosition.Bottom);
        await generated.ResolvePurified(choiceContext);
        return generated;
    }

    /// <summary>
    /// 东铭对【DAY0的诅咒】的转换：把这张诅咒移出战斗，
    /// 并在手牌生成一张未升级的【我欲成仙】。
    /// 与净化原版诅咒同一套口径（移出战斗 → 生成到手牌），
    /// 月华/灾厄奖励由 Transform 统一结算。
    /// </summary>
    private static async Task<CardModel> ReplaceRottenWood(PlayerChoiceContext context, RottenWood wood)
    {
        Player owner = wood.Owner;
        if (!await RemoveForTransformation(wood)) return null;
        var generated = ((CombatState)owner.Creature.CombatState).CreateCard<PurifiedWither>(owner);
        generated.RottenWoodEthereal = true;
        generated.HealingAmount = 5;
        FlipUpgradeMechanics.Transfer(wood, generated);
        await CardPileCmd.AddGeneratedCardToCombat(generated, PileType.Hand, owner, CardPilePosition.Bottom);
        await generated.ResolvePurified(context);
        return generated;
    }

    private static async Task<CardModel> ReplaceDay0Curse(
        PlayerChoiceContext choiceContext,
        Day0Curse curse)
    {
        Player owner = curse.Owner;

        if (!await RemoveForTransformation(curse)) return null;

        CombatState combat = (CombatState)owner.Creature.CombatState;
        CardModel generated = combat.CreateCard<WuYuChengXian>(owner);
        FlipUpgradeMechanics.UpgradeFromRelic(generated);
        await CardPileCmd.AddGeneratedCardToCombat(
            generated,
            PileType.Hand,
            owner,
            CardPilePosition.Bottom);
        return generated;
    }

    private static async Task<CardModel> ReplaceWithOriginal(
        PlayerChoiceContext choiceContext,
        PurifiedVanillaCard purified)
    {
        Player owner = purified.Owner;
        if (!await RemoveForTransformation(purified)) return null;

        await PurifiedVanillaEffects.OnReversed(choiceContext, purified);

        CardModel generated = CreateOriginal(purified, owner);
        FlipUpgradeMechanics.Transfer(purified, generated);
        await CardPileCmd.AddGeneratedCardToCombat(
            generated,
            PileType.Hand,
            owner,
            CardPilePosition.Bottom);
        return generated;
    }

    private static PurifiedVanillaCard CreatePurified(
        CardModel original,
        Player owner)
    {
        CombatState combat = (CombatState)owner.Creature.CombatState;
        PurifiedVanillaCard generated = original switch
        {
            AscendersBane => combat.CreateCard<PurifiedAscendersBane>(owner),
            BadLuck => combat.CreateCard<PurifiedBadLuck>(owner),
            Beckon => combat.CreateCard<PurifiedBeckon>(owner),
            Burn => combat.CreateCard<PurifiedBurn>(owner),
            Clumsy => combat.CreateCard<PurifiedClumsy>(owner),
            CurseOfTheBell => combat.CreateCard<PurifiedCurseOfTheBell>(owner),
            Dazed => combat.CreateCard<PurifiedDazed>(owner),
            Debris => combat.CreateCard<PurifiedDebris>(owner),
            Debt => combat.CreateCard<PurifiedDebt>(owner),
            Decay => combat.CreateCard<PurifiedDecay>(owner),
            Doubt => combat.CreateCard<PurifiedDoubt>(owner),
            Enthralled => combat.CreateCard<PurifiedEnthralled>(owner),
            Folly => combat.CreateCard<PurifiedFolly>(owner),
            FranticEscape => combat.CreateCard<PurifiedFranticEscape>(owner),
            Greed => combat.CreateCard<PurifiedGreed>(owner),
            Guilty => combat.CreateCard<PurifiedGuilty>(owner),
            Infection => combat.CreateCard<PurifiedInfection>(owner),
            Injury => combat.CreateCard<PurifiedInjury>(owner),
            Normality => combat.CreateCard<PurifiedNormality>(owner),
            PoorSleep => combat.CreateCard<PurifiedPoorSleep>(owner),
            Regret => combat.CreateCard<PurifiedRegret>(owner),
            Shame => combat.CreateCard<PurifiedShame>(owner),
            Slimed => combat.CreateCard<PurifiedSlimed>(owner),
            Soot => combat.CreateCard<PurifiedSoot>(owner),
            SporeMind => combat.CreateCard<PurifiedSporeMind>(owner),
            Toxic => combat.CreateCard<PurifiedToxic>(owner),
            VanillaVoid => combat.CreateCard<PurifiedVoid>(owner),
            Wither wither => CreatePurifiedWither(combat, owner, wither),
            Wound => combat.CreateCard<PurifiedWound>(owner),
            Writhe => combat.CreateCard<PurifiedWrithe>(owner),
            _ => throw new InvalidOperationException(
                $"No purified card is mapped for {original.GetType().FullName}.")
        };
        // Only the generated purified face receives this relic upgrade. Never
        // touch the original curse, its deck instance, or other purified cards.
        if (generated is PurifiedAscendersBane &&
            owner.Relics.Any(relic => relic is ShadowMoonNecklace))
        {
            CardCmd.Upgrade(generated);
        }
        return generated;
    }

    private static PurifiedWither CreatePurifiedWither(CombatState combat, Player owner, Wither original)
    {
        PurifiedWither generated = combat.CreateCard<PurifiedWither>(owner);
        generated.HealingAmount = (int)original.DynamicVars.Damage.BaseValue;
        return generated;
    }

    private static Wither CreateWither(CombatState combat, Player owner, PurifiedWither purified)
    {
        Wither generated = combat.CreateCard<Wither>(owner);
        // Combat generation can already apply the Aeonglass upgrade count.
        if (!purified.RottenWoodEthereal)
            generated.DynamicVars.Damage.BaseValue = purified.HealingAmount;
        return generated;
    }

    private static CardModel CreateOriginal(
        PurifiedVanillaCard purified,
        Player owner)
    {
        CombatState combat = (CombatState)owner.Creature.CombatState;
        return purified switch
        {
            PurifiedAscendersBane => combat.CreateCard<AscendersBane>(owner),
            PurifiedBadLuck => combat.CreateCard<BadLuck>(owner),
            PurifiedBeckon => combat.CreateCard<Beckon>(owner),
            PurifiedBurn => combat.CreateCard<Burn>(owner),
            PurifiedClumsy => combat.CreateCard<Clumsy>(owner),
            PurifiedCurseOfTheBell => combat.CreateCard<CurseOfTheBell>(owner),
            PurifiedDazed => combat.CreateCard<Dazed>(owner),
            PurifiedDebris => combat.CreateCard<Debris>(owner),
            PurifiedDebt => combat.CreateCard<Debt>(owner),
            PurifiedDecay => combat.CreateCard<Decay>(owner),
            PurifiedDoubt => combat.CreateCard<Doubt>(owner),
            PurifiedEnthralled => combat.CreateCard<Enthralled>(owner),
            PurifiedFolly => combat.CreateCard<Folly>(owner),
            PurifiedFranticEscape => combat.CreateCard<FranticEscape>(owner),
            PurifiedGreed => combat.CreateCard<Greed>(owner),
            PurifiedGuilty => combat.CreateCard<Guilty>(owner),
            PurifiedInfection => combat.CreateCard<Infection>(owner),
            PurifiedInjury => combat.CreateCard<Injury>(owner),
            PurifiedNormality => combat.CreateCard<Normality>(owner),
            PurifiedPoorSleep => combat.CreateCard<PoorSleep>(owner),
            PurifiedRegret => combat.CreateCard<Regret>(owner),
            PurifiedShame => combat.CreateCard<Shame>(owner),
            PurifiedSlimed => combat.CreateCard<Slimed>(owner),
            PurifiedSoot => combat.CreateCard<Soot>(owner),
            PurifiedSporeMind => combat.CreateCard<SporeMind>(owner),
            PurifiedToxic => combat.CreateCard<Toxic>(owner),
            PurifiedVoid => combat.CreateCard<VanillaVoid>(owner),
            PurifiedWither wither => CreateWither(combat, owner, wither),
            PurifiedWound => combat.CreateCard<Wound>(owner),
            PurifiedWrithe => combat.CreateCard<Writhe>(owner),
            _ => throw new InvalidOperationException(
                $"No original card is mapped for {purified.GetType().FullName}.")
        };
    }
}

internal static class PurifiedVanillaEffects
{
    public static async Task OnReversed(
        PlayerChoiceContext choiceContext,
        PurifiedVanillaCard card)
    {
        switch (card)
        {
            case PurifiedDebt debt:
                await RemoveInterestReward(
                    choiceContext,
                    debt,
                    debt.InterestReward > 0
                        ? debt.InterestReward
                        : 20m + debt.DiscardCount * 5m);
                break;
            case PurifiedWrithe writhe:
                writhe.PendingNextTurnTriggers = 0;
                await ResolveWritheEffect(choiceContext, card);
                break;
            case PurifiedPoorSleep poorSleep:
                poorSleep.UpgradeTimers.Clear();
                poorSleep.Pending = 0;
                poorSleep.DueNextTurn = 0;
                poorSleep.DueFollowingTurn = 0;
                await SyncAnMianPower(choiceContext, card.Owner);
                break;
        }
    }

    public static async Task OnPurified(
        PlayerChoiceContext choiceContext,
        PurifiedVanillaCard card)
    {
        Player owner = card.Owner;
        switch (card)
        {
            case PurifiedVoid:
                await PlayerCmd.GainEnergy(FlipUpgradeMechanics.Value(card, 2, 3), owner);
                await MoonlightMechanics.Gain(owner, 2m);
                break;
            case PurifiedAscendersBane:
                await ApplySoar(choiceContext, card, card.DynamicVars["SoarTurns"].BaseValue);
                await PowerCmd.Apply<WeakPower>(
                    choiceContext, owner.Creature, card.DynamicVars["WeakPower"].BaseValue, owner.Creature, card);
                await MoonlightMechanics.Gain(owner, card.DynamicVars.Stars.BaseValue);
                break;
            case PurifiedCurseOfTheBell:
                await GrantVigorToAllies(choiceContext, owner, owner.Relics.Count * FlipUpgradeMechanics.Value(card, 1, 2));
                break;
            case PurifiedClumsy:
                await FlipUpgradeEffects.ApplyClever(choiceContext, card);
                break;
            case PurifiedGreed:
                await PlayerCmd.GainGold(FlipUpgradeMechanics.Value(card, 20, 30), owner, false);
                await MoonlightMechanics.Gain(owner, FlipUpgradeMechanics.Value(card, 2, 3));
                await PowerCmd.Apply<FrailPower>(
                    choiceContext, owner.Creature, 1m, owner.Creature, card);
                break;
            case PurifiedGuilty:
                await CreatureCmd.Damage(
                    choiceContext,
                    owner.Creature,
                    3m,
                    DamageProps.cardHpLoss,
                    card,
                    null);
                await PlayerCmd.GainEnergy(1m, owner);
                await MoonlightMechanics.Gain(owner, FlipUpgradeMechanics.Value(card, 1, 2));
                await CardPileCmd.Draw(choiceContext, (int)FlipUpgradeMechanics.Value(card, 3, 4), owner, false);
                break;
            case PurifiedInjury:
                await CreatureCmd.Heal(owner.Creature, FlipUpgradeMechanics.Value(card, 6, 7));
                await MoonlightMechanics.Gain(owner, FlipUpgradeMechanics.Value(card, 2, 3));
                break;
            case PurifiedPoorSleep poorSleep:
                AddPoorSleepPending(poorSleep);
                await SyncAnMianPower(choiceContext, owner);
                break;
            case PurifiedWrithe:
                await ResolveWritheEffect(choiceContext, card);
                break;
            case PurifiedSoot:
                await EnchantRandomAttack(card);
                break;
            case PurifiedWound:
                await PowerCmd.Apply<RegenPower>(
                    choiceContext, owner.Creature, FlipUpgradeMechanics.Value(card, 3, 4), owner.Creature, card);
                break;
            case PurifiedDebt debt:
                await AddDebtInterestReward(choiceContext, debt, (int)FlipUpgradeMechanics.Value(card, 20, 25) + debt.DiscardCount * (int)FlipUpgradeMechanics.Value(card, 5, 8));
                break;
            case PurifiedFolly:
                await ResolveFolly(choiceContext, card);
                break;
            case PurifiedNormality:
                await MoonlightMechanics.Gain(owner, FlipUpgradeMechanics.Value(card, 2m, 4m));
                await PowerCmd.Apply<DoomPower>(
                    choiceContext, owner.Creature, 5m, owner.Creature, card);
                await CardPileCmd.Draw(choiceContext, (int)FlipUpgradeMechanics.Value(card, 3m, 5m), owner);
                await PowerCmd.Apply<DrawCardsNextTurnPower>(
                    choiceContext, owner.Creature, FlipUpgradeMechanics.Value(card, 3m, 5m), owner.Creature, card);
                break;
        }
    }

    public static async Task OnPlay(
        PlayerChoiceContext choiceContext,
        PurifiedVanillaCard card,
        CardPlay cardPlay)
    {
        Player owner = card.Owner;
        switch (card)
        {
            case PurifiedDebris:
                await PlayerCmd.GainEnergy(FlipUpgradeMechanics.Value(card, 1, 2), owner);
                await CardPileCmd.Draw(choiceContext, (int)FlipUpgradeMechanics.Value(card, 2, 3), owner, false);
                await MoonlightMechanics.Gain(owner, FlipUpgradeMechanics.Value(card, 1, 2));
                break;
            case PurifiedFranticEscape when cardPlay.Target is not null:
                SandpitPower sandpit = owner.Creature.CombatState?.Enemies
                    .SelectMany(enemy => enemy.Powers.OfType<SandpitPower>())
                    .FirstOrDefault(power => power.Target == owner.Creature)
                    ?? cardPlay.Target.Powers.OfType<SandpitPower>().FirstOrDefault(power => power.Target == owner.Creature);
                if (sandpit is not null)
                {
                    await PowerCmd.ModifyAmount(
                        choiceContext, sandpit, FlipUpgradeMechanics.Value(card, 2, 3), sandpit.Owner, card);
                }
                break;
            case PurifiedSlimed:
                await CardPileCmd.Draw(choiceContext, 2, owner, false);
                await PowerCmd.Apply<SlipperyPower>(
                    choiceContext, owner.Creature, 1m, owner.Creature, card);
                break;
            case PurifiedToxic:
                if (FlipUpgradeMechanics.Enhanced(card)) await PowerCmd.Apply<XuShiYinPower>(choiceContext, owner.Creature, 2m, owner.Creature, card);
                await CreatureCmd.Heal(owner.Creature, 5m);
                var debuffs = owner.Creature.Powers.Where(power =>
                    power.TypeForCurrentAmount == MegaCrit.Sts2.Core.Entities.Powers.PowerType.Debuff && power is not DoomPower).ToList();
                if (debuffs.Count > 0)
                    await PowerCmd.Remove(owner.RunState.Rng.CombatCardGeneration.NextItem(debuffs));
                break;
            case PurifiedSporeMind:
                await ResolveSporeMind(choiceContext, card);
                break;
            case PurifiedEnthralled:
                var usage = FlipUpgradeMechanics.Get(card);
                usage.EnthralledUses++;
                if (FlipUpgradeMechanics.Enhanced(card) && usage.EnthralledUses == 1) usage.EnthralledWaivedIncrease = true;
                else card.EnergyCost.AddThisCombat(1);
                await PlayerCmd.GainEnergy(3m, owner);
                await MoonlightMechanics.Gain(owner, 3m);
                await PowerCmd.Apply<EnergyNextTurnPower>(
                    choiceContext, owner.Creature, 3m, owner.Creature, card);
                await PowerCmd.Apply<EnthralledNextTurnMoonlightPower>(
                    choiceContext, owner.Creature, 3m, owner.Creature, card);
                break;
        }
    }

    public static async Task OnTurnEndInHand(
        PlayerChoiceContext choiceContext,
        PurifiedVanillaCard card)
    {
        switch (card)
        {
            case PurifiedBeckon:
                foreach (var enemy in card.Owner.Creature.CombatState.HittableEnemies.ToList())
                    await CreatureCmd.Damage(choiceContext, enemy, FlipUpgradeMechanics.Value(card, 12, 16),
                        DamageProps.cardHpLoss, card, null);
                break;
            case PurifiedWound:
                await PowerCmd.Apply<RegenPower>(choiceContext, card.Owner.Creature, 2m, card.Owner.Creature, card);
                break;
            case PurifiedBadLuck:
                await GenerateBadLuckReward(choiceContext, card);
                break;
            case PurifiedDazed:
                await ResolveDazed(choiceContext, card);
                break;
            case PurifiedDecay:
                await ResolveReportedEffect(choiceContext, card, false);
                break;
            case PurifiedRegret:
                if (!FlipUpgradeMechanics.Enhanced(card)) await PowerCmd.Apply<VulnerablePower>(
                    choiceContext, card.Owner.Creature, 1m,
                    card.Owner.Creature, card);
                await PowerCmd.Apply<EnergyNextTurnPower>(
                    choiceContext, card.Owner.Creature, FlipUpgradeMechanics.Value(card, 2, 3),
                    card.Owner.Creature, card);
                break;
            case PurifiedDoubt:
                if (!FlipUpgradeMechanics.Enhanced(card)) await PowerCmd.Apply<WeakPower>(
                    choiceContext, card.Owner.Creature, 1m, card.Owner.Creature, card);
                await PowerCmd.Apply<StrengthPower>(
                    choiceContext, card.Owner.Creature, FlipUpgradeMechanics.Value(card, 1, 2), card.Owner.Creature, card);
                break;
            case PurifiedBurn:
                await ResolveBurn(choiceContext, card);
                break;
            case PurifiedInfection or PurifiedToxic:
                await ResolvePoison(choiceContext, card);
                break;
            case PurifiedWither wither:
                await FlipUpgradeEffects.HealWither(choiceContext, wither);
                break;
        }
    }

    public static async Task AfterDrawn(
        PlayerChoiceContext choiceContext,
        PurifiedVanillaCard card)
    {
        switch (card)
        {
            case PurifiedVoid:
                await PlayerCmd.GainEnergy(FlipUpgradeMechanics.Value(card, 2, 3), card.Owner);
                await MoonlightMechanics.Gain(card.Owner, 2m);
                break;
            case PurifiedCurseOfTheBell:
                await GrantVigorToAllies(
                    choiceContext,
                    card.Owner,
                    card.Owner.Relics.Count * FlipUpgradeMechanics.Value(card, 1, 2));
                break;
            case PurifiedInjury:
                await CreatureCmd.Heal(card.Owner.Creature, 4m);
                await MoonlightMechanics.Gain(card.Owner, 1m);
                break;
            case PurifiedSoot:
                await EnchantRandomAttack(card);
                break;
            case PurifiedPoorSleep poorSleep:
                AddPoorSleepPending(poorSleep);
                await SyncAnMianPower(choiceContext, card.Owner);
                break;
            case PurifiedNormality:
                break;
        }
    }

    public static async Task AfterExhausted(
        PlayerChoiceContext choiceContext,
        PurifiedVanillaCard card,
        bool fromHand)
    {
        // 普通通达从任意战斗牌堆消耗均结算；升级版仍沿用原来的手牌限制。
        if (card is PurifiedWrithe && !FlipUpgradeMechanics.Enhanced(card))
        {
            await ResolveWritheEffect(choiceContext, card);
            return;
        }
        if (card is PurifiedBurn)
        {
            await ResolveBurn(choiceContext, card);
            return;
        }
        if (!fromHand) return;

        switch (card)
        {
            case PurifiedShame:
                if (FlipUpgradeMechanics.Enhanced(card)) await FlipUpgradeEffects.ClearDebuffs(choiceContext, card);
                await PowerCmd.Apply<YueZhiZuZhouPower>(
                    choiceContext, card.Owner.Creature, 2m,
                    card.Owner.Creature, card);
                break;
            case PurifiedWrithe:
                await ResolveWritheEffect(choiceContext, card);
                break;
            case PurifiedBurn:
                await ResolveBurn(choiceContext, card);
                break;
            case PurifiedInfection:
                await ResolvePoison(choiceContext, card);
                break;
        }
    }

    public static async Task RecordDebtDiscard(
        PlayerChoiceContext choiceContext,
        PurifiedDebt debt)
    {
        var lineage = FlipUpgradeMechanics.Get(debt);
        debt.DiscardCount = Math.Max(debt.DiscardCount, lineage.DebtDiscards);
        if (debt.DiscardCount >= 5)
        {
            return;
        }

        debt.DiscardCount++;
        lineage.DebtDiscards = debt.DiscardCount;
        int triggerCount = 1 + YuanShaMechanics.GetExtraTriggerCount(debt);
        await AddDebtInterestReward(choiceContext, debt, (int)FlipUpgradeMechanics.Value(debt, 5, 8) * triggerCount);
    }

    public static int RecordNormalityCardPlayed(PurifiedNormality normality)
    {
        var state = FlipUpgradeMechanics.SynchronizeNormalityCounter(normality);
        normality.CardsPlayedThisTurn = ++state.NormalityPlays;
        return normality.CardsPlayedThisTurn;
    }

    public static void ResetNormalityCounter(PurifiedNormality normality)
    {
        var state = FlipUpgradeMechanics.Get(normality);
        state.NormalityPlays = 0;
        state.NormalityTurn = normality.Owner.PlayerCombatState.TurnNumber;
        normality.CardsPlayedThisTurn = 0;
    }

    public static void AddPoorSleepPending(PurifiedPoorSleep card)
    {
        card.Pending++;
        card.DueFollowingTurn++;
        card.UpgradeTimers.Add(FlipUpgradeMechanics.Enhanced(card) ? 215 : 210);
    }

    public static int AdvancePoorSleep(PurifiedPoorSleep card)
    {
        int due = card.DueNextTurn;
        card.DueNextTurn = card.DueFollowingTurn;
        card.DueFollowingTurn = 0;
        card.Pending = Math.Max(0, card.Pending - due);
        return due;
    }

    // 兼容旧计数型记录；已有计时保留登记时固定的10%或15%，不随卡牌升级改写。
    private static void NormalizeSleepTimers(PurifiedPoorSleep card)
    {
        int nextMissing = Math.Max(0, card.DueNextTurn - card.UpgradeTimers.Count(timer => timer < 200));
        int missing = Math.Max(0, card.Pending - card.UpgradeTimers.Count);
        int next = Math.Min(nextMissing, missing);
        for (int i = 0; i < next; i++) card.UpgradeTimers.Add(110);
        for (int i = next; i < missing; i++) card.UpgradeTimers.Add(210);
    }

    internal static async Task AdvanceSleepTimers(
        PlayerChoiceContext context, Player owner, int percentage)
    {
        foreach (var card in owner.PlayerCombatState.AllCards.OfType<PurifiedPoorSleep>().ToList())
        {
            NormalizeSleepTimers(card);
            int due = 0;
            for (int i = card.UpgradeTimers.Count - 1; i >= 0; i--)
            {
                int timer = card.UpgradeTimers[i];
                if (timer % 100 != percentage) continue;
                timer -= 100;
                if (timer < 100) { card.UpgradeTimers.RemoveAt(i); due++; }
                else card.UpgradeTimers[i] = timer;
            }
            card.Pending = card.UpgradeTimers.Count;
            card.DueNextTurn = card.UpgradeTimers.Count(timer => timer < 200);
            card.DueFollowingTurn = card.Pending - card.DueNextTurn;
            for (int i = 0; i < due; i++)
            {
                decimal amount = Math.Floor(owner.Creature.MaxHp * percentage / 100m);
                await CreatureCmd.Heal(owner.Creature, amount);
                await MoonlightMechanics.Gain(owner, 4m);
                if (await HuangZaiClearMechanics.Convert(context, owner.Creature, amount, card)) continue;
                var doom = owner.Creature.Powers.OfType<DoomPower>().FirstOrDefault();
                if (doom is not null)
                    await PowerCmd.ModifyAmount(context, doom, -Math.Min(doom.Amount, amount), owner.Creature, card);
            }
        }
        await SyncAnMianPower(context, owner);
    }

    public static async Task SyncAnMianPower(PlayerChoiceContext choiceContext, Player owner)
    {
        var cards = owner.PlayerCombatState.AllCards.OfType<PurifiedPoorSleep>().ToList();
        foreach (var card in cards) NormalizeSleepTimers(card);
        await SyncSleepPower<AnMianPower>(choiceContext, owner,
            cards.Sum(card => card.UpgradeTimers.Count(timer => timer % 100 == 10)));
        await SyncSleepPower<AnMianPlusPower>(choiceContext, owner,
            cards.Sum(card => card.UpgradeTimers.Count(timer => timer % 100 == 15)));
    }

    private static async Task SyncSleepPower<T>(PlayerChoiceContext context, Player owner, int pending)
        where T : PowerModel, new()
    {
        var power = owner.Creature.Powers.OfType<T>().FirstOrDefault();
        if (pending <= 0)
        {
            if (power is not null) await PowerCmd.Remove(power);
        }
        else if (power is null)
            await PowerCmd.Apply<T>(context, owner.Creature, pending, owner.Creature, null);
        else if (power.Amount != pending)
            await PowerCmd.ModifyAmount(context, power, pending - power.Amount, owner.Creature, null);
    }

    public static async Task SyncTianZiPower(PlayerChoiceContext choiceContext, Player owner)
    {
        // 卓绝已改为翻转收益；保留旧效果模型以兼容加载，但不再建立打牌计数被动。
        foreach (var power in owner.Creature.Powers.OfType<TianZiPower>().ToList())
            await PowerCmd.Remove(power);
    }

    private static async Task ApplySoar(
        PlayerChoiceContext choiceContext,
        CardModel source,
        decimal amount)
    {
        Player owner = source.Owner;
        SoarPower soar = owner.Creature.Powers.OfType<SoarPower>().FirstOrDefault();
        if (soar is null)
        {
            await PowerCmd.Apply<SoarPower>(
                choiceContext, owner.Creature, amount, owner.Creature, source);
        }
        else
        {
            await PowerCmd.ModifyAmount(
                choiceContext, soar, amount, owner.Creature, source);
        }

        if (owner.Creature.Powers.All(power => power is not DongmingSoarDurationPower))
        {
            await PowerCmd.Apply<DongmingSoarDurationPower>(
                choiceContext, owner.Creature, 1m, owner.Creature, source);
        }
    }

    private static async Task ResolveFolly(
        PlayerChoiceContext choiceContext,
        CardModel source)
    {
        IReadOnlyList<CardModel> drawPile = PileType.Draw.GetPile(source.Owner).Cards;
        if (drawPile.Count == 0)
        {
            return;
        }

        CardSelectorPrefs prefs = new(
            new LocString("cards",
                "SNOWFALLENMOD-DONG_MING_YUAN_BAN_YUE_XIANG.folly.selectionScreenPrompt"),
            0,
            Math.Min(5, drawPile.Count))
        {
            Cancelable = true,
            RequireManualConfirmation = true
        };
        IEnumerable<CardModel> selected = await CardSelectCmd.FromSimpleGrid(
            choiceContext, drawPile, source.Owner, prefs);
        int exhaustedCount = 0;
        foreach (CardModel selectedCard in selected.ToList())
        {
            await CardCmd.Exhaust(choiceContext, selectedCard, false, false);
            if (selectedCard.Pile?.Type == PileType.Exhaust) exhaustedCount++;
            await PowerCmd.Apply<DoomPower>(
                choiceContext,
                source.Owner.Creature,
                4m,
                source.Owner.Creature,
                source);
        }
        if (FlipUpgradeMechanics.Enhanced(source) && exhaustedCount > 0) await CardPileCmd.Draw(choiceContext, exhaustedCount, source.Owner);
    }

    private static async Task EnchantRandomAttack(CardModel source)
    {
        Player owner = source.Owner;
        List<CardModel> candidates = PileType.Hand.GetPile(owner).Cards
            .Where(card => card.Type == CardType.Attack && card.Enchantment is null)
            .ToList();
        if (FlipUpgradeMechanics.Enhanced(source) && candidates.Count == 0)
            candidates = PileType.Draw.GetPile(owner).Cards.Where(card => card.Type == CardType.Attack && card.Enchantment is null).ToList();
        if (FlipUpgradeMechanics.Enhanced(source) && candidates.Count == 0)
            candidates = PileType.Discard.GetPile(owner).Cards.Where(card => card.Type == CardType.Attack && card.Enchantment is null).ToList();
        if (candidates.Count == 0) return;

        CardModel selected = owner.RunState.Rng.CombatCardGeneration.NextItem(candidates);
        CardCmd.Enchant<TezcatarasEmber>(selected, 1m);
        await Task.CompletedTask;
    }

    private static int CountSporeMind(Player owner)
    {
        int copies = owner.PlayerCombatState.AllCards.Count(card =>
            card is PurifiedSporeMind &&
            card.Pile?.Type is PileType.Hand or PileType.Draw or PileType.Discard or PileType.Exhaust);
        return copies;
    }

    internal static decimal CalculateSporeMindPoison(Player owner) => 2m + 3m * CountSporeMind(owner);
    internal static decimal CalculateSporeMindCurse(Player owner) => 1m + CountSporeMind(owner);

    private static async Task ResolveSporeMind(
        PlayerChoiceContext choiceContext,
        CardModel source)
    {
        Player owner = source.Owner;
        decimal poison = 2m + FlipUpgradeMechanics.Value(source, 3, 4) * CountSporeMind(owner);
        decimal curse = CalculateSporeMindCurse(owner);
        foreach (Creature enemy in owner.Creature.CombatState.HittableEnemies)
        {
            await PowerCmd.Apply<CursePower>(
                choiceContext, enemy, curse, owner.Creature, source);
            await PowerCmd.Apply<PoisonPower>(
                choiceContext, enemy, poison, owner.Creature, source);
        }

        CombatState combat = (CombatState)owner.Creature.CombatState;
        for (int i = 0; i < 1; i++)
        {
            PurifiedSporeMind generated = combat.CreateCard<PurifiedSporeMind>(owner);
            if (FlipUpgradeMechanics.Enhanced(source)) CardCmd.Upgrade(generated);
            await CardPileCmd.AddGeneratedCardToCombat(
                generated, FlipUpgradeMechanics.Enhanced(source) ? PileType.Draw : PileType.Discard, owner,
                FlipUpgradeMechanics.Enhanced(source) ? CardPilePosition.Random : CardPilePosition.Top);
        }
    }

    private static async Task ResolveDazed(
        PlayerChoiceContext choiceContext,
        CardModel source)
    {
        IReadOnlyList<Creature> enemies = source.Owner.Creature.CombatState.HittableEnemies;
        if (enemies.Count == 0)
        {
            return;
        }

        var selected = FlipUpgradeMechanics.Enhanced(source) ? enemies.ToList() : new List<Creature> { source.Owner.RunState.Rng.CombatTargets.NextItem(enemies) };
        foreach (var target in selected)
            await PowerCmd.Apply<DazedBrightStrengthDownPower>(choiceContext, target, FlipUpgradeMechanics.Value(source, 5, 6), source.Owner.Creature, source);
    }

    private static async Task ResolveBurn(PlayerChoiceContext context, CardModel source)
    {
        var snapshot = FlipUpgradeMechanics.Enhanced(source)
            ? PileType.Exhaust.GetPile(source.Owner).Cards.OfType<PurifiedBurn>().ToList()
            : new List<PurifiedBurn>();
        await ResolveBurnDamage(context, source);
        foreach (var burn in snapshot)
        {
            if (source.Owner.Creature.IsDead || source.Owner.Creature.CombatState.HittableEnemies.Count == 0) break;
            await ResolveBurnDamage(context, burn);
        }
    }

    internal static async Task ResolveBurnDamage(
        PlayerChoiceContext choiceContext,
        CardModel source)
    {
        IReadOnlyList<Creature> enemies = source.Owner.Creature.CombatState.HittableEnemies;
        if (enemies.Count == 0)
        {
            return;
        }

        decimal highestStrength = enemies.Max(enemy =>
            enemy.Powers.OfType<StrengthPower>().FirstOrDefault()?.Amount ?? 0m);
        List<Creature> candidates = enemies.Where(enemy =>
            (enemy.Powers.OfType<StrengthPower>().FirstOrDefault()?.Amount ?? 0m) ==
            highestStrength).ToList();
        Creature target = source.Owner.RunState.Rng.CombatTargets.NextItem(candidates);
        await CreatureCmd.Damage(
            choiceContext, target, 8m, ValueProp.Move,
            source, null);
        if (target.IsAlive)
            await PowerCmd.Apply<WeakPower>(choiceContext, target, 1m, source.Owner.Creature, source);
    }

    private static async Task ResolvePoison(
        PlayerChoiceContext choiceContext,
        CardModel source)
    {
        IReadOnlyList<Creature> enemies = source.Owner.Creature.CombatState.HittableEnemies;
        if (enemies.Count == 0)
        {
            return;
        }

        var selected = source is PurifiedInfection && FlipUpgradeMechanics.Enhanced(source) ? enemies.ToList() : new List<Creature> { source.Owner.RunState.Rng.CombatTargets.NextItem(enemies) };
        foreach (var target in selected)
            await PowerCmd.Apply<PoisonPower>(choiceContext, target, source is PurifiedToxic ? FlipUpgradeMechanics.Value(source, 6, 10) : 6m, source.Owner.Creature, source);
    }

    private static async Task ResolveReportedEffect(
        PlayerChoiceContext choiceContext,
        PurifiedVanillaCard card,
        bool cardAlreadyLeftHand)
    {
        if (card is PurifiedDecay)
        {
            await CreatureCmd.Heal(card.Owner.Creature, FlipUpgradeMechanics.Value(card, 4, 6));
            await MoonlightMechanics.Gain(card.Owner, FlipUpgradeMechanics.Value(card, 2, 3));
        }
        else if (card is PurifiedRegret)
        {
            decimal handSize = PileType.Hand.GetPile(card.Owner).Cards.Count +
                (cardAlreadyLeftHand ? 1m : 0m);
            // 悔恨：月华改为"手牌数的一半"（向下取整），治疗仍是手牌数×2。
            await MoonlightMechanics.Gain(card.Owner, Math.Floor(handSize / 2m));
            await CreatureCmd.Heal(card.Owner.Creature, handSize * 2m);
        }
    }

    private static async Task ResolveWritheEffect(
        PlayerChoiceContext choiceContext,
        PurifiedVanillaCard card)
    {
        if (FlipUpgradeMechanics.Enhanced(card)) await PowerCmd.Apply<XuShiYinPower>(choiceContext, card.Owner.Creature, 1m, card.Owner.Creature, card);
        await PowerCmd.Apply<DoomPower>(
            choiceContext,
            card.Owner.Creature,
            6m,
            card.Owner.Creature,
            card);
        foreach (Creature ally in card.Owner.Creature.CombatState.Players
                     .Select(player => player.Creature)
                     .Where(creature => creature.IsAlive))
        {
            await CreatureCmd.Heal(ally, 6m);
        }
    }

    private static async Task ApplyCurseAndDebuff<T>(
        PlayerChoiceContext choiceContext,
        CardModel source,
        decimal debuffAmount)
        where T : PowerModel
    {
        foreach (Creature enemy in source.Owner.Creature.CombatState.HittableEnemies)
        {
            await PowerCmd.Apply<CursePower>(
                choiceContext, enemy, 1m, source.Owner.Creature, source);
            await PowerCmd.Apply<T>(
                choiceContext, enemy, debuffAmount,
                source.Owner.Creature, source);
        }
    }

    private static async Task GrantVigorToAllies(
        PlayerChoiceContext choiceContext,
        Player owner,
        decimal amount)
    {
        if (amount <= 0m)
        {
            return;
        }

        foreach (Creature ally in owner.Creature.CombatState.Players
                     .Select(player => player.Creature)
                     .Where(creature => creature.IsAlive))
        {
            await PowerCmd.Apply<VigorPower>(
                choiceContext,
                ally,
                amount,
                owner.Creature,
                null);
        }
    }

    private static async Task AddInterestReward(
        PlayerChoiceContext choiceContext,
        CardModel source,
        decimal amount)
    {
        Player owner = source.Owner;

        // 每张"利息"牌绑定自己的一条 LiXiPower，互不合并。
        // 这张表只存在于本次运行内，不写入存档、不保存引用。
        InterestPowerByCard.TryGetValue(source, out LiXiPower? power);
        if (power is null || !owner.Creature.Powers.Contains(power))
        {
            LiXiPower created = await PowerCmd.Apply<LiXiPower>(
                choiceContext, owner.Creature, amount, owner.Creature, source);
            if (created is not null)
            {
                InterestPowerByCard[source] = created;
            }
        }
        else
        {
            await PowerCmd.ModifyAmount(
                choiceContext, power, amount, owner.Creature, source);
        }
    }

    private static readonly Dictionary<CardModel, LiXiPower> InterestPowerByCard =
        new(ReferenceEqualityComparer.Instance);

    private static async Task AddDebtInterestReward(
        PlayerChoiceContext choiceContext,
        PurifiedDebt debt,
        int amount)
    {
        debt.InterestReward += amount;
        await AddInterestReward(choiceContext, debt, amount);
    }

    private static async Task RemoveInterestReward(
        PlayerChoiceContext choiceContext,
        CardModel source,
        decimal amount)
    {
        LiXiPower power = source.Owner.Creature.Powers
            .OfType<LiXiPower>()
            .FirstOrDefault();
        if (power is null)
        {
            return;
        }

        // 只处理"这张牌自己的"那条 buff（与 AddInterestReward 的绑定一致）
        if (InterestPowerByCard.TryGetValue(source, out LiXiPower? bound) &&
            !ReferenceEquals(bound, power))
        {
            power = bound;
        }

        if (power.Amount <= amount)
        {
            await PowerCmd.Remove(power);
        }
        else
        {
            await PowerCmd.ModifyAmount(
                choiceContext,
                power,
                -amount,
                source.Owner.Creature,
                source);
        }
    }

    private static async Task GenerateBadLuckReward(
        PlayerChoiceContext choiceContext,
        CardModel source)
    {
        Player owner = source.Owner;
        List<CardModel> candidates = ModelDb.AllCards.Where(card =>
            card.CanBeGeneratedByModifiers &&
            card.Type == CardType.Attack &&
            !card.EnergyCost.CostsX &&
            card.EnergyCost.Canonical == 3 &&
            card.MaxUpgradeLevel > 0).ToList();
        if (candidates.Count == 0)
        {
            return;
        }

        CardModel canonical = owner.RunState.Rng.CombatCardGeneration.NextItem(candidates);
        CardModel generated = ((CombatState)owner.Creature.CombatState)
            .CreateCard(canonical, owner);
        if (generated.CurrentUpgradeLevel < generated.MaxUpgradeLevel)
        {
            CardCmd.Upgrade(generated);
        }
        if (FlipUpgradeMechanics.Enhanced(source)) FlipUpgradeEffects.EnchantGoodLuck(generated);
        generated.EnergyCost.SetThisCombat(0);
        await CardPileCmd.AddGeneratedCardToCombat(
            generated, PileType.Draw, owner, CardPilePosition.Top);
    }
}




