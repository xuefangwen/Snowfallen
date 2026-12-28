using BaseLib.Abstracts;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace SnowfallenMod.SnowfallenCode.Ancients;

/// <summary>
/// 钺灼辰：先搭建可由后续任务链进入的先古之民框架。
/// IsValidForAct=false 使其不会被普通地图自然抽到；后续事件可以通过
/// ModelDb.AncientEvent&lt;YueZhuoChen&gt;() 取得其模型并进入该事件。
/// </summary>
public sealed class YueZhuoChen : CustomAncientModel
{
    public YueZhuoChen() : base(autoAdd: true)
    {
    }

    /// <summary>
    /// 框架阶段先使用三个原版遗物占位，后续替换为钺灼辰的专属遗物。
    /// </summary>
    protected override OptionPools MakeOptionPools =>
        new OptionPools(
            MakePool(
                ModelDb.Relic<Astrolabe>(),
                ModelDb.Relic<BlackStar>(),
                ModelDb.Relic<CallingBell>()));

    /// <summary>
    /// 只允许后续任务链主动进入，不参加任何章节的自然先古之民抽取。
    /// </summary>
    public override bool IsValidForAct(ActModel act) => false;

    /// <summary>
    /// 背景图暂缺，但先提供可实例化的空白场景，避免进入事件时缺少场景资源。
    /// </summary>
    public override string CustomScenePath =>
        "res://scenes/events/background_scenes/darv.tscn";

    // 地图/历史记录图标暂借原版达尔夫资源；后续可替换为钺灼辰专属图标。
    public override string CustomMapIconPath =>
        "res://images/packed/map/ancients/ancient_node_darv.png";

    public override string CustomMapIconOutlinePath =>
        "res://images/packed/map/ancients/ancient_node_darv_outline.png";

    public override string CustomRunHistoryIconPath =>
        "res://images/ui/run_history/darv.png";

    public override string CustomRunHistoryIconOutlinePath =>
        "res://images/ui/run_history/darv_outline.png";
}

