#nullable enable
using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.ValueProps;
using SnowfallenMod.SnowfallenCode.Mechanics;

namespace SnowfallenMod.SnowfallenCode.Patches;

// Resolve the owner normally, then mirror post-defense damage to every vine.
// Scoped async state prevents recursive interception; it is never serialized.
[HarmonyPatch]
public static class YeVineDamagePatch
{
    private static readonly AsyncLocal<bool> Resolving=new();
    internal static readonly AsyncLocal<Creature?> SettlingParasite=new();
    static MethodBase TargetMethod()=>typeof(CreatureCmd).GetMethods().Single(m=>m.Name=="Damage" &&
        m.GetParameters().Length==8 && m.GetParameters()[1].ParameterType==typeof(IEnumerable<DamageTargetData>));
    static bool Prefix(PlayerChoiceContext choiceContext,IEnumerable<DamageTargetData>? targetData,decimal amount,
        ValueProp props,Creature? dealer,CardModel? cardSource,CardPlay? cardPlay,ModifyDamageHookType modifyDamageHookType,
        ref Task<IEnumerable<DamageResult>> __result)
    {
        if(Resolving.Value || targetData is null || !props.IsPoweredAttack()) return true;
        var targets=targetData.ToArray();
        if(!targets.Any(t=>t.target.Player is {} p && YeVineMechanics.Units(p).Count>0)) return true;
        __result=Resolve(choiceContext,targets,amount,props,dealer,cardSource,cardPlay,modifyDamageHookType);
        return false;
    }
    private static async Task<IEnumerable<DamageResult>> Resolve(PlayerChoiceContext ctx,DamageTargetData[] targets,
        decimal raw,ValueProp props,Creature? dealer,CardModel? source,CardPlay? play,ModifyDamageHookType hookType)
    {
        bool previous=Resolving.Value; Resolving.Value=true;
        List<DamageResult> results=[];
        try
        {
            foreach(var data in targets)
            {
                var player=data.target.Player;
                var vines=player is null?[]:YeVineMechanics.Units(player).Where(v=>!v.IsParasite).ToList();
                var parasite=player is null?null:YeVineMechanics.Units(player)
                    .FirstOrDefault(v=>v.IsParasite && v.Creature.Powers.OfType<DieForYouPower>().Any());
                decimal amount=raw;
                var ownerHookType=hookType;
                if(parasite is not null)
                {
                    var combat=data.target.CombatState;
                    var run=player!.RunState;
                    amount=Hook.ModifyDamage(run,combat,data.target,dealer,raw,props,source,play,
                        hookType,CardPreviewMode.None,out var modifiers);
                    await Hook.AfterModifyingDamageAmount(run,combat,source,modifiers);
                    var priorParasite=SettlingParasite.Value;
                    SettlingParasite.Value=parasite.Creature;
                    DamageResult[] redirected;
                    try
                    {
                        redirected=(await CreatureCmd.Damage(ctx,new[]{parasite.Creature},amount,
                            props,dealer,source,play,ModifyDamageHookType.Cap)).ToArray();
                    }
                    finally {SettlingParasite.Value=priorParasite;}
                    results.AddRange(redirected);
                    amount=redirected.Where(r=>r.Receiver==parasite.Creature).Sum(r=>r.OverkillDamage);
                    if(amount<=0) continue;
                    ownerHookType=ModifyDamageHookType.None;
                }
                // Let the native command consume the owner's block, Frost and other
                // HP-loss defenses once. Keep the original result for hooks/history.
                var ownerResults=(await CreatureCmd.Damage(ctx,new[]{data},amount,props,
                    dealer,source,play,ownerHookType)).ToArray();
                results.AddRange(ownerResults);
                int remaining=ownerResults.Where(r=>r.Receiver==data.target)
                    .Sum(r=>Math.Max(0,r.UnblockedDamage+r.OverkillDamage));
                if(remaining<=0) continue;
                // Every existing vine receives the same remainder independently.
                // Cap avoids repeating attacker multipliers; native block/Frost and
                // damage caps still run on each vine. No Unblockable is introduced.
                foreach(var vine in vines)
                {
                    if(vine.Creature.IsDead) continue;
                    results.AddRange(await CreatureCmd.Damage(ctx,new[]{vine.Creature},remaining,
                        props,dealer,source,play,ModifyDamageHookType.Cap));
                }
            }
        }
        finally {Resolving.Value=previous;}
        return results;
    }
}

[HarmonyPatch(typeof(DieForYouPower),nameof(DieForYouPower.ModifyUnblockedDamageTarget))]
public static class YeParasiteNativeRedirectPatch
{
    static bool Prefix(DieForYouPower __instance,Creature target,ref Creature __result)
    {
        if(__instance.Owner.Monster is not YeVineUnit {IsParasite:true})return true;
        __result=target;
        return false;
    }
}

[HarmonyPatch(typeof(Creature),nameof(Creature.DamageBlockInternal))]
public static class YeParasiteBlockPatch
{
    static bool Prefix(Creature __instance,decimal amount,ValueProp props,bool dryRun,ref decimal __result)
    {
        var parasite=YeVineDamagePatch.SettlingParasite.Value;
        if(dryRun || amount<=0 || parasite?.PetOwner?.Creature!=__instance)return true;
        __result=parasite.DamageBlockInternal(amount,props);
        return false;
    }
}

[HarmonyPatch(typeof(DieForYouPower),nameof(DieForYouPower.ShouldCreatureBeRemovedFromCombatAfterDeath))]
public static class YeParasiteNativeRemovalPatch
{
    static void Postfix(DieForYouPower __instance,Creature creature,ref bool __result)
    {
        if(creature==__instance.Owner && creature.Monster is YeVineUnit {IsParasite:true})__result=true;
    }
}
