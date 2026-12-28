using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Powers;
using SnowfallenMod.SnowfallenCode.Potions;
namespace SnowfallenMod.SnowfallenCode.Orange;
[Pool(typeof(OrangePotionPool))]
public abstract class OrangePotion:SnowfallenPotion
{public override PotionUsage Usage=>PotionUsage.CombatOnly;public override TargetType TargetType=>TargetType.Self;}
public sealed class OrangeFatePotion:OrangePotion
{
    public override PotionRarity Rarity=>PotionRarity.Common;
    protected override async Task OnUse(PlayerChoiceContext ctx,Creature target)
    {int f=await OrangeMechanics.Toss(ctx,Owner,null);if((f&1)!=0)await OrangeMechanics.Apply<VigorPower>(ctx,Owner.Creature,8,Owner);if((f&2)!=0)await OrangeMechanics.Apply<StretchPower>(ctx,Owner.Creature,8,Owner);}
}
public sealed class OrangeCoinPotion:OrangePotion
{
    public override PotionRarity Rarity=>PotionRarity.Uncommon;
    protected override async Task OnUse(PlayerChoiceContext ctx,Creature target)=>await OrangeMechanics.Coins(Owner,3);
}
public sealed class OrangeDamagePotion:OrangePotion
{
    public override PotionRarity Rarity=>PotionRarity.Rare;
    protected override async Task OnUse(PlayerChoiceContext ctx,Creature target)
    {var targets=Owner.Creature.CombatState!.HittableEnemies.ToArray();await OrangeMechanics.BleedMany(ctx,targets,5,Owner,null);foreach(var e in targets)await OrangeMechanics.Break(ctx,e,2,Owner,null);}
}
