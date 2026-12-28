#pragma warning disable STS001 // The upstream analyzer derives keys from class names and does not honor BaseLib CustomID.
// Explicit IDs are checked against cards.json by tools/validate_card_ids.py.
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using SnowfallenMod.DongmingCode.Mechanics;
using SnowfallenMod.DongmingCode.Powers;

namespace SnowfallenMod.DongmingCode.Cards;

[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-DONG_MING_ZHAN_E")]
public class ZhanE() : DongmingCard(
    1,
    CardType.Attack,
    CardRarity.Rare,
    TargetType.RandomEnemy)
{
    public override int CanonicalMoonlightCost => 1;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<DoomPower>(),
        HoverTipFactory.FromPower<ExhaustionPower>()
    ];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(6m, ValueProp.Move),
        new IntVar("DoomReduction", 3m),
        new RepeatVar(4)
    ];

    public int CurseReplayCount => Math.Min(
        DynamicVars.Repeat.IntValue,
        PileType.Exhaust.GetPile(Owner).Cards.Count(
            MoonlightMechanics.IsCursedCard));

    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay cardPlay)
    {
        await DongmingAttackMechanics.ReduceDoom(
            choiceContext,
            Owner,
            DynamicVars["DoomReduction"].BaseValue,
            this);
        if (CombatState.HittableEnemies.Count == 0)
        {
            return;
        }

        Creature target = DongmingAttackMechanics.RandomEnemy(Owner);
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .Targeting(target)
            .WithHitFx("vfx/vfx_attack_slash", null, "slash_attack.mp3")
            .Execute(choiceContext);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Repeat.UpgradeValueBy(2m);
    }
}

[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-DONG_MING_QING_HUI")]
public class QingHui() : DongmingCard(
    1,
    CardType.Attack,
    CardRarity.Rare,
    TargetType.AnyEnemy)
{
    public override int CanonicalMoonlightCost => 2;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(9m, ValueProp.Move),
        new RepeatVar(2)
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

        List<CardModel> candidates = PileType.Discard.GetPile(Owner).Cards
            .Where(card => card.Type is CardType.Attack or CardType.Skill or CardType.Power)
            .Where(card => card.BaseReplayCount + card.GetEnchantedReplayCount() == 0)
            .ToList();
        if (candidates.Count == 0)
        {
            return;
        }

        CardModel selected = Owner.RunState.Rng.CombatCardGeneration
            .NextItem(candidates);
        selected.BaseReplayCount = DynamicVars.Repeat.IntValue;
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(5m);
    }
}

[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-DONG_MING_CUO_HUI")]
public class CuoHui() : DongmingCard(
    1,
    CardType.Skill,
    CardRarity.Rare,
    TargetType.Self)
{
    protected override void AddExtraArgsToDescription(MegaCrit.Sts2.Core.Localization.LocString description)
    {
        base.AddExtraArgsToDescription(description);
        description.Add("FlipFirst", IsUpgraded
            ? new MegaCrit.Sts2.Core.Localization.LocString("cards", Id.Entry + ".flipFirst").GetFormattedText()
            : "");
    }

    protected override Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay cardPlay) => CuoHuiMechanics.Resolve(choiceContext, this);
}

#pragma warning restore STS001
