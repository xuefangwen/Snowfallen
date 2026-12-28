using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using SnowfallenMod.DongmingCode.Mechanics;
using SnowfallenMod.DongmingCode.Cards;
using SnowfallenMod.SnowfallenCode.Extensions;

namespace SnowfallenMod.DongmingCode.Powers;

public sealed class DazedBrightStrengthDownPower :
    TemporaryStrengthPower,
    ICustomPower
{
    public override AbstractModel OriginModel => ModelDb.Card<Dazed>();
    protected override bool IsPositive => false;

    // TemporaryStrengthPower supplies the standard strength text; this only
    // supplies the BaseLib fallback art for the temporary status instance.
    public string CustomPackedIconPath => "dazed_bright_strength_down_power.png".PowerImagePath();
    public string CustomBigIconPath => "dazed_bright_strength_down_power.png".BigPowerImagePath();
}

public sealed class DongmingSoarDurationPower : DongmingPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    protected override bool IsVisibleInternal => false;
    public override bool ShouldPlayVfx => false;

    public override async Task AfterSideTurnEnd(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side == Owner.Side)
        {
            return;
        }

        SoarPower soar = Owner.Powers.OfType<SoarPower>().FirstOrDefault();
        if (soar is null)
        {
            await PowerCmd.Remove(this);
        }
        else if (soar.Amount <= 1m)
        {
            await PowerCmd.Remove(soar);
            await PowerCmd.Remove(this);
        }
        else
        {
            await PowerCmd.ModifyAmount(
                choiceContext,
                soar,
                -1m,
                Owner,
                null);
        }
    }
}

public sealed class TianZiPower : DongmingPower
{
    public override string CustomPackedIconPath => "tian_zi_power.png".PowerImagePath();
    public override string CustomBigIconPath => "tian_zi_power.png".BigPowerImagePath();
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override bool ShouldPlayVfx => false;

    // 保留类型供旧存档加载；新规则不再按打出牌数提供收益。

}

public sealed class LiXiPower : DongmingPower
{
    public override string CustomPackedIconPath => "li_xi_power.png".PowerImagePath();
    public override string CustomBigIconPath => "li_xi_power.png".BigPowerImagePath();
    public override PowerType Type => PowerType.Buff;
    // Counter：buff 上会显示数字；IsInstanced：每次施加都新建一条独立实例，
    // 于是每张"利息"牌各自占一个 buff 栏位、独立计数（与原版"神气致胜"同类做法）。
    public override PowerStackType StackType => PowerStackType.Counter;
    // TODO: IsInstanced 需要挂到 BaseLib 的 Power 基类层（当前层级无法 override，见下）
    public override bool ShouldPlayVfx => false;

    public override Task AfterCombatEnd(CombatRoom room)
    {
        if (Amount > 0m)
        {
            room.AddExtraReward(
                Owner.Player,
                new GoldReward((int)Amount, Owner.Player,
                    wasGoldStolenBack: false));
        }
        return Task.CompletedTask;
    }
}

public sealed class AnMianPower : DongmingPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override bool ShouldPlayVfx => false;

    public override async Task BeforeSideTurnStart(PlayerChoiceContext context, CombatSide side,
        IReadOnlyList<Creature> creatures, ICombatState combatState)
    {
        if (side != Owner.Side || !creatures.Contains(Owner)) return;
        // 旧版本只有一个混合效果：首次加载时由旧效果推进15%记录，避免新效果延迟一回合。
        bool legacyMixed = !Owner.Powers.OfType<AnMianPlusPower>().Any();
        if (legacyMixed) await PurifiedVanillaEffects.AdvanceSleepTimers(context, Owner.Player, 15);
        await PurifiedVanillaEffects.AdvanceSleepTimers(context, Owner.Player, 10);
    }
}

public sealed class AnMianPlusPower : DongmingPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override bool ShouldPlayVfx => false;
    // 安眠+与安眠共用原有图标，不引入新贴图。
    public override string CustomPackedIconPath => "an_mian_power.png".PowerImagePath();
    public override string CustomBigIconPath => "an_mian_power.png".BigPowerImagePath();

    public override async Task BeforeSideTurnStart(PlayerChoiceContext context, CombatSide side,
        IReadOnlyList<Creature> creatures, ICombatState combatState)
    {
        if (side != Owner.Side || !creatures.Contains(Owner)) return;
        await PurifiedVanillaEffects.AdvanceSleepTimers(context, Owner.Player, 15);
    }
}

public sealed class WritheNextTurnMoonlightPower : DongmingPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    protected override bool IsVisibleInternal => false;
    public override bool ShouldPlayVfx => false;

    public override async Task BeforeSideTurnStart(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IReadOnlyList<Creature> creatures,
        ICombatState combatState)
    {
        if (side != Owner.Side)
        {
            return;
        }

        await MoonlightMechanics.Gain(Owner.Player, Amount * 2m);
        foreach (PurifiedWrithe writhe in Owner.Player.PlayerCombatState.AllCards
                     .OfType<PurifiedWrithe>())
        {
            writhe.PendingNextTurnTriggers = 0;
        }
        await PowerCmd.Remove(this);
    }
}


public sealed class EnthralledNextTurnMoonlightPower : DongmingPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    protected override bool IsVisibleInternal => false;
    public override bool ShouldPlayVfx => false;

    public override async Task BeforeSideTurnStart(PlayerChoiceContext choiceContext,
        CombatSide side, IReadOnlyList<Creature> creatures, ICombatState combatState)
    {
        if (side != Owner.Side || !creatures.Contains(Owner)) return;
        await MoonlightMechanics.Gain(Owner.Player, Amount);
        await PowerCmd.Remove(this);
    }
}
