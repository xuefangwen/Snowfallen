#nullable enable
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using SnowfallenMod.SnowfallenCode.Cards;
using SnowfallenMod.SnowfallenCode.Powers;

namespace SnowfallenMod.SnowfallenCode.Mechanics;

public static class YeAbilityMechanics
{
    public static IEnumerable<PowerModel> CleanseTargets(Creature creature)=>creature.Powers.Where(x=>x.TypeForCurrentAmount==MegaCrit.Sts2.Core.Entities.Powers.PowerType.Debuff);
    public static int Amount<T>(Player? p) where T:PowerModel=>(int)(p?.Creature.Powers.OfType<T>().FirstOrDefault()?.Amount??0);
    public static void Enchant<T>(CardModel card) where T:EnchantmentModel
    {
        card.ClearEnchantmentInternal();
        CardCmd.Enchant<T>(card,1);
    }
    public static async Task OnHarvest(PlayerChoiceContext ctx,Player p,CardModel source)
    {
        if(p.Creature.Powers.OfType<YeGrainPower>().FirstOrDefault() is {} grain)await grain.Harvest(ctx);
        if(Amount<YeRegrowPower>(p)>0 && YeVineMechanics.Units(p).Count<HarvestRules.VineSlots+Amount<YeVineCapacityPower>(p))
            await YeVineMechanics.Summon(ctx,p,source,8);
    }
    public static async Task TurnStart(PlayerChoiceContext ctx,Player p)
    {
        if(Amount<YeRenewPower>(p)>0)
            foreach(var v in YeVineMechanics.Units(p))
                foreach(var power in CleanseTargets(v.Creature).ToArray())
                    await PowerCmd.Remove(power);
        for(int i=0;i<Amount<YeSpringGrassPower>(p);i++)
        {
            var hand=HarvestMechanics.Hand(p);
            if(hand.Count==0)break;
            var source=hand[0];
            var chosen=await HarvestMechanics.Select(ctx,source,hand);
            if(chosen is not null)Enchant<YeSpringEnchantment>(chosen);
        }
    }
    public static async Task TurnEnd(PlayerChoiceContext ctx,Player p)
    {
        int max=Amount<YeSpringAwakenPower>(p);
        foreach(var plant in p.PlayerCombatState!.AllCards.OfType<YeMaturePlant>().ToArray())
        {
            if(plant.SpecialHarvestsUsed>=max)continue;
            plant.SpecialHarvestsUsed++;
            plant.StoredDamage+=(HarvestRules.TurnGrowth+Amount<YeGrainRainPower>(p))*plant.DamageMultiplier;
            await HarvestMechanics.RecordGlobal(ctx,p,plant);
            HarvestMechanics.Refresh(plant);
        }
        foreach(var tree in HarvestMechanics.Hand(p).OfType<YeWorldTree>().ToArray())
            await tree.Trigger(ctx);
        int hp=Amount<YeSpreadPower>(p);
        if(hp>0)foreach(var v in YeVineMechanics.Units(p))await CreatureCmd.GainMaxHp(v.Creature,hp);
    }
    public static async Task Fuse(PlayerChoiceContext ctx,YeAbilityCard source)
    {
        // Snapshot pile order before any exhaust command changes hook state.
        var materials=new[]{PileType.Hand,PileType.Draw,PileType.Discard,PileType.Play}
            .SelectMany(t=>t.GetPile(source.Owner).Cards).OfType<YePlantCard>().Distinct().ToArray();
        var tree=source.CombatState!.CreateCard<YeWorldTree>(source.Owner);
        Inherit(tree,materials);
        foreach(var c in materials)await CardCmd.Exhaust(ctx,c);
        await source.BecomeWorldTree(tree);
    }
    public static void Inherit(YeWorldTree tree,IReadOnlyList<YePlantCard> materials)
    {
        tree.StoredDamage=materials.Sum(c=>c.StoredDamage);
        tree.Payload=HarvestMechanics.Write(materials.SelectMany(c=>HarvestMechanics.Read(c.Payload)));
        tree.HarvestReplayCount=materials.Sum(c=>c.HarvestReplayCount);
        tree.HarvestReplayGrowth=materials.Sum(c=>c.HarvestReplayGrowth);
        tree.BaseReplayCount=materials.Sum(c=>c.BaseReplayCount);
        tree.DamageMultiplier=materials.Aggregate(1,(n,c)=>checked(n*c.DamageMultiplier));
        var first=materials.Select(c=>c.Enchantment).FirstOrDefault(e=>e is not null);
        if(first is not null)
            CardCmd.Enchant((EnchantmentModel)first.ClonePreservingMutability(),tree,first.Amount);
        var words=materials.SelectMany(c=>c.Keywords).Where(k=>k is not CardKeyword.Exhaust and not CardKeyword.Ethereal and not CardKeyword.Unplayable).Distinct().ToArray();
        if(words.Length>0)CardCmd.ApplyKeyword(tree,words);
    }
}
