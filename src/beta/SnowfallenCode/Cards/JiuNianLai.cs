#pragma warning disable STS001 // The upstream analyzer derives keys from class names and does not honor BaseLib CustomID.
// Explicit IDs are checked against cards.json by tools/validate_card_ids.py.
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using SnowfallenMod.SnowfallenCode.Mechanics;
using SnowfallenMod.SnowfallenCode.Powers;

namespace SnowfallenMod.SnowfallenCode.Cards;

[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-XUE_FANG_JIU_NIAN_LAI")]
public class JiuNianLai() : SnowfallenCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new PowerVar<WaterBreathPower>(6m), new PowerVar<SlipperyPower>(1m)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<WaterBreathPower>(), HoverTipFactory.FromPower<SlipperyPower>(), BloodThresholdHoverTip()];

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        // 血量状态按出牌时快照；水息不足时仍可打出，只跳过水息对应的收益。
        bool highOrNormal = BloodThresholdMechanics.IsHigh(Owner.Creature) ||
                            BloodThresholdMechanics.IsNormal(Owner.Creature);
        decimal required = DynamicVars["WaterBreathPower"].BaseValue;
        decimal water = Owner.Creature.Powers.OfType<WaterBreathPower>().FirstOrDefault()?.Amount ?? 0m;
        if (water >= required)
        {
            await WaterBreathMechanics.Consume(context, Owner.Creature, required, this);
            if (Owner.Creature.IsDead || CombatManager.Instance.IsOverOrEnding) return;
            await PowerCmd.Apply<SlipperyPower>(context, Owner.Creature,
                DynamicVars["SlipperyPower"].BaseValue, Owner.Creature, this);
        }
        if (highOrNormal && !Owner.Creature.IsDead && !CombatManager.Instance.IsOverOrEnding)
        {
            // 沿用原残烛的显式失血支付：向下取整、不消耗缓冲、至少保留1生命。
            decimal loss = Math.Floor(Owner.Creature.MaxHp * 0.20m);
            await CreatureCmd.SetCurrentHp(Owner.Creature, Math.Max(1m, Owner.Creature.CurrentHp - loss));
            if (!Owner.Creature.IsDead)
                await PowerCmd.Apply<SlipperyPower>(context, Owner.Creature, 1m, Owner.Creature, this);
        }
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

#pragma warning restore STS001
