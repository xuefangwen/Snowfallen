using BaseLib.Abstracts;
using Godot;
using SnowfallenMod.SnowfallenCode.Character;

namespace SnowfallenMod.SnowfallenCode.PotionPools;

public sealed class YeHuiLingPotionPool : CustomPotionPoolModel
{
    public override string EnergyColorName => YeHuiLing.CharacterId;
    public override Color LabOutlineColor => new("75D9FF");
}

