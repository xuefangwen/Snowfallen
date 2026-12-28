#nullable enable
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using SnowfallenMod.SnowfallenCode.Powers;

namespace SnowfallenMod.SnowfallenCode.Patches;

// Capture planned hit count once, before lethal hits can cancel the rest of a
// multi-hit command. Raw damage commands keep the existing per-call capture.
[HarmonyPatch(typeof(Hook),nameof(Hook.ModifyAttackHitCount))]
public static class YeSpringDamagePatch
{
    static void Postfix(AttackCommand attackCommand,decimal __result)
    {
        if(attackCommand.ModelSource is not CardModel card || card.Enchantment is not YeSpringEnchantment spring || spring.HasPlantDamage)return;
        var targets=((IReadOnlyList<Creature>)AccessTools.Method(typeof(AttackCommand),"GetPossibleTargets").Invoke(attackCommand,null)!).ToArray();
        var target=targets.Length==1?targets[0]:null;
        decimal raw=AccessTools.Field(typeof(AttackCommand),"_calculatedDamageVar").GetValue(attackCommand) is CalculatedDamageVar calculated
            ?calculated.Calculate(target):(decimal)AccessTools.Field(typeof(AttackCommand),"_damagePerHit").GetValue(attackCommand)!;
        decimal paper=Hook.ModifyDamage(card.Owner.RunState,card.CombatState,target,attackCommand.Attacker,raw,
            attackCommand.DamageProps,card,attackCommand.CardPlay,ModifyDamageHookType.All,CardPreviewMode.None,out _);
        spring.RecordPaperDamage(Math.Max(0,Math.Floor(paper))*Math.Max(0,Math.Ceiling(__result)));
    }
}
[HarmonyPatch(typeof(AttackCommand),"ExecuteInternal")]
public static class YeSpringCommandScopePatch
{
    static void Prefix(AttackCommand __instance,out YeSpringEnchantment? __state)
    {
        __state=(__instance.ModelSource as CardModel)?.Enchantment as YeSpringEnchantment;
        if(__state is not null)__state.CommandDepth++;
    }
    static void Postfix(YeSpringEnchantment? __state,ref Task __result)
    {if(__state is not null)__result=Finish(__result,__state);}
    static async Task Finish(Task task,YeSpringEnchantment spring)
    {try{await task;}finally{spring.CommandDepth--;}}
}
