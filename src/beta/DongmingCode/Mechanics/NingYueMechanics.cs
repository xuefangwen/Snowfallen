using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using SnowfallenMod.DongmingCode.Cards;

namespace SnowfallenMod.DongmingCode.Mechanics;

internal static class NingYueMechanics
{
    internal static async Task TriggerOnce(PlayerChoiceContext context, PurifiedVanillaCard card)
    {
        if (CombatManager.Instance.IsOverOrEnding || !card.Owner.Creature.IsAlive) return;

        // Use the same effect categories as CuoHui, without playing, exhausting,
        // or flipping the generated card: its hand slot remains occupied throughout.
        switch (card)
        {
            case PurifiedDebris or PurifiedSlimed:
                if (card.TargetType == TargetType.AnyEnemy &&
                    card.Owner.Creature.CombatState.HittableEnemies.Count == 0) return;
                var target = card.TargetType == TargetType.AnyEnemy
                    ? DongmingAttackMechanics.RandomEnemy(card.Owner) : null;
                if (card.TargetType == TargetType.AnyEnemy && target is null) return;
                await PurifiedVanillaEffects.OnPlay(context, card, new CardPlay
                {
                    Card = card, Player = card.Owner, Target = target, ResultPile = PileType.Hand,
                    Resources = default, IsAutoPlay = true, PlayIndex = 0, PlayCount = 1
                });
                break;
            case PurifiedBeckon or PurifiedBurn or PurifiedDazed or PurifiedInfection or PurifiedToxic or PurifiedWither:
                await PurifiedVanillaEffects.OnTurnEndInHand(context, card);
                break;
            case PurifiedSoot or PurifiedVoid or PurifiedWound:
                await PurifiedVanillaEffects.OnPurified(context, card);
                break;
        }
    }
}
