#nullable enable
using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using SnowfallenMod.SnowfallenCode.Powers;

namespace SnowfallenMod.SnowfallenCode.Patches;

// AfterDamageReceived is skipped on lethal hits. Snapshot links before damage and
// inspect the actual results afterward, so lethal and non-attack damage also mirror.
[HarmonyPatch]
public static class YeParasiteDamagePatch
{
    public sealed record Link(Creature Vine,Creature Enemy,Creature Dealer);
    static MethodBase TargetMethod()=>typeof(CreatureCmd).GetMethods().Single(m=>m.Name=="Damage" &&
        m.GetParameters().Length==8 && m.GetParameters()[1].ParameterType==typeof(IEnumerable<DamageTargetData>));
    static void Prefix(IEnumerable<DamageTargetData>? targetData,out Link[] __state)
    {
        __state=targetData?.Select(d=>d.target).Where(c=>c.PetOwner is not null)
            .SelectMany(c=>c.Powers.OfType<YeParasiteLinkPower>().Select(p=>new {Vine=c,Power=p}))
            .Select(x=>new {x.Vine,Enemy=x.Vine.CombatState?.Enemies.FirstOrDefault(e=>e.CombatId.HasValue && unchecked((int)e.CombatId.Value)==x.Power.EnemyId)})
            .Where(x=>x.Enemy is not null).Select(x=>new Link(x.Vine,x.Enemy!,x.Vine.PetOwner!.Creature)).ToArray()??[];
    }
    static void Postfix(PlayerChoiceContext choiceContext,Link[] __state,ref Task<IEnumerable<DamageResult>> __result)
    {if(__state.Length>0)__result=Mirror(__result,choiceContext,__state);}
    static async Task<IEnumerable<DamageResult>> Mirror(Task<IEnumerable<DamageResult>> task,PlayerChoiceContext ctx,Link[] links)
    {
        var results=(await task).ToArray();
        foreach(var link in links)
        {
            int n=results.Where(r=>r.Receiver==link.Vine).Sum(r=>Math.Max(0,r.UnblockedDamage));
            if(n>0 && link.Enemy.IsAlive)
                await CreatureCmd.Damage(ctx,new[]{link.Enemy},n,ValueProp.Unpowered|ValueProp.Unblockable,link.Dealer,null,null);
        }
        return results;
    }
}
