using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.ValueProps;
using SnowfallenMod.DongmingCode.Cards;
namespace SnowfallenMod.DongmingCode.Mechanics;

public static class NovemberMechanics
{
    public static List<CardModel> StatusCandidates() => ZhiyuanStatusPool.GetCandidates();

    public static async Task FillHandWithStatuses(PlayerChoiceContext context, CardModel source,
        CardPlay play, decimal damage, decimal block)
    {
        var owner = source.Owner;
        var candidates = StatusCandidates();
        var combat = (CombatState)owner.Creature.CombatState;
        // 以实际进入手牌为准；生成被拦截、战斗结束时不能无限循环。
        while (PileType.Hand.GetPile(owner).Cards.Count < CardPile.MaxCardsInHand &&
               candidates.Count > 0 && !CombatManager.Instance.IsOverOrEnding && owner.Creature.IsAlive)
        {
            int before = PileType.Hand.GetPile(owner).Cards.Count;
            var card = combat.CreateCard(owner.RunState.Rng.CombatCardGeneration.NextItem(candidates), owner);
            await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Hand, owner, CardPilePosition.Bottom);
            if (card.Pile?.Type != PileType.Hand || PileType.Hand.GetPile(owner).Cards.Count <= before) break;
            await DamageCmd.Attack(damage).FromCard(source, play).TargetingAllOpponents(combat).Execute(context);
            await CreatureCmd.GainBlock(owner.Creature, block, ValueProp.Move, play);
        }
    }

    public static async Task CreateSadness(Player owner)
    {
        if (CombatManager.Instance.IsOverOrEnding || !owner.Creature.IsAlive || owner.Creature.CombatState is not CombatState combat) return;
        var card = combat.CreateCard<Sadness>(owner);
        await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Hand, owner, CardPilePosition.Bottom);
    }

    public static async Task CreateTarot(Player owner, bool upgraded)
    {
        if (CombatManager.Instance.IsOverOrEnding || !owner.Creature.IsAlive || owner.Creature.CombatState is not CombatState combat) return;
        var canonical = owner.RunState.Rng.CombatCardGeneration.NextItem(TarotCards.All);
        var card = combat.CreateCard(canonical, owner);
        if (upgraded) CardCmd.Upgrade(card);
        await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Hand, owner, CardPilePosition.Bottom);
    }

    public static async Task ChooseTarot(PlayerChoiceContext context, Player owner, bool upgraded)
    {
        if (CombatManager.Instance.IsOverOrEnding || !owner.Creature.IsAlive || owner.Creature.CombatState is not CombatState combat) return;
        var candidates = TarotCards.All.ToList();
        List<CardModel> options = [];
        for (int i = 0; i < 3 && candidates.Count > 0; i++)
        {
            var canonical = owner.RunState.Rng.CombatCardGeneration.NextItem(candidates);
            candidates.Remove(canonical);
            var card = combat.CreateCard(canonical, owner);
            if (upgraded) CardCmd.Upgrade(card);
            options.Add(card);
        }
        if (options.Count == 0) return;
        var selected = (await CardSelectCmd.FromSimpleGrid(context, options, owner,
            new CardSelectorPrefs(new LocString("cards", "SNOWFALLENMOD-DONG_MING_YU_BU.selectionScreenPrompt"), 1, 1)
            { Cancelable = false, RequireManualConfirmation = false })).Single();
        if (!CombatManager.Instance.IsOverOrEnding && owner.Creature.IsAlive)
            await CardPileCmd.AddGeneratedCardToCombat(selected, PileType.Hand, owner, CardPilePosition.Bottom);
    }

    public static List<CardModel> PurifiedStatuses() =>
    [
        ModelDb.Card<PurifiedBeckon>(), ModelDb.Card<PurifiedBurn>(), ModelDb.Card<PurifiedDazed>(),
        ModelDb.Card<PurifiedDebris>(), ModelDb.Card<PurifiedInfection>(),
        ModelDb.Card<PurifiedSlimed>(), ModelDb.Card<PurifiedSoot>(), ModelDb.Card<PurifiedToxic>(),
        ModelDb.Card<PurifiedVoid>(), ModelDb.Card<PurifiedWound>(), ModelDb.Card<PurifiedWither>()
    ];

    public static async Task CreatePurifiedStatus(PlayerChoiceContext context, Player owner, bool choose)
    {
        if (CombatManager.Instance.IsOverOrEnding || !owner.Creature.IsAlive || owner.Creature.CombatState is not CombatState combat) return;
        var candidates = PurifiedStatuses();
        List<CardModel> options = [];
        for (int i = 0; i < (choose ? 3 : 1); i++)
        {
            var canonical = owner.RunState.Rng.CombatCardGeneration.NextItem(candidates);
            candidates.Remove(canonical);
            options.Add(combat.CreateCard(canonical, owner));
        }
        var selected = choose
            ? (await CardSelectCmd.FromSimpleGrid(context, options, owner,
                new CardSelectorPrefs(new LocString("cards", "SNOWFALLENMOD-DONG_MING_NING_YUE.selectionScreenPrompt"), 1, 1)
                { Cancelable = false, RequireManualConfirmation = false })).Single()
            : options[0];
        if (!CombatManager.Instance.IsOverOrEnding && owner.Creature.IsAlive)
        {
            await CardPileCmd.AddGeneratedCardToCombat(selected, PileType.Hand, owner, CardPilePosition.Bottom);
            if (selected.Pile?.Type == PileType.Hand && selected is PurifiedVanillaCard status)
                await NingYueMechanics.TriggerOnce(context, status);
        }
    }
}
