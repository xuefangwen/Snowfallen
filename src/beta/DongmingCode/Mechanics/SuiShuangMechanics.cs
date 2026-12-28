using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using SnowfallenMod.DongmingCode.Cards;
using SnowfallenMod.SnowfallenCode.Cards;

namespace SnowfallenMod.DongmingCode.Mechanics;

// 保留旧模型及机制类名，显示名称现为沉雪。
internal static class SuiShuangMechanics
{
    internal static bool IsUnflippedCandidate(CardModel card)
    {
        if (card.Type is not (CardType.Status or CardType.Curse) ||
            card is PurifiedVanillaCard) return false;
        if (card is IMoonPhaseCard phased) return phased.CurrentMoonPhase == MoonPhase.Dark;
        return PurificationMechanics.IsTransformable(card);
    }

    internal static async Task Resolve(PlayerChoiceContext context, SuiShuang source)
    {
        var owner = source.Owner;
        if (owner.Creature.CombatState is not CombatState ||
            CombatManager.Instance.IsOverOrEnding || !owner.Creature.IsAlive) return;

        // 普通版与升级版共用同一规则：三种牌堆中等概率随机选择一张未翻转牌。
        var candidates = new[] { PileType.Hand, PileType.Draw, PileType.Discard }
            .SelectMany(pile => pile.GetPile(owner).Cards)
            .Where(IsUnflippedCandidate).Distinct().ToList();
        if (candidates.Count == 0) return;
        var selected = owner.RunState.Rng.CombatCardGeneration.NextItem(candidates);
        var results = await PurificationMechanics.TransformAndGetResults(context, selected);

        // 首次正常翻转收益另算。仅处理本次翻转的确切结果，不追加入联动生成或抽到的牌。
        foreach (var card in results)
        {
            if (CombatManager.Instance.IsOverOrEnding || !owner.Creature.IsAlive) break;
            switch (card)
            {
                case DongmingExclusiveCurse or PurifiedDebris or PurifiedSlimed
                    or PurifiedFranticEscape or PurifiedEnthralled or PurifiedSporeMind
                    or Joy or WuYuChengXian:
                    if (card.TargetType == TargetType.AnyEnemy &&
                        owner.Creature.CombatState.HittableEnemies.Count == 0) break;
                    var target = card.TargetType == TargetType.AnyEnemy
                        ? DongmingAttackMechanics.RandomEnemy(owner) : null;
                    // 原版自动出牌决定牌自身的弃牌／消耗等结果去向。
                    await CardCmd.AutoPlay(context, card, target);
                    break;
                case PurifiedBadLuck or PurifiedDecay or PurifiedDoubt or PurifiedRegret
                    or PurifiedBeckon or PurifiedBurn or PurifiedDazed or PurifiedInfection or PurifiedToxic or PurifiedWither:
                    await PurifiedVanillaEffects.OnTurnEndInHand(context, (PurifiedVanillaCard)card);
                    break;
                case PurifiedCurseOfTheBell or PurifiedInjury or PurifiedPoorSleep:
                    await PurifiedVanillaEffects.AfterDrawn(context, (PurifiedVanillaCard)card);
                    break;
                case PurifiedShame shame:
                    // 骄傲按指定规则结算一次消耗收益，并实际进入消耗堆，搬运不再多触发。
                    await PurifiedVanillaEffects.AfterExhausted(context, shame, true);
                    await PurificationMechanics.ExhaustWithoutPurifiedEffect(context, shame);
                    break;
                case PurifiedAscendersBane or PurifiedClumsy or PurifiedDebt or PurifiedFolly
                    or PurifiedGreed or PurifiedGuilty or PurifiedNormality or PurifiedWrithe
                    or PurifiedSoot or PurifiedVoid or PurifiedWound:
                    await PurifiedVanillaEffects.OnPurified(context, (PurifiedVanillaCard)card);
                    break;
            }
        }
    }
}
