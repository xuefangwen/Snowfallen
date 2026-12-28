#pragma warning disable STS001 // The upstream analyzer derives keys from class names and does not honor BaseLib CustomID.
// Explicit IDs are checked against cards.json by tools/validate_card_ids.py.
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using SnowfallenMod.SnowfallenCode.Powers;

namespace SnowfallenMod.SnowfallenCode.Cards;

[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-XUE_FANG_YE_YAN")]
public class GatherEmbers() : SnowfallenCard(
    2,
    CardType.Attack,
    CardRarity.Uncommon,
    TargetType.AllEnemies)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<WaterBreathPower>()];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(13m, ValueProp.Move), new PowerVar<WaterBreathPower>(4m), new IntVar("GrowthBonus", 1m)];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, play)
            .TargetingAllOpponents(CombatState).WithHitFx("vfx/vfx_attack_slash", null, "slash_attack.mp3")
            .Execute(context);
        if (Owner.Creature.IsDead || MegaCrit.Sts2.Core.Combat.CombatManager.Instance.IsOverOrEnding) return;
        var tracker = Owner.Creature.Powers.OfType<EmberTrackerPower>().FirstOrDefault();
        if (tracker?.GatherGrowthApplications >= 2) return;
        decimal required = DynamicVars["WaterBreathPower"].BaseValue;
        if ((Owner.Creature.Powers.OfType<WaterBreathPower>().FirstOrDefault()?.Amount ?? 0m) < required) return;
        tracker ??= await SnowfallenMod.SnowfallenCode.Mechanics.EmberMechanics.EnsureTracker(context, Owner, CombatState, this);
        decimal consumed = await SnowfallenMod.SnowfallenCode.Mechanics.WaterBreathMechanics.Consume(context, Owner.Creature, required, this);
        if (consumed >= required) tracker.TryAddGatherGrowth(DynamicVars["GrowthBonus"].IntValue);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(5m);
        DynamicVars["GrowthBonus"].UpgradeValueBy(1m);
    }
}

#pragma warning restore STS001
