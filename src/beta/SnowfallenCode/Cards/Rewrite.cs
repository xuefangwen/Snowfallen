#pragma warning disable STS001 // The upstream analyzer derives keys from class names and does not honor BaseLib CustomID.
// Explicit IDs are checked against cards.json by tools/validate_card_ids.py.
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using SnowfallenMod.SnowfallenCode.Powers;

namespace SnowfallenMod.SnowfallenCode.Cards;

[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-XUE_FANG_GAI_XIE")]
public class Rewrite() : SnowfallenCard(
    0,
    CardType.Skill,
    CardRarity.Common,
    TargetType.AnyEnemy)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<TwistPower>()
    ];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new PowerVar<TwistPower>(2m)
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        await PowerCmd.Apply<TwistPower>(
            choiceContext,
            cardPlay.Target,
            DynamicVars["TwistPower"].BaseValue,
            Owner.Creature,
            this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["TwistPower"].UpgradeValueBy(1m);
    }
}


#pragma warning restore STS001
