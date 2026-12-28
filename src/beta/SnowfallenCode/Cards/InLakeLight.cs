#pragma warning disable STS001 // The upstream analyzer derives keys from class names and does not honor BaseLib CustomID.
// Explicit IDs are checked against cards.json by tools/validate_card_ids.py.
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using SnowfallenMod.SnowfallenCode.Mechanics;
using SnowfallenMod.SnowfallenCode.Powers;

namespace SnowfallenMod.SnowfallenCode.Cards;

[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-XUE_FANG_HU_GUANG_LI")]
public class InLakeLight() : SnowfallenCard(
    0,
    CardType.Skill,
    CardRarity.Rare,
    TargetType.Self)
{
    [SavedProperty] public int EmberPlaysTowardsAutoPlay { get; set; }

    public override async Task BeforeCombatStart()
    {
        EmberPlaysTowardsAutoPlay = 0;
        await base.BeforeCombatStart();
    }

    internal int RecordEmberPlays(int count)
    {
        int total = EmberPlaysTowardsAutoPlay + Math.Max(0, count);
        EmberPlaysTowardsAutoPlay = total % 3;
        return total / 3;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Player != Owner || cardPlay.Card is not IEmberCard ember ||
            Pile?.Type is not (PileType.Hand or PileType.Draw or PileType.Discard or PileType.Play)) return;

        // Native replays already deliver separate CardPlay callbacks. Ember fusion replays
        // resolve inside a single callback, so count those additional resolutions here.
        int triggers = RecordEmberPlays(1 + Math.Max(0, ember.ReplayCount));
        for (int i = 0; i < triggers; i++)
        {
            if (Owner.Creature.IsDead || CombatManager.Instance.IsOverOrEnding ||
                Pile?.Type is not (PileType.Hand or PileType.Draw or PileType.Discard or PileType.Play)) break;
            await CardCmd.AutoPlay(choiceContext, this, null);
        }
    }

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<WaterBreathPower>(),
        HoverTipFactory.FromPower<LakeLightEmberDamagePower>()
    ];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new PowerVar<WaterBreathPower>(2m),
        new DynamicVar("EmberDamage", 3m)
    ];

    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay cardPlay)
    {
        await WaterBreathMechanics.Gain(
            choiceContext,
            Owner.Creature,
            DynamicVars["WaterBreathPower"].BaseValue,
            Owner.Creature,
            this);

        LakeLightMaxHpPower tracker = Owner.Creature.Powers
            .OfType<LakeLightMaxHpPower>()
            .FirstOrDefault();
        if (tracker is not null && !tracker.IsUsageTracker)
        {
            // Old combat saves used this model as the pending damage buff.
            // Replace it with the new split tracker/pending-power model.
            await PowerCmd.Remove(tracker);
            tracker = null;
        }

        if (tracker is null)
        {
            await PowerCmd.Apply<LakeLightMaxHpPower>(
                choiceContext,
                Owner.Creature,
                1m,
                Owner.Creature,
                this);
            tracker = Owner.Creature.Powers
                .OfType<LakeLightMaxHpPower>()
                .First();
        }
        else
        {
            await PowerCmd.ModifyAmount(
                choiceContext,
                tracker,
                1m,
                Owner.Creature,
                this);
        }

        tracker.IsUsageTracker = true;
        decimal increase = tracker.Amount *
                           DynamicVars["EmberDamage"].BaseValue;
        LakeLightEmberDamagePower pending = Owner.Creature.Powers
            .OfType<LakeLightEmberDamagePower>()
            .FirstOrDefault();
        if (pending is not null)
        {
            await PowerCmd.ModifyAmount(
                choiceContext,
                pending,
                increase,
                Owner.Creature,
                this);
            return;
        }

        await PowerCmd.Apply<LakeLightEmberDamagePower>(
            choiceContext,
            Owner.Creature,
            increase,
            Owner.Creature,
            this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["EmberDamage"].UpgradeValueBy(1m);
    }
}


#pragma warning restore STS001
