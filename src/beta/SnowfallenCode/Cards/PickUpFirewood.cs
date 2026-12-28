#pragma warning disable STS001 // The upstream analyzer derives keys from class names and does not honor BaseLib CustomID.
// Explicit IDs are checked against cards.json by tools/validate_card_ids.py.
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using SnowfallenMod.SnowfallenCode.Mechanics;

namespace SnowfallenMod.SnowfallenCode.Cards;

[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-XUE_FANG_SHI_XIN")]
public class PickUpFirewood() : SnowfallenCard(
    0,
    CardType.Skill,
    CardRarity.Uncommon,
    TargetType.Self)
{
    protected override bool HasEnergyCostX => true;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(5m, ValueProp.Move)
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        int emberCount = ResolveEnergyXValue() + (IsUpgraded ? 1 : 0);
        if (emberCount <= 0)
        {
            return;
        }

        await EmberMechanics.CreateInHand(
            Owner,
            CombatState,
            emberCount);
        await CreatureCmd.GainBlock(
            Owner.Creature,
            DynamicVars.Block.BaseValue * emberCount,
            ValueProp.Move,
            cardPlay);
    }

    protected override void OnUpgrade()
    {
    }
}


#pragma warning restore STS001
