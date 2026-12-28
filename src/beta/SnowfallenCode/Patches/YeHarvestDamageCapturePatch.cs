#nullable enable
using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using SnowfallenMod.SnowfallenCode.Powers;

namespace SnowfallenMod.SnowfallenCode.Patches;

[HarmonyPatch]
public static class YeHarvestDamageCapturePatch
{
    static MethodBase TargetMethod()=>typeof(CreatureCmd).GetMethods().Single(m=>m.Name=="Damage" &&
        m.GetParameters().Length==8 && m.GetParameters()[1].ParameterType==typeof(IEnumerable<DamageTargetData>));
    static void Prefix(IEnumerable<DamageTargetData>? targetData,decimal amount,ValueProp props,
        Creature? dealer,CardModel? cardSource,CardPlay? cardPlay,ModifyDamageHookType modifyDamageHookType)
    {
        if(cardSource?.Enchantment is YeSpringEnchantment spring && (spring.HasPlantDamage || spring.CommandDepth>0))return;
        if(cardSource?.Enchantment is not YeHarvestEnchantment harvest || !props.IsPoweredAttack() ||
            modifyDamageHookType!=ModifyDamageHookType.All || targetData is null) return;
        var targets=targetData.ToArray();
        if(targets.Length==0) return;
        // One value per hit, not one value per enemy in an AoE. Each multi-hit call contributes once.
        var target=targets.Length==1?targets[0].target:null;
        decimal paper=Hook.ModifyDamage(cardSource.Owner.RunState,cardSource.CombatState,target,dealer,amount,props,
            cardSource,cardPlay,modifyDamageHookType,CardPreviewMode.None,out _);
        harvest.RecordPaperDamage(paper);
    }
}
