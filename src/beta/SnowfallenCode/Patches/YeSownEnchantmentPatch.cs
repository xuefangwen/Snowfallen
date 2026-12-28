using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Enchantments;
using SnowfallenMod.SnowfallenCode.Cards;

namespace SnowfallenMod.SnowfallenCode.Patches;

// 播种仅为植物状态牌开放准入；世界树另允许继承材料的首个附魔。
[HarmonyPatch(typeof(EnchantmentModel),nameof(EnchantmentModel.CanEnchant))]
public static class YeSownEnchantmentPatch
{
    [HarmonyPrefix]
    public static bool Prefix(EnchantmentModel __instance,CardModel card,ref bool __result)
    {
        if(card is not YeWorldTree && (__instance is not Sown || card is not YePlantCard)) return true;
        // 保留原版已附魔/不可叠加限制，覆盖旧附魔由来源牌显式清除后完成。
        __result=card.Enchantment is null ||
            (__instance.IsStackable && card.Enchantment.GetType()==__instance.GetType());
        return false;
    }
}
