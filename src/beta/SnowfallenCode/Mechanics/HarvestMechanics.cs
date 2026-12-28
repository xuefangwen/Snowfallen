#nullable enable
using System.Text.Json;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.ValueProps;
using SnowfallenMod.SnowfallenCode.Cards;
using SnowfallenMod.SnowfallenCode.Powers;

namespace SnowfallenMod.SnowfallenCode.Mechanics;

public record HarvestEffect(string Kind, decimal Value = 0);

public static class HarvestMechanics
{
    public static List<CardModel> Hand(Player p) => PileType.Hand.GetPile(p).Cards.ToList();
    public static List<HarvestEffect> Read(string data) => JsonSerializer.Deserialize<List<HarvestEffect>>(data) ?? [];
    public static string Write(IEnumerable<HarvestEffect> effects) => JsonSerializer.Serialize(effects);
    public static async Task<HarvestTrackerPower> Ensure(PlayerChoiceContext ctx, Player p, CardModel? source = null)
    {
        var existing = p.Creature.Powers.OfType<HarvestTrackerPower>().FirstOrDefault();
        return existing ?? (await PowerCmd.Apply<HarvestTrackerPower>(ctx, p.Creature, 1, p.Creature, source))!;
    }
    public static void Refresh(CardModel card)
    {
        SnowfallenMod.DongmingCode.Mechanics.MoonPhaseMechanics.RefreshCardVisuals(card);
    }
    public static async Task<CardModel?> Select(PlayerChoiceContext ctx, CardModel source, IEnumerable<CardModel> cards)
    {
        var choices = cards.Where(c => c.Owner == source.Owner && !c.HasBeenRemovedFromState).ToList();
        if (choices.Count == 0) return null;
        return (await CardSelectCmd.FromSimpleGrid(ctx, choices, source.Owner,
            new CardSelectorPrefs(new MegaCrit.Sts2.Core.Localization.LocString("cards","SNOWFALLENMOD-YE_HUI_LING_XUAN_PAI.selectionScreenPrompt"), 0, 1))).FirstOrDefault();
    }
    public static async Task<YeSprout> Generate(PlayerChoiceContext ctx, Player p, CardModel source,
        IEnumerable<HarvestEffect>? effects = null, bool unlimited = false)
    {
        await Ensure(ctx, p, source);
        var sprout = p.Creature.CombatState!.CreateCard<YeSprout>(p);
        sprout.UnlimitedHarvest = unlimited;
        var initial=effects?.ToArray()??[];
        sprout.Append(initial);
        if(initial.Any(e=>e.Kind=="DoubleSun")) sprout.EnergyCost.SetThisCombat(1);
        sprout.ApplyUnlimitedCostCap();
        var tracker = await Ensure(ctx,p,source);
        sprout.SyncKeywords(tracker.TotalHarvests);
        await CardPileCmd.AddGeneratedCardToCombat(sprout, PileType.Hand, p);
        return sprout;
    }
    public static async Task Harvest(PlayerChoiceContext ctx, CardModel source, IEnumerable<HarvestEffect> effects,
        bool unlimited = false)
    {
        if(MegaCrit.Sts2.Core.Combat.CombatManager.Instance.IsOverOrEnding || source.Owner.Creature.IsDead) return;
        var list = effects.ToList();
        var sprouts = Hand(source.Owner).OfType<YeSprout>()
            .Where(c => !c.HasBeenRemovedFromState).ToList();
        // 只有一张可收获的新芽时直接附加；多张时仍由玩家选择。
        var target = sprouts.Count == 1 ? sprouts[0] : await Select(ctx, source, sprouts);
        if (target is not YeSprout sprout)
        {
            // Cancelling a real selection must not silently create a second card.
            if (Hand(source.Owner).OfType<YeSprout>().Any()) return;
            await Generate(ctx, source.Owner, source, list, unlimited);
            await RecordGlobal(ctx,source.Owner,source);
            return;
        }
        sprout.UnlimitedHarvest |= unlimited;
        sprout.Append(list);
        await Count(ctx, sprout);
    }
    public static async Task Count(PlayerChoiceContext ctx, YeSprout sprout)
    {
        bool mature=sprout.CountHarvest();
        await RecordGlobal(ctx,sprout.Owner,sprout);
        if (mature) await Mature(ctx,sprout);
        else Refresh(sprout);
    }
    public static async Task RecordGlobal(PlayerChoiceContext ctx,Player player,CardModel source)
    {
        var tracker=await Ensure(ctx,player,source);
        tracker.TotalHarvests++;
        foreach(var card in player.PlayerCombatState!.AllCards.OfType<YePlantCard>())
            card.SyncKeywords(tracker.TotalHarvests);
        await YeAbilityMechanics.OnHarvest(ctx,player,source);
    }
    public static async Task Mature(PlayerChoiceContext ctx, YeSprout original,bool retain=false)
    {
        var mature = original.CombatState!.CreateCard<YeMaturePlant>(original.Owner);
        mature.HarvestReplayCount=original.HarvestReplayCount;
        mature.HarvestReplayGrowth=original.HarvestReplayGrowth;
        mature.DamageMultiplier=original.DamageMultiplier;
        mature.SunGrowth=false;
        mature.Payload = original.Payload;
        mature.HarvestCount = original.HarvestCount;
        mature.StoredDamage = original.StoredDamage;
        mature.EnergyCost.SetThisCombat(HarvestRules.MatureCost);
        var remainingKeywords=original.Keywords.Where(k=>k is not CardKeyword.Retain and not CardKeyword.Exhaust).ToArray();
        if(remainingKeywords.Length>0) CardCmd.ApplyKeyword(mature,remainingKeywords);
        if(retain) CardCmd.ApplyKeyword(mature,CardKeyword.Retain);
        if(original.Enchantment is {} enchantment)
            CardCmd.Enchant((EnchantmentModel)enchantment.ClonePreservingMutability(),mature,enchantment.Amount);
        await CardCmd.Transform(original,mature);
        var tracker=await Ensure(ctx,mature.Owner,mature);
        tracker.MatureCount++;tracker.RefreshFlowerCosts();
        var relic=SnowfallenMod.SnowfallenCode.Relics.FourSeasonsSeed.SelectMaturityRelic(mature.Owner.Relics);
        if(relic is not null) await relic.AfterPlantMatured(ctx);
    }
    public static async Task RevertToSprout(YeMaturePlant original)
    {
        var sprout=original.CombatState!.CreateCard<YeSprout>(original.Owner);
        sprout.StoredDamage=original.StoredDamage;
        sprout.Payload=original.Payload;
        sprout.HarvestReplayCount=original.HarvestReplayCount;
        sprout.HarvestReplayGrowth=original.HarvestReplayGrowth;
        sprout.BaseReplayCount=original.BaseReplayCount;
        sprout.DamageMultiplier=original.DamageMultiplier;
        if(original.Enchantment is {} enchantment)
            CardCmd.Enchant((EnchantmentModel)enchantment.ClonePreservingMutability(),sprout,enchantment.Amount);
        var keywords=original.Keywords.Except(sprout.Keywords).ToArray();
        if(keywords.Length>0) CardCmd.ApplyKeyword(sprout,keywords);
        await CardCmd.Transform(original,sprout);
        Refresh(sprout);
    }

    public static decimal PaperDamage(CardModel source, Creature? target, decimal damage) =>
        Hook.ModifyDamage(source.Owner.RunState, source.CombatState, target, source.Owner.Creature,
            damage, ValueProp.Move, source, null, ModifyDamageHookType.All, CardPreviewMode.None, out _);
}
