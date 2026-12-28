using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Enchantments;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using SnowfallenMod.DongmingCode.Cards;
using SnowfallenMod.DongmingCode.Powers;
using SnowfallenMod.DongmingCode.Relics;
using SnowfallenMod.SnowfallenCode.Powers;
namespace SnowfallenMod.DongmingCode.Mechanics;
public static class FlipUpgradeEffects
{
    public static async Task ApplyClever(PlayerChoiceContext context, CardModel source)
    {
        var owner = source.Owner.Creature;
        bool enhanced = FlipUpgradeMechanics.Enhanced(source) ||
            owner.Powers.OfType<CleverThoughtPower>().Any(power => power.Amount >= 2);
        if (enhanced || owner.Powers.OfType<CleverThoughtPlusPower>().Any())
        {
            await PromoteCleverThought(context, owner, source);
            return;
        }
        if (!owner.Powers.OfType<CleverThoughtPower>().Any())
            await PowerCmd.Apply<CleverThoughtPower>(context, owner, 1m, owner, source);
    }

    internal static async Task PromoteCleverThought(
        PlayerChoiceContext context, Creature owner, CardModel source = null)
    {
        // 高档位替代低档位；重复获得不叠加，旧版Amount=2的巧思也迁移到独立升级效果。
        foreach (var normal in owner.Powers.OfType<CleverThoughtPower>().ToList())
            await PowerCmd.Remove(normal);
        if (!owner.Powers.OfType<CleverThoughtPlusPower>().Any())
            await PowerCmd.Apply<CleverThoughtPlusPower>(context, owner, 1m, owner, source);
    }

    public static async Task ClearDebuffs(PlayerChoiceContext context, CardModel source)
    {
        foreach (var power in source.Owner.Creature.Powers.Where(p => p.TypeForCurrentAmount == PowerType.Debuff).ToList()) await PowerCmd.Remove(power);
    }
    public static async Task HealWither(PlayerChoiceContext context, PurifiedWither card)
    {
        decimal missing = Math.Max(0, card.Owner.Creature.MaxHp-card.Owner.Creature.CurrentHp);
        decimal overflow = Math.Max(0, card.HealingAmount-missing);
        await CreatureCmd.Heal(card.Owner.Creature, card.HealingAmount);
        if (!FlipUpgradeMechanics.Enhanced(card)) return;
        if (card.RottenWoodEthereal) await PowerCmd.Apply<VitalityPower>(context,card.Owner.Creature,2m,card.Owner.Creature,card);
        else if (overflow>=2) await CreatureCmd.GainBlock(card.Owner.Creature, Math.Floor(overflow/2), ValueProp.Unpowered, null);
    }
    public static List<int> AdvanceUpgradeTimers(PurifiedPoorSleep card)
    {
        List<int> due=[];
        for(int i=card.UpgradeTimers.Count-1;i>=0;i--)
        {
            int timer=card.UpgradeTimers[i]-100;
            if(timer<100){due.Add(timer);card.UpgradeTimers.RemoveAt(i);} else card.UpgradeTimers[i]=timer;
        }
        return due;
    }
    public static void EnchantGoodLuck(CardModel card)
    {
        (EnchantmentModel Model,int Amount)[] choices=[
            (ModelDb.Enchantment<Adroit>(),3),(ModelDb.Enchantment<Momentum>(),3),
            (ModelDb.Enchantment<Glam>(),1),(ModelDb.Enchantment<Inky>(),1),
            (ModelDb.Enchantment<Sown>(),1),(ModelDb.Enchantment<Instinct>(),1),
            (ModelDb.Enchantment<Vigorous>(),5),(ModelDb.Enchantment<Swift>(),2),(ModelDb.Enchantment<Sharp>(),3)];
        var valid=choices.Where(x=>x.Model.CanEnchant(card)).ToList();
        if(valid.Count==0)return;
        var selected=card.Owner.RunState.Rng.CombatCardGeneration.NextItem(valid);
        // 附魔命令会修改实例，不能把 ModelDb 中的共享模板传进去。
        CardCmd.Enchant(selected.Model.ToMutable(),card,selected.Amount);
    }
    public static async Task<bool> ConvertSadness(PlayerChoiceContext context, CardModel card)
    {
        bool upgraded=card.IsUpgraded||card.Owner.Relics.Any(r=>r is ShadowMoonNecklace);
        return await ConvertSadness(context, card, upgraded ? 2 : 1);
    }
    internal static async Task<bool> ConvertSadness(PlayerChoiceContext context, CardModel card, int joyCount)
    {
        return (await ConvertSadnessWithResults(context, card, joyCount)).Count > 0;
    }
    internal static async Task<IReadOnlyList<CardModel>> ConvertSadnessWithResults(
        PlayerChoiceContext context, CardModel card, int joyCount)
    {
        var canonical=ModelDb.AllCards.FirstOrDefault(c=>c.GetType().Name=="Joy");
        if(canonical is null)return Array.Empty<CardModel>();
        if(!await PurificationMechanics.RemoveForTransformation(card))return Array.Empty<CardModel>();
        List<CardModel> results = [];
        for(int i=0;i<joyCount;i++)
        {
            var joy=((CombatState)card.Owner.Creature.CombatState).CreateCard(canonical,card.Owner);
            results.Add(joy);
            await CardPileCmd.AddGeneratedCardToCombat(joy,PileType.Hand,card.Owner,CardPilePosition.Bottom);
        }
        return results;
    }
}
