#pragma warning disable STS001 // The upstream analyzer derives keys from class names and does not honor BaseLib CustomID.
// Explicit IDs are checked against cards.json by tools/validate_card_ids.py.
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.ValueProps;
using SnowfallenMod.DongmingCode.Mechanics;
using SnowfallenMod.DongmingCode.Powers;
using SnowfallenMod.SnowfallenCode.Mechanics;
using SnowfallenMod.SnowfallenCode.Powers;

namespace SnowfallenMod.DongmingCode.Cards;

[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-DONG_MING_ZHOU_JI")]
public class ZhouJi() : MoonPhaseCard(
    1,
    CardType.Attack,
    CardRarity.Basic,
    TargetType.AnyEnemy,
    MoonPhase.Bright)
{
    protected override bool ShowOtherPhaseInHoverTipOnly => true;
    protected override bool ShowExhaustionPursuitInPhaseDescription => false;
    protected override bool HasExhaustionPursuit(MoonPhase phase) =>
        true;
    public override bool CanBeGeneratedInCombat => false;
    public override bool CanBeGeneratedByModifiers => false;

    public override int CanonicalMoonlightCost => 1;

    protected override IEnumerable<IHoverTip> AdditionalMoonPhaseHoverTips =>
    [
        HoverTipFactory.FromPower<CursePower>(),
        HoverTipFactory.FromPower<DoomPower>()
    ];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar("BrightDamage", 9m, ValueProp.Move),
        new DamageVar("DarkDamage", 9m, ValueProp.Move),
        new IntVar("BrightCurse", 5m),
        new IntVar("DoomReduction", 6m)
    ];

    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        bool bright = CurrentMoonPhase == MoonPhase.Bright;
        decimal damage = DynamicVars[bright ? "BrightDamage" : "DarkDamage"].BaseValue;
        damage = DongmingAttackMechanics.CurseScalingDamage(cardPlay.Target, damage);
        await DamageCmd.Attack(damage)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash", null, "slash_attack.mp3")
            .Execute(choiceContext);
        if (bright)
        {
            await DongmingAttackMechanics.ApplyCurse(
                choiceContext,
                Owner,
                cardPlay.Target,
                DynamicVars["BrightCurse"].BaseValue,
                this);
        }
        else
        {
            await DongmingAttackMechanics.ReduceDoom(
                choiceContext,
                Owner,
                DynamicVars["DoomReduction"].BaseValue,
                this);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars["BrightDamage"].UpgradeValueBy(3m);
        DynamicVars["DarkDamage"].UpgradeValueBy(3m);
        DynamicVars["BrightCurse"].UpgradeValueBy(1m);
        DynamicVars["DoomReduction"].UpgradeValueBy(4m);
    }
}

[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-DONG_MING_E_ZHOU")]
public class EZhou() : MoonPhaseCard(
    1,
    CardType.Attack,
    CardRarity.Ancient,
    TargetType.AllEnemies,
    MoonPhase.Bright)
{
    protected override bool ShowOtherPhaseInHoverTipOnly => true;
    protected override bool ShowExhaustionPursuitInPhaseDescription => false;
    protected override bool HasExhaustionPursuit(MoonPhase phase) =>
        true;
    public override int CanonicalMoonlightCost => 1;

    protected override IEnumerable<IHoverTip> AdditionalMoonPhaseHoverTips =>
    [
        HoverTipFactory.FromPower<CursePower>(),
        HoverTipFactory.FromPower<DebilitatePower>(),
        HoverTipFactory.FromPower<DoomPower>()
    ];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar("BrightDamage", 15m, ValueProp.Move),
        new DamageVar("DarkDamage", 15m, ValueProp.Move),
        new IntVar("BrightCurse", 5m),
        new IntVar("BrightDebilitate", 3m),
        new IntVar("BrightWeak", 3m),
        new IntVar("DoomReduction", 10m)
    ];

    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay cardPlay)
    {
        bool bright = CurrentMoonPhase == MoonPhase.Bright;
        IReadOnlyList<Creature> targets = CombatState.HittableEnemies.ToList();
        decimal damage = DynamicVars[bright ? "BrightDamage" : "DarkDamage"].BaseValue;
        foreach (Creature target in targets.Where(target => target.IsAlive))
        {
            await DamageCmd.Attack(
                    DongmingAttackMechanics.CurseScalingDamage(target, damage))
                .FromCard(this, cardPlay)
                .Targeting(target)
                .WithHitFx("vfx/vfx_attack_slash", null, "slash_attack.mp3")
                .Execute(choiceContext);
        }

        if (bright)
        {
            foreach (Creature target in targets.Where(target => target.IsAlive))
            {
                await DongmingAttackMechanics.ApplyCurse(
                    choiceContext, Owner, target,
                    DynamicVars["BrightCurse"].BaseValue, this);
                if (!DongmingAttackMechanics.IsExhausted(target))
                    continue;
                await PowerCmd.Apply<DebilitatePower>(
                    choiceContext, target,
                    DynamicVars["BrightDebilitate"].BaseValue,
                    Owner.Creature, this);
                await PowerCmd.Apply<WeakPower>(
                    choiceContext, target,
                    DynamicVars["BrightWeak"].BaseValue,
                    Owner.Creature, this);
            }
        }
        else
        {
            foreach (Creature target in targets.Where(target => target.IsAlive &&
                         DongmingAttackMechanics.IsExhausted(target)))
            {
                await PowerCmd.Apply<DebilitatePower>(choiceContext, target,
                    DynamicVars["BrightDebilitate"].BaseValue, Owner.Creature, this);
                await PowerCmd.Apply<WeakPower>(choiceContext, target,
                    DynamicVars["BrightWeak"].BaseValue, Owner.Creature, this);
            }
            await DongmingAttackMechanics.ReduceDoom(
                choiceContext,
                Owner,
                DynamicVars["DoomReduction"].BaseValue,
                this);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars["BrightDamage"].UpgradeValueBy(6m);
        DynamicVars["DarkDamage"].UpgradeValueBy(6m);
        DynamicVars["BrightCurse"].UpgradeValueBy(1m);
        DynamicVars["DoomReduction"].UpgradeValueBy(6m);
    }
}

[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-DONG_MING_CUI_YUE")]
public class CuiYue() : MoonPhaseCard(
    1,
    CardType.Attack,
    CardRarity.Common,
    TargetType.AnyEnemy,
    MoonPhase.Bright)
{
    protected override bool ShowOtherPhaseInHoverTipOnly => true;
    public override int CanonicalMoonlightCost => 2;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar("BrightDamage", 18m, ValueProp.Move),
        new DamageVar("DarkDamage", 6m, ValueProp.Move),
        new RepeatVar(3)
    ];

    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        bool bright = CurrentMoonPhase == MoonPhase.Bright;
        await DamageCmd.Attack(DynamicVars[bright ? "BrightDamage" : "DarkDamage"].BaseValue)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitCount(bright ? 1 : DynamicVars.Repeat.IntValue)
            .WithHitFx("vfx/vfx_attack_slash", null, "slash_attack.mp3")
            .Execute(choiceContext);
        Debris debris = ((MegaCrit.Sts2.Core.Combat.CombatState)CombatState)
            .CreateCard<Debris>(Owner);
        await CardPileCmd.AddGeneratedCardToCombat(
            debris, PileType.Hand, Owner, CardPilePosition.Bottom);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["BrightDamage"].UpgradeValueBy(6m);
        DynamicVars.Repeat.UpgradeValueBy(1m);
    }
}

[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-DONG_MING_SHI_YAN")]
public class ShiYan() : DongmingCard(
    2,
    CardType.Attack,
    CardRarity.Common,
    TargetType.AnyEnemy)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords =>
        [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(13m, ValueProp.Move)];

    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash", null, "slash_attack.mp3")
            .Execute(choiceContext);

        MegaCrit.Sts2.Core.Combat.CombatState combat =
            (MegaCrit.Sts2.Core.Combat.CombatState)CombatState;
        foreach (PileType pile in new[] { PileType.Draw, PileType.Hand, PileType.Discard })
        {
            PurifiedWound wound = combat.CreateCard<PurifiedWound>(Owner);
            await CardPileCmd.AddGeneratedCardToCombat(
                wound,
                pile,
                Owner,
                CardPilePosition.Bottom);
        }
    }

    protected override void OnUpgrade() =>
        DynamicVars.Damage.UpgradeValueBy(4m);
}

[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-DONG_MING_YIN_XUE")]
public class YinXue() : MoonPhaseCard(
    1,
    CardType.Attack,
    CardRarity.Common,
    TargetType.AnyEnemy,
    MoonPhase.Bright)
{
    protected override bool ShowOtherPhaseInHoverTipOnly => true;
    protected override IEnumerable<IHoverTip> AdditionalMoonPhaseHoverTips =>
        [HoverTipFactory.FromPower<FrostPower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar("BrightDamage", 6m, ValueProp.Move),
        new DamageVar("DarkDamage", 4m, ValueProp.Move),
        new PowerVar<FrostPower>(5m),
        new PowerVar<FrostPower>("DarkFrost", 3m)
    ];

    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay cardPlay)
    {
        if (CurrentMoonPhase == MoonPhase.Bright)
        {
            ArgumentNullException.ThrowIfNull(cardPlay.Target);
            await DamageCmd.Attack(DynamicVars["BrightDamage"].BaseValue)
                .FromCard(this, cardPlay)
                .Targeting(cardPlay.Target)
                .WithHitFx("vfx/vfx_attack_slash", null, "slash_attack.mp3")
                .Execute(choiceContext);
            await FrostMechanics.Gain(
                choiceContext,
                Owner.Creature,
                DynamicVars["FrostPower"].BaseValue,
                Owner.Creature,
                this);
            return;
        }

        int enemyCount = CombatState.HittableEnemies.Count;
        await DamageCmd.Attack(DynamicVars["DarkDamage"].BaseValue)
            .FromCard(this, cardPlay)
            .TargetingAllOpponents(CombatState)
            .WithHitFx("vfx/vfx_attack_slash", null, "slash_attack.mp3")
            .Execute(choiceContext);
        await FrostMechanics.Gain(
            choiceContext,
            Owner.Creature,
            DynamicVars["DarkFrost"].BaseValue * enemyCount,
            Owner.Creature,
            this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["BrightDamage"].UpgradeValueBy(2m);
        DynamicVars["DarkDamage"].UpgradeValueBy(1m);
        DynamicVars["FrostPower"].UpgradeValueBy(2m);
        DynamicVars["DarkFrost"].UpgradeValueBy(1m);
    }
}

[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-DONG_MING_PING_XIN")]
public class PingXin() : MoonPhaseCard(
    1,
    CardType.Attack,
    CardRarity.Uncommon,
    TargetType.AnyEnemy,
    MoonPhase.Bright)
{
    protected override bool ShowOtherPhaseInHoverTipOnly => true;
    public override int CanonicalMoonlightCost => 1;

    protected override IEnumerable<IHoverTip> AdditionalMoonPhaseHoverTips =>
        [HoverTipFactory.FromPower<DoomPower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar("BrightDamage", 9m, ValueProp.Move),
        new DamageVar("DarkDamage", 12m, ValueProp.Move),
        new IntVar("BrightDoomReduction", 4m),
        new IntVar("DarkDoomReduction", 6m)
    ];

    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay cardPlay)
    {
        if (CurrentMoonPhase == MoonPhase.Bright)
        {
            int enemyCount = CombatState.HittableEnemies.Count;
            await DamageCmd.Attack(DynamicVars["BrightDamage"].BaseValue)
                .FromCard(this, cardPlay)
                .TargetingAllOpponents(CombatState)
                .WithHitFx("vfx/vfx_attack_slash", null, "slash_attack.mp3")
                .Execute(choiceContext);
            await DongmingAttackMechanics.ReduceDoomOnly(
                choiceContext,
                Owner,
                DynamicVars["BrightDoomReduction"].BaseValue * enemyCount,
                this);
            return;
        }

        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        await DamageCmd.Attack(DynamicVars["DarkDamage"].BaseValue)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash", null, "slash_attack.mp3")
            .Execute(choiceContext);
        await DongmingAttackMechanics.ReduceDoomOnly(
            choiceContext,
            Owner,
            DynamicVars["DarkDoomReduction"].BaseValue,
            this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["BrightDoomReduction"].UpgradeValueBy(2m);
        DynamicVars["DarkDoomReduction"].UpgradeValueBy(4m);
    }
}

[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-DONG_MING_NING_YUAN")]
public class NingYuan() : MoonPhaseCard(1, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy, MoonPhase.Bright), ICombatPhaseFlipListener
{
    protected override bool ShowOtherPhaseInHoverTipOnly => true;
    protected override IEnumerable<IHoverTip> AdditionalMoonPhaseHoverTips =>
        [new HoverTip(
            new MegaCrit.Sts2.Core.Localization.LocString("cards", "SNOWFALLENMOD-DONG_MING_NING_YUAN.pursuit.title"),
            new MegaCrit.Sts2.Core.Localization.LocString("cards", "SNOWFALLENMOD-DONG_MING_NING_YUAN.pursuit.description"))];
    private static readonly string[] PursuitKeys = ["BrightDamageStacks", "BrightHitStacks", "BrightStrengthStacks", "DarkVulnerableStacks", "DarkWeakStacks", "DarkDexterityStacks", "PoisonStacks", "DoomStacks"];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(6m, ValueProp.Move), new IntVar("BrightFlipCount", 0m), new IntVar("DarkFlipCount", 0m),
         new IntVar("BrightDamageStacks", 0m), new IntVar("BrightHitStacks", 0m), new IntVar("BrightStrengthStacks", 0m),
         new IntVar("DarkVulnerableStacks", 0m), new IntVar("DarkWeakStacks", 0m), new IntVar("DarkDexterityStacks", 0m),
         new IntVar("PoisonStacks", 0m), new IntVar("DoomStacks", 0m)];
    [MegaCrit.Sts2.Core.Saves.Runs.SavedProperty]
    public int[] PursuitCounts
    {
        get => PursuitKeys.Select(k => DynamicVars[k].IntValue).ToArray();
        set { for (int i = 0; i < PursuitKeys.Length; i++) DynamicVars[PursuitKeys[i]].BaseValue = value is not null && i < value.Length ? value[i] : 0; }
    }
    internal void AddPursuit(int roll) => DynamicVars[PursuitKeys[roll]].BaseValue++;
    protected override async Task OnPlay(PlayerChoiceContext c, CardPlay p)
    {
        ArgumentNullException.ThrowIfNull(p.Target);
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue + 5m * DynamicVars["BrightDamageStacks"].BaseValue)
            .FromCard(this, p).Targeting(p.Target).WithHitCount(1 + DynamicVars["BrightHitStacks"].IntValue).Execute(c);
        if (DynamicVars["BrightStrengthStacks"].BaseValue > 0)
            await PowerCmd.Apply<StrengthPower>(c, Owner.Creature, DynamicVars["BrightStrengthStacks"].BaseValue, Owner.Creature, this);
        if (DynamicVars["DarkDexterityStacks"].BaseValue > 0)
            await PowerCmd.Apply<DexterityPower>(c, Owner.Creature, DynamicVars["DarkDexterityStacks"].BaseValue, Owner.Creature, this);
        if (!p.Target.IsAlive) return;
        if (DynamicVars["DarkVulnerableStacks"].BaseValue > 0) await PowerCmd.Apply<VulnerablePower>(c, p.Target, DynamicVars["DarkVulnerableStacks"].BaseValue, Owner.Creature, this);
        if (DynamicVars["DarkWeakStacks"].BaseValue > 0) await PowerCmd.Apply<WeakPower>(c, p.Target, DynamicVars["DarkWeakStacks"].BaseValue, Owner.Creature, this);
        if (DynamicVars["PoisonStacks"].BaseValue > 0) await PowerCmd.Apply<PoisonPower>(c, p.Target, 4m * DynamicVars["PoisonStacks"].BaseValue, Owner.Creature, this);
        if (DynamicVars["DoomStacks"].BaseValue > 0) await PowerCmd.Apply<DoomPower>(c, p.Target, 9m * DynamicVars["DoomStacks"].BaseValue, Owner.Creature, this);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3m);
    public Task OnCombatPhaseFlipped(PlayerChoiceContext c)
    {
        AddPursuit(Owner.RunState.Rng.CombatCardGeneration.NextInt(8));
        MoonPhaseMechanics.RefreshCardVisuals(this);
        return Task.CompletedTask;
    }
}



#pragma warning restore STS001
