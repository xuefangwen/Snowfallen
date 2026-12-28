#pragma warning disable STS001
#pragma warning disable STS004 // Deliberately excluded from every card pool.
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using SnowfallenMod.SnowfallenCode.Extensions;

namespace SnowfallenMod.SnowfallenCode.Cards;

// Registered models for card-index previews only. No Pool attribute, no auto-add,
// no reward/generation eligibility. MorningDew continues using its own DayPhase.
public abstract class YePhasePreview(bool noon) : CustomCardModel(
    noon?1:2,CardType.Skill,CardRarity.Token,TargetType.Self,showInCardLibrary:false,autoAdd:false)
{
    public override bool CanBeGeneratedInCombat=>false;
    public override bool CanBeGeneratedByModifiers=>false;
    protected override bool IsPlayable=>false;
    public override string PortraitPath=>"card.png".CardImagePath();
    public override string CustomPortraitPath=>PortraitPath;
    protected override IEnumerable<DynamicVar> CanonicalVars=>[new BlockVar(noon?0:8,MegaCrit.Sts2.Core.ValueProps.ValueProp.Move)];
    protected override void AddExtraArgsToDescription(LocString description)
    {
        base.AddExtraArgsToDescription(description);
        description.Add("Plating",IsUpgraded?5:4);
    }
    protected override void OnUpgrade() { }
    protected override Task OnPlay(PlayerChoiceContext context,CardPlay play)=>Task.CompletedTask;
}
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_WU_RI")]
public sealed class YeNoonPreview():YePhasePreview(true);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_WAN_FENG")]
public sealed class YeEveningPreview():YePhasePreview(false);

// Supply presentation metadata without enrolling either model in a pool.
[HarmonyLib.HarmonyPatch(typeof(MegaCrit.Sts2.Core.Models.CardModel),"get_Pool")]
public static class YePhasePreviewPoolPatch
{
    static bool Prefix(MegaCrit.Sts2.Core.Models.CardModel __instance,ref MegaCrit.Sts2.Core.Models.CardPoolModel __result)
    {
        if(__instance is not YePhasePreview)return true;
        __result=MegaCrit.Sts2.Core.Models.ModelDb.CardPool<SnowfallenMod.SnowfallenCode.CardPools.YeHuiLingCardPool>();
        return false;
    }
}
