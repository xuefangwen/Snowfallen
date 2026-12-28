#pragma warning disable STS001 // The upstream analyzer derives keys from class names and does not honor BaseLib CustomID.
// Explicit IDs are checked against cards.json by tools/validate_card_ids.py.
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using SnowfallenMod.SnowfallenCode.Powers;

namespace SnowfallenMod.SnowfallenCode.Cards;

[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-XUE_FANG_DU_YA_HAN")]
public class RavenCold() : SnowfallenCard(
    2,
    CardType.Power,
    CardRarity.Ancient,
    TargetType.Self)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<WaterBreathPower>()];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<RavenColdPower>(
            choiceContext,
            Owner.Creature,
            1m,
            Owner.Creature,
            this);
    }

    protected override void OnUpgrade()
    {
        AddKeyword(CardKeyword.Innate);
    }
}


#pragma warning restore STS001
