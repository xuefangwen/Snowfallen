#pragma warning disable STS001 // The upstream analyzer derives keys from class names and does not honor BaseLib CustomID.
// Explicit IDs are checked against cards.json by tools/validate_card_ids.py.
using BaseLib.Utils;
using SnowfallenMod.SnowfallenCode.CardPools;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using SnowfallenMod.SnowfallenCode.Mechanics;

namespace SnowfallenMod.SnowfallenCode.Cards;

[Pool(typeof(SnowfallenHiddenCardPool))]
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-XUE_FANG_SHENG_ZHANG")]
public class ShengZhang() : SnowfallenCard(
    1,
    CardType.Skill,
    CardRarity.Common,
    TargetType.Self)
{
    protected override bool IsPlayable =>
        base.IsPlayable &&
        (Owner is null || ShengZhangMechanics.UnitCount(Owner) < ShengZhangMechanics.MaxUnits);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await ShengZhangMechanics.Summon(choiceContext, Owner, this);
    }
}


#pragma warning restore STS001
