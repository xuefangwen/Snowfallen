#pragma warning disable STS001 // The upstream analyzer derives keys from class names and does not honor BaseLib CustomID.
// Explicit IDs are checked against cards.json by tools/validate_card_ids.py.
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using SnowfallenMod.SnowfallenCode.Powers;

namespace SnowfallenMod.SnowfallenCode.Cards;

// Legacy compatibility model. Old saves may still contain the original
// PROLOGUE id, so keep it loadable but remove it from the reward pool.
[BaseLib.Utils.Pool(typeof(SnowfallenMod.SnowfallenCode.Character.RetiredSnowfallenCardPool))]
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-XUE_FANG_XUAN_HU_BIAN_JIU_BAN")]
public class Prologue() : SnowfallenCard(
    3,
    CardType.Power,
    CardRarity.Token,
    TargetType.Self)
{
    public override bool CanBeGeneratedInCombat => false;
    public override bool CanBeGeneratedByModifiers => false;

    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay cardPlay)
    {
        await PowerCmd.Apply<MysticFoxTransformationPower>(
            choiceContext,
            Owner.Creature,
            1m,
            Owner.Creature,
            this);
    }

    protected override void OnUpgrade()
    {
    }
}


#pragma warning restore STS001
