using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace SnowfallenMod.SnowfallenCode.Relics;

public class FourSeasonsSeed : YeHuiLingRelics
{
    public override RelicRarity Rarity => RelicRarity.Starter;
    public virtual int MaturityEnergy => 1;
    public virtual int MaturityDraw => 0;

    // 只由真正的新芽成熟入口调用；抽取、复制及回收成株不会触发。
    public async Task AfterPlantMatured(PlayerChoiceContext context)
    {
        Flash();
        await PlayerCmd.GainEnergy(MaturityEnergy,Owner);
        if(MaturityDraw>0) await CardPileCmd.Draw(context,MaturityDraw,Owner);
    }

    // 升级遗物优先，不叠加初始遗物收益，兼容外部工具同时给予两者的情况。
    public static FourSeasonsSeed SelectMaturityRelic(IEnumerable<RelicModel> relics)
        =>relics.OfType<FourSeasonsSeed>().OrderByDescending(r=>r.MaturityEnergy).FirstOrDefault();
}

public sealed class AutumnHarvest : FourSeasonsSeed
{
    public override RelicRarity Rarity => RelicRarity.Ancient;
    public override int MaturityEnergy => 2;
    public override int MaturityDraw => 2;
}
