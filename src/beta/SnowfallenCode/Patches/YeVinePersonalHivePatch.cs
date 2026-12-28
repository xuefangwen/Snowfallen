#nullable enable
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models.Powers;
using SnowfallenMod.SnowfallenCode.Mechanics;

namespace SnowfallenMod.SnowfallenCode.Patches;

// 原版蜂群只认识奥斯提。仅在受击反应内部解析藤蔓的所属玩家，
// 保留之前的藤蔓力量/虚弱/伤害结算，以及原版发牌、随机插入与同步流程。
[HarmonyPatch(typeof(PersonalHivePower),nameof(PersonalHivePower.AfterDamageReceived))]
public static class YeVinePersonalHivePatch
{
    [HarmonyPrefix]
    public static bool Prefix(ref Creature? dealer)
    {
        if(dealer?.Monster is not YeVineUnit) return true;
        var owner=dealer.PetOwner;
        // 不使用本地玩家、队伍首位或全局当前玩家；联机各端按同一藤蔓归属处理。
        if(owner?.Creature is null) return false;
        dealer=owner.Creature;
        return true;
    }
}
