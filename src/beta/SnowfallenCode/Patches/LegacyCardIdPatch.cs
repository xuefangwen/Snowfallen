using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using SnowfallenMod.SnowfallenCode.Mechanics;

namespace SnowfallenMod.SnowfallenCode.Patches;

/// <summary>
/// Normalize only this mod's former CARD entries at the shared ID read boundary.
/// Native JSON, run history and progress IDs therefore resolve to the same canonical
/// model without duplicate registrations or edits to files in the user's save folder.
/// </summary>
[HarmonyPatch(typeof(ModelId), MethodType.Constructor, typeof(string), typeof(string))]
public static class LegacyCardIdPatch
{
    [HarmonyPrefix]
    public static void Prefix(string category, ref string entry)
    {
        if (category == "CARD") entry = CardIdNaming.CurrentEntry(entry);
    }
}
