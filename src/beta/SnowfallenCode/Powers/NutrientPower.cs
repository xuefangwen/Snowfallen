using MegaCrit.Sts2.Core.Entities.Powers;

namespace SnowfallenMod.SnowfallenCode.Powers;

public sealed class NutrientPower : YeHuiLingPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
}

