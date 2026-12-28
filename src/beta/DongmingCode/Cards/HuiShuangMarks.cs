#pragma warning disable STS001 // The upstream analyzer derives keys from class names and does not honor BaseLib CustomID.
// Explicit IDs are checked against cards.json by tools/validate_card_ids.py.
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using SnowfallenMod.DongmingCode.Powers;
using SnowfallenMod.SnowfallenCode.Extensions;
namespace SnowfallenMod.DongmingCode.Cards;

// 原 HuiShuang 模型更名为霜胄，保留旧ID；这张新回霜使用独立ID。
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-DONG_MING_HUI_SHUANG")]
public sealed class HuiShuangMarks() : DongmingCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    // 回霜保留雪花漩涡图，不再跟随已更名霜胄的旧模型取图。
    public override string PortraitPath => "hui_shuang.png".CardImagePath();
    public override string CustomPortraitPath => "hui_shuang.png".BigCardImagePath();
    public override string BetaPortraitPath => PortraitPath;
    protected override System.Collections.Generic.IEnumerable<DynamicVar> CanonicalVars =>
        [new PowerVar<HuiShuangMarksPower>(1m)];
    protected override Task OnPlay(PlayerChoiceContext c, CardPlay p) =>
        PowerCmd.Apply<HuiShuangMarksPower>(c, Owner.Creature, DynamicVars["HuiShuangMarksPower"].BaseValue, Owner.Creature, this);
    protected override void OnUpgrade() => DynamicVars["HuiShuangMarksPower"].UpgradeValueBy(1m);
}

#pragma warning restore STS001
