using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using SnowfallenMod.SnowfallenCode.Mechanics;
using SnowfallenMod.SnowfallenCode.Relics;

namespace SnowfallenMod.SnowfallenCode.Events;

public sealed class RiftEntranceEvent : CustomEventModel
{
    public override bool IsShared => true;
    public override bool IsAllowed(IRunState runState) => false;
    public override string CustomInitialPortraitPath => "res://Snowfallen/Images/Events/day0_portrait.png";
    public override List<(string, string)> Localization => new EventLoc(
        "罅隙",
        new EventPageLoc("INITIAL", "七场胜利的回响撕开一道罅隙。\n全队是否一同进入？赞成票必须超过全队人数的一半。",
            new EventOptionLoc("ENTER", "进入罅隙", "全队进入额外地图。本局只能进入一次，途中不能撤退。"),
            new EventOptionLoc("LEAVE", "继续旅途", "本次不进入。")),
        new EventPageLoc("ENTER", "你们共同走入罅隙。"),
        new EventPageLoc("LEAVE", "你们继续原来的旅途。"),
        new EventPageLoc("RETURNED", "瀑布巨兽已经倒下。你们带着罅隙中的收获回到了原来的入口。",
            new EventOptionLoc("DONE", "完成", "结束事件，继续主地图。")),
        new EventPageLoc("DONE", "罅隙在你们身后闭合。"));

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
        [Option(Enter, "INITIAL"), Option(Leave, "INITIAL")];

    protected override void SetInitialEventState(bool isPreFinished)
    {
        RiftState state = RiftStates.Get(Owner.RunState);
        if (state.Phase == RiftPhase.Returned)
        {
            if (isPreFinished) SetEventFinished(PageDescription("DONE"));
            else SetEventState(PageDescription("RETURNED"), [Option(Done, "RETURNED")]);
        }
        else if (isPreFinished) SetEventFinished(PageDescription("LEAVE"));
        else base.SetInitialEventState(false);
    }

    private Task Enter()
    {
        RiftState state = RiftStates.Get(Owner.RunState);
        if (state.Eligible)
        {
            state.Entered = true;
            state.Phase = RiftPhase.Entering;
        }
        if (state.Phase == RiftPhase.Entering)
            foreach (var token in Owner.Relics.OfType<YueZhuoChenRelic>()) token.PendingAncientEvent = false;
        SetEventFinished(PageDescription("ENTER"));
        return Task.CompletedTask;
    }

    private Task Leave()
    {
        SetEventFinished(PageDescription("LEAVE"));
        return Task.CompletedTask;
    }

    private Task Done()
    {
        SetEventFinished(PageDescription("DONE"));
        return Task.CompletedTask;
    }
}
