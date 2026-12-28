#pragma warning disable STS001 // The upstream analyzer derives keys from class names and does not honor BaseLib CustomID.
// Explicit IDs are checked against cards.json by tools/validate_card_ids.py.
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using SnowfallenMod.DongmingCode.Enchantments;
using SnowfallenMod.DongmingCode.Mechanics;
using SnowfallenMod.DongmingCode.Powers;
using SnowfallenMod.SnowfallenCode.Powers;
using SnowfallenMod.SnowfallenCode.Extensions;

namespace SnowfallenMod.DongmingCode.Cards;

[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-DONG_MING_ZHOU_FAN")]
public class YuJianPowerCard() : DongmingCard(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<ZhouFanPower>(5m)];
    protected override Task OnPlay(PlayerChoiceContext c, CardPlay p) => PowerCmd.Apply<ZhouFanPower>(c, Owner.Creature, 5m, Owner.Creature, this);
    protected override void OnUpgrade() => AddKeyword(CardKeyword.Innate);

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<ZhouFanPower>()];
}

[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-DONG_MING_YONG_HENG_YUE_YAN")]
public class YongHengYueYan() : DongmingCard(1, CardType.Power, CardRarity.Ancient, TargetType.Self)
{
    public override HashSet<CardKeyword> CanonicalKeywords => [CardKeyword.Innate];
    protected override Task OnPlay(PlayerChoiceContext c, CardPlay p) => PowerCmd.Apply<YongHengYueYanPower>(c, Owner.Creature, 1m, Owner.Creature, this);
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-DONG_MING_E_NIAN")]
public class ENian() : DongmingCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new PowerVar<CursePower>(3m)];
    protected override Task OnPlay(PlayerChoiceContext c, CardPlay p) =>
        PowerCmd.Apply<ENianPower>(
            c,
            Owner.Creature,
            DynamicVars["CursePower"].BaseValue,
            Owner.Creature,
            this);
    protected override void OnUpgrade() =>
        DynamicVars["CursePower"].UpgradeValueBy(1m);
}

[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-DONG_MING_HUANG_ZAI_BIAN")]
public class HuangZaiBian() : DongmingCard(3, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new IntVar("DoomPercent", 50m)];
    protected override async Task OnPlay(PlayerChoiceContext c, CardPlay p)
    {
        HuangZaiBianPower existing = Owner.Creature.Powers
            .OfType<HuangZaiBianPower>()
            .FirstOrDefault();
        if (existing is not null)
        {
            decimal amount = Math.Floor(
                Owner.Creature.MaxHp * 50m / 100m);
            await PowerCmd.Apply<DoomPower>(c, Owner.Creature, amount, Owner.Creature, this);
            existing.QueueInstance(IsUpgraded);
            return;
        }

        if (IsUpgraded)
        {
            await PowerCmd.Apply<HuangZaiBianUpgradedPower>(
                c, Owner.Creature, 1m, Owner.Creature, this);
        }
        else
        {
            await PowerCmd.Apply<HuangZaiBianPower>(
                c, Owner.Creature, 1m, Owner.Creature, this);
        }

        // The first Doom stack is gained immediately when the card is played;
        // the power then supplies the second stack on the next turn and enters
        // Huang Disaster Form on the third turn.
        decimal initialDoom = Math.Floor(
            Owner.Creature.MaxHp * 50m / 100m);
        await PowerCmd.Apply<DoomPower>(
            c, Owner.Creature, initialDoom, Owner.Creature, this);
        Owner.Creature.Powers.OfType<HuangZaiBianPower>().FirstOrDefault()?.QueueInstance(IsUpgraded);
    }
    protected override void OnUpgrade() => AddKeyword(CardKeyword.Retain);

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<EJieCounterPower>(),
         HoverTipFactory.FromPower<HuangZaiBianPower>()];
}

[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-DONG_MING_SHUANG_ZHOU")]
public class HuiShuang() : DongmingCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    // 保留旧模型ID，霜胄显式使用原霜胄卡图。
    public override string PortraitPath => "shuang_zhou.png".CardImagePath();
    public override string CustomPortraitPath => "shuang_zhou.png".BigCardImagePath();
    public override string BetaPortraitPath => PortraitPath;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<HuiShuangPower>(3m)];
    protected override Task OnPlay(PlayerChoiceContext c, CardPlay p) => PowerCmd.Apply<HuiShuangPower>(c, Owner.Creature, DynamicVars["HuiShuangPower"].BaseValue, Owner.Creature, this);
    protected override void OnUpgrade() => DynamicVars["HuiShuangPower"].UpgradeValueBy(1m);

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<FrostPower>()];
}

[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-DONG_MING_NING_YUE")]
public class NingYue() : DongmingCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override void AddExtraArgsToDescription(MegaCrit.Sts2.Core.Localization.LocString description)
    {
        base.AddExtraArgsToDescription(description);
        description.Add("StatusReward", new MegaCrit.Sts2.Core.Localization.LocString("cards",
            Id.Entry + (IsUpgraded ? ".reward.upgraded" : ".reward.base")).GetFormattedText());
    }
    protected override Task OnPlay(PlayerChoiceContext c, CardPlay p) => IsUpgraded
        ? PowerCmd.Apply<NingYueStatusUpgradedPower>(c, Owner.Creature, 1m, Owner.Creature, this)
        : PowerCmd.Apply<NingYueStatusPower>(c, Owner.Creature, 1m, Owner.Creature, this);
}

[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-DONG_MING_CAN_XING")]
public class CanXing() : DongmingCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new PowerVar<CanXingPower>(1m)];
    protected override Task OnPlay(PlayerChoiceContext c, CardPlay p) => PowerCmd.Apply<CanXingPower>(c, Owner.Creature, DynamicVars["CanXingPower"].BaseValue, Owner.Creature, this);
    protected override void OnUpgrade() => DynamicVars["CanXingPower"].UpgradeValueBy(1m);
}

[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-DONG_MING_YUAN_SHA")]
public class YuanSha() : DongmingCard(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override Task OnPlay(PlayerChoiceContext c, CardPlay p) => PowerCmd.Apply<YuanShaPower>(c, Owner.Creature, 1m, Owner.Creature, this);
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-DONG_MING_YU_HEN")]
public class YuHen() : DongmingCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new PowerVar<YuHenPower>(3m)];
    protected override Task OnPlay(PlayerChoiceContext c, CardPlay p) => PowerCmd.Apply<YuHenPower>(c, Owner.Creature, DynamicVars["YuHenPower"].BaseValue, Owner.Creature, this);
    protected override void OnUpgrade() => DynamicVars["YuHenPower"].UpgradeValueBy(1m);

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<CursePower>()];
}

[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-DONG_MING_YU_XIA")]
public class HuoShaoYun() : DongmingCard(3, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override Task OnPlay(PlayerChoiceContext c, CardPlay p) => PowerCmd.Apply<HuoShaoYunPower>(c, Owner.Creature, IsUpgraded ? 1m : 1m, Owner.Creature, this);
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromPower<CursePower>(),
        HoverTipFactory.FromPower<OverCloudPower>()
    ];
}

[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-DONG_MING_SHI_YUE")]
public class ShiYue() : DongmingCard(2, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override Task OnPlay(PlayerChoiceContext c, CardPlay p) => PowerCmd.Apply<ShiYuePower>(c, Owner.Creature, 1m, Owner.Creature, this);
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-DONG_MING_SUO_SUI")]
public class SuoSui() : DongmingCard(0, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    public override int CanonicalMoonlightCost => 1;
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new PowerVar<XuShiYinPower>(1m), new IntVar("DoomReduction", 8m)];
    protected override async Task OnPlay(PlayerChoiceContext c, CardPlay p)
    {
        Wound wound = ((MegaCrit.Sts2.Core.Combat.CombatState)CombatState)
            .CreateCard<Wound>(Owner);
        await CardPileCmd.AddGeneratedCardToCombat(
            wound,
            PileType.Hand,
            Owner,
            CardPilePosition.Bottom);
        await DongmingAttackMechanics.ReduceDoom(
            c,
            Owner,
            DynamicVars["DoomReduction"].BaseValue,
            this);
        await PowerCmd.Apply<XuShiYinPower>(
            c,
            Owner.Creature,
            DynamicVars["XuShiYinPower"].BaseValue,
            Owner.Creature,
            this);
        await DongmingSkillMechanics.SelectAndToggleWithCurrentMarks(
            c,
            Owner,
            this,
            consumeMark: true);
    }
    protected override void OnUpgrade()
    {
        DynamicVars["DoomReduction"].UpgradeValueBy(4m);
        DynamicVars["XuShiYinPower"].UpgradeValueBy(1m);
    }
}

[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-DONG_MING_SHUANG_FENG")]
public class ShuangFeng() : DongmingCard(1, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    public override int CanonicalMoonlightCost => 1;
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new PowerVar<ShuangFengPower>(2m)];
    protected override Task OnPlay(PlayerChoiceContext c, CardPlay p) => PowerCmd.Apply<ShuangFengPower>(c, Owner.Creature, DynamicVars["ShuangFengPower"].BaseValue, Owner.Creature, this);
    protected override void OnUpgrade() => DynamicVars["ShuangFengPower"].UpgradeValueBy(1m);

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<NingHuaPower>()];
}

[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-DONG_MING_SHUANG_ZHOU_JIU_BAN")]
public class ShuangZhou() : DongmingCard(1, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    public override bool CanBeGeneratedInCombat => false;
    public override bool CanBeGeneratedByModifiers => false;
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new PowerVar<ShuangZhouArmorPower>(1m)];
    protected override Task OnPlay(PlayerChoiceContext c, CardPlay p) => PowerCmd.Apply<ShuangZhouArmorPower>(c, Owner.Creature, DynamicVars["ShuangZhouArmorPower"].BaseValue, Owner.Creature, this);
    protected override void OnUpgrade() => DynamicVars["ShuangZhouArmorPower"].UpgradeValueBy(1m);

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<ShuangZhouArmorPower>()];
}

[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-DONG_MING_HUI_QI")]
public class HuiQi() : DongmingCard(1, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    public override CardMultiplayerConstraint MultiplayerConstraint =>
        CardMultiplayerConstraint.MultiplayerOnly;
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new EnergyVar(2), new CardsVar(2), new HealVar(5m)];
    protected override Task OnPlay(PlayerChoiceContext c, CardPlay p) =>
        DynamicVars.Energy.BaseValue >= 3m
        ? PowerCmd.Apply<HuiQiUpgradedPower>(c, Owner.Creature, 1m, Owner.Creature, this)
        : PowerCmd.Apply<HuiQiPower>(c, Owner.Creature, 1m, Owner.Creature, this);
    protected override void OnUpgrade()
    {
        DynamicVars.Energy.UpgradeValueBy(1m);
        DynamicVars.Cards.UpgradeValueBy(1m);
        DynamicVars.Heal.UpgradeValueBy(3m);
    }
}

[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-DONG_MING_ZHI_YUAN")]
public class ZhouFu() : DongmingCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override int CanonicalMoonlightCost => 1;
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new PowerVar<XuShiYinPower>(1m)];
    protected override async Task OnPlay(PlayerChoiceContext c, CardPlay p)
    {
        List<CardModel> candidates = ZhiyuanStatusPool.GetCandidates();
        MegaCrit.Sts2.Core.Combat.CombatState combat =
            (MegaCrit.Sts2.Core.Combat.CombatState)CombatState;
        List<CardModel> options = [];
        for (int index = 0; index < Math.Min(3, candidates.Count); index++)
        {
            int choice = Owner.RunState.Rng.CombatCardGeneration
                .NextInt(candidates.Count);
            options.Add(combat.CreateCard(candidates[choice], Owner));
            candidates.RemoveAt(choice);
        }
        if (options.Count > 0)
        {
            CardModel selected = (await CardSelectCmd.FromSimpleGrid(
                c,
                options,
                Owner,
                new CardSelectorPrefs(SelectionScreenPrompt, 1, 1)
                {
                    Cancelable = false,
                    RequireManualConfirmation = true
                })).First();
            await CardPileCmd.AddGeneratedCardToCombat(
                selected,
                PileType.Hand,
                Owner,
                CardPilePosition.Bottom);
        }
        await PowerCmd.Apply<XuShiYinPower>(
            c,
            Owner.Creature,
            DynamicVars["XuShiYinPower"].BaseValue,
            Owner.Creature,
            this);
        await DongmingSkillMechanics.SelectAndToggleWithCurrentMarks(
            c,
            Owner,
            this,
            consumeMark: true);
    }
    protected override void OnUpgrade() =>
        DynamicVars["XuShiYinPower"].UpgradeValueBy(1m);
}

[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-DONG_MING_XU_RUI")]
public class XuRui() : DongmingCard(2, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new PowerVar<XuRuiPower>(4m)];
    protected override Task OnPlay(PlayerChoiceContext c, CardPlay p) => PowerCmd.Apply<XuRuiPower>(c, Owner.Creature, DynamicVars["XuRuiPower"].BaseValue, Owner.Creature, this);
    protected override void OnUpgrade() => DynamicVars["XuRuiPower"].UpgradeValueBy(2m);

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<FrostPower>()];
}


#pragma warning restore STS001
