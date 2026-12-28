namespace SnowfallenMod.SnowfallenCode.Mechanics;

// Pure rules shared by the live mechanics and the regression runner.
public static class HarvestRules
{
    public const int BaseDamage = 4;
    public const int MatureCost = 2;
    public const int TurnGrowth = 4;
    public const int Maturity = 3;
    public const int VineSlots = 3;
    public static bool IsMature(int count, bool unlimited) => !unlimited && count >= Maturity;
    public static (int absorbed, int remaining) Absorb(int incoming, int block, int hp)
    {
        int absorbed = Math.Min(Math.Max(0, incoming), Math.Max(0, block) + Math.Max(0, hp));
        return (absorbed, Math.Max(0, incoming - absorbed));
    }
}
