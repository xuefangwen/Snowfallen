#pragma warning disable STS001 // The upstream analyzer derives keys from class names and does not honor BaseLib CustomID.
// Explicit IDs are checked against cards.json by tools/validate_card_ids.py.
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using SnowfallenMod.DongmingCode.Mechanics;
using SnowfallenMod.DongmingCode.Powers;
using SnowfallenMod.SnowfallenCode.Powers;

namespace SnowfallenMod.DongmingCode.Cards;

[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-DONG_MING_CAI_YUE")]
public class CaiYue() : DongmingCard(
    0,
    CardType.Attack,
    CardRarity.Uncommon,
    TargetType.AnyEnemy)
{
    public override bool HasMoonlightCostX => true;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(6m, ValueProp.Move)
    ];

    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay cardPlay)
    {
        int moonlightSpent = ResolveMoonlightXValue();
        if (moonlightSpent <= 0)
        {
            return;
        }

        decimal damage = DynamicVars.Damage.BaseValue;
        AttackCommand attack = DamageCmd.Attack(damage)
            .FromCard(this, cardPlay)
            .WithHitCount(moonlightSpent)
            .WithHitFx("vfx/vfx_starry_impact", null, "slash_attack.mp3");
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        attack.Targeting(cardPlay.Target);

        await attack.Execute(choiceContext);
        if (!cardPlay.Target.IsAlive)
        {
            await MoonlightMechanics.Gain(
                Owner,
                Math.Floor(moonlightSpent / 2m));
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2m);
    }
}

[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-DONG_MING_HAN_CHE")]
public class HanChe() : DongmingCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies)
{
    public override int CanonicalMoonlightCost => 2;
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(24m, ValueProp.Move), new ExtraDamageVar(6m), new BlockVar(5m, ValueProp.Move)];
    protected override async Task OnPlay(PlayerChoiceContext c, CardPlay p)
    {
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, p)
            .TargetingAllOpponents(CombatState).Execute(c);
        await NovemberMechanics.FillHandWithStatuses(c, this, p,
            DynamicVars.ExtraDamage.BaseValue, DynamicVars.Block.BaseValue);
    }
    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(12m);
        DynamicVars.ExtraDamage.UpgradeValueBy(3m);
        DynamicVars.Block.UpgradeValueBy(3m);
    }
}

[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-DONG_MING_E_JIE")]
public class EJie() : DongmingCard(
    1,
    CardType.Attack,
    CardRarity.Rare,
    TargetType.AnyEnemy)
{
    public override int CanonicalMoonlightCost => 1;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<DoomPower>(),
        HoverTipFactory.FromPower<CalamityPower>(),
        HoverTipFactory.FromPower<ExhaustionPower>(),
        ExhaustionPursuit.CreateTip(this)
    ];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(6m, ValueProp.Move),
        new IntVar("CurseDamage", 5m)
    ];

    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        decimal damage = DamageFromCombatPiles();
        damage = DongmingAttackMechanics.DoubleAgainstExhaustion(
            cardPlay.Target,
            damage);

        await DamageCmd.Attack(damage)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash", null, "slash_attack.mp3")
            .Execute(choiceContext);
    }

    internal decimal DamageFromCombatPiles()
    {
        int curseOrStatusCount = new[] { PileType.Draw, PileType.Hand, PileType.Discard, PileType.Exhaust }
            .SelectMany(pile => pile.GetPile(Owner).Cards)
            .Count(card => card.Type is CardType.Curse or CardType.Status);
        return DynamicVars.Damage.BaseValue +
                         curseOrStatusCount *
                         DynamicVars["CurseDamage"].BaseValue;
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3m);
        DynamicVars["CurseDamage"].UpgradeValueBy(3m);
    }
}

[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-DONG_MING_CHEN_XUE")]
public class SuiShuang() : DongmingCard(
    1,
    CardType.Attack,
    CardRarity.Common,
    TargetType.AnyEnemy)
{
    public override int CanonicalMoonlightCost => 1;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(6m, ValueProp.Move)];

    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash", null, "slash_attack.mp3")
            .Execute(choiceContext);
        await SuiShuangMechanics.Resolve(choiceContext, this);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3m);
}

[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-DONG_MING_GUI_YUE")]
public class GuiYue() : DongmingCard(
    1,
    CardType.Attack,
    CardRarity.Common,
    TargetType.AnyEnemy)
{
    public override int CanonicalMoonlightCost => 1;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(6m, ValueProp.Move),
        new CardsVar(1)
    ];

    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash", null, "slash_attack.mp3")
            .Execute(choiceContext);

        List<CardModel> candidates = PileType.Discard.GetPile(Owner).Cards.ToList();
        int count = Math.Min(DynamicVars.Cards.IntValue, candidates.Count);
        if (count <= 0)
        {
            return;
        }

        IEnumerable<CardModel> selected = await CardSelectCmd.FromSimpleGrid(
            choiceContext,
            candidates,
            Owner,
            new CardSelectorPrefs(SelectionScreenPrompt, 0, count)
            {
                Cancelable = true,
                RequireManualConfirmation = true
            });
        await DongmingAttackMechanics.MoveSelectedCardsToDraw(selected);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2m);
        DynamicVars.Cards.UpgradeValueBy(1m);
    }
}

[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-DONG_MING_ZHUI_XING_HE")]
public class ZhuiXingHe() : DongmingCard(
    0,
    CardType.Attack,
    CardRarity.Rare,
    TargetType.AnyEnemy)
{
    public override int CanonicalMoonlightCost => 3;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<XuShiYinPower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(12m, ValueProp.Move),
        new PowerVar<XuShiYinPower>(2m),
        new CardsVar(2)
    ];

    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash", null, "slash_attack.mp3")
            .Execute(choiceContext);
        int marks = DynamicVars["XuShiYinPower"].IntValue;
        await PowerCmd.Apply<XuShiYinPower>(
            choiceContext, Owner.Creature, marks, Owner.Creature, this);
        List<CardModel> candidates = PileType.Draw.GetPile(Owner).Cards
            .Where(card => card.Type == CardType.Curse)
            .ToList();
        if (candidates.Count > 0)
        {
            int maximum = Math.Min(DynamicVars.Cards.IntValue, candidates.Count);
            IEnumerable<CardModel> selected =
                await CardSelectCmd.FromSimpleGrid(
                    choiceContext,
                    candidates,
                    Owner,
                    new CardSelectorPrefs(
                        new LocString(
                            "cards",
                            $"{Id.Entry}.drawSelectionScreenPrompt"),
                        0,
                        maximum)
                    {
                        Cancelable = true,
                        RequireManualConfirmation = true
                    });
            await DongmingAttackMechanics.MoveSelectedCardsToHand(
                selected.Distinct().ToList());
        }
        // 立即触发的上限取当前总层数（原来只取本牌给的层数）
        await DongmingSkillMechanics.SelectAndToggleWithCurrentMarks(
            choiceContext, Owner, this, consumeMark: true);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(4m);
        DynamicVars["XuShiYinPower"].UpgradeValueBy(1m);
        DynamicVars.Cards.UpgradeValueBy(1m);
    }
}



#pragma warning restore STS001
