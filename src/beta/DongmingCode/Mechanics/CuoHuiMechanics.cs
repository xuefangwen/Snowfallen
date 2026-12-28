using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using SnowfallenMod.DongmingCode.Cards;

namespace SnowfallenMod.DongmingCode.Mechanics;

internal static class CuoHuiMechanics
{
    internal static async Task Resolve(PlayerChoiceContext context, CuoHui source)
    {
        var owner = source.Owner;
        if (owner.Creature.CombatState is not CombatState ||
            CombatManager.Instance.IsOverOrEnding || !owner.Creature.IsAlive) return;

        // 一次快照包含消耗堆；之后抽到、生成的牌不加入本次错辉，避免递归扩张。
        CardModel[] snapshot = new[]
            { PileType.Hand, PileType.Draw, PileType.Discard, PileType.Play, PileType.Exhaust }
            .SelectMany(pile => pile.GetPile(owner).Cards)
            .Where(card => card.Type == CardType.Status)
            .Distinct().ToArray();
        List<PurifiedVanillaCard> targets = [];
        foreach (var card in snapshot)
        {
            if (CombatManager.Instance.IsOverOrEnding || !owner.Creature.IsAlive) break;
            if (card.GetType().Name == "Sadness")
                await PurificationMechanics.TransformSadnessForCuoHui(context, card);
            else if (card is PurifiedVanillaCard purified) targets.Add(purified);
            else if (source.IsUpgraded)
            {
                var generated = await PurificationMechanics.TransformStatus(context, card);
                if (generated is not null) targets.Add(generated);
            }
        }

        // 先统一消耗，再执行指定效果；不能让手牌消耗入口额外重复结算。
        foreach (var card in targets)
            await PurificationMechanics.ExhaustWithoutPurifiedEffect(context, card);

        foreach (var card in targets)
        {
            try
            {
                for (int index = 0; index < 2; index++)
                {
                    if (CombatManager.Instance.IsOverOrEnding || !owner.Creature.IsAlive) break;
                    switch (card)
                    {
                        case PurifiedDebris or PurifiedSlimed or PurifiedFranticEscape:
                            if (card.TargetType == TargetType.AnyEnemy &&
                                owner.Creature.CombatState.HittableEnemies.Count == 0) break;
                            var target = card.TargetType == TargetType.AnyEnemy
                                ? DongmingAttackMechanics.RandomEnemy(owner) : null;
                            await CardCmd.AutoPlay(context, card, target);
                            break;
                        case PurifiedBeckon or PurifiedBurn or PurifiedDazed or PurifiedInfection or PurifiedToxic or PurifiedWither:
                            // 等同回合末的效果阶段；两次之间回到手牌，不触发抽牌效果。
                            await CardPileCmd.Add(card, PileType.Play);
                            await PurifiedVanillaEffects.OnTurnEndInHand(context, card);
                            if (index == 0) await CardPileCmd.Add(card, PileType.Hand);
                            break;
                        case PurifiedSoot or PurifiedVoid or PurifiedWound:
                            // 只取翻转收益，不连带抽到收益、人工/虚实印等其他入口。
                            await PurifiedVanillaEffects.OnPurified(context, card);
                            break;
                    }
                }
            }
            finally
            {
                await PurificationMechanics.ExhaustWithoutPurifiedEffect(context, card);
            }
        }
    }
}
