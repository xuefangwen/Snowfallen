using System.Collections.Generic;
using System.Threading.Tasks;
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using SnowfallenMod.SnowfallenCode.Cards;
using SnowfallenMod.SnowfallenCode.Mechanics;

namespace SnowfallenMod.SnowfallenCode.Events;

/// <summary>
/// 钺灼辰前置事件：第 1～3 幕均可自然出现。
/// </summary>
public sealed class YueZhuoChenPreludeEvent : CustomEventModel
{
    public override bool IsShared => true;
    public override bool IsAllowed(IRunState runState) =>
        runState.CurrentActIndex is >= 0 and <= 2 &&
        !RiftStates.Get(runState).QuestAccepted &&
        !runState.Players.Any(p => p.Deck.Cards.OfType<YueZhuoChenQuest>().Any());

    // 事件专属美术尚未制作，暂借已有 DAY0 立绘，避免普通事件加载空资源。
    public override string CustomInitialPortraitPath =>
        "res://Snowfallen/Images/Events/day0_portrait.png";

    public override List<(string, string)> Localization => new EventLoc(
        "钺灼辰的试炼",
        new EventPageLoc(
            "INITIAL",
            "你遇见了一段尚未完成的因果。\n" +
            "是否共同接受钺灼辰的试炼？\n全队累计赢得7场战斗后，下一个问号将出现罅隙入口。赞成票须超过全队人数的一半。",
            new EventOptionLoc(
                "OBTAIN_QUEST",
                "接受任务",
                "每名玩家获得一张【钺灼辰的试炼】，全队共享进度，无额外负面效果。"),
            new EventOptionLoc(
                "LEAVE",
                "暂时离开",
                "放弃这次机会。")),
        new EventPageLoc(
            "OBTAIN_QUEST",
            "任务牌已经加入你的牌组。"),
        new EventPageLoc(
            "LEAVE",
            "你暂时没有接受这段因果。"));

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        Option(
            ObtainQuest,
            "INITIAL"),
        Option(Leave, "INITIAL")
    ];

    private async Task ObtainQuest()
    {
        RiftStates.Get(Owner.RunState).QuestAccepted = true;
        if (Owner.Deck.Cards.OfType<YueZhuoChenQuest>().Any())
        {
            SetEventFinished(PageDescription("OBTAIN_QUEST"));
            return;
        }
        CardModel quest = Owner.RunState.CreateCard<YueZhuoChenQuest>(Owner);
        CardCmd.PreviewCardPileAdd(
            await CardPileCmd.Add(quest, PileType.Deck),
            2f);
        SetEventFinished(PageDescription("OBTAIN_QUEST"));
    }

    protected override void SetInitialEventState(bool isPreFinished)
    {
        if (isPreFinished)
            SetEventFinished(PageDescription(RiftStates.Get(Owner.RunState).QuestAccepted ? "OBTAIN_QUEST" : "LEAVE"));
        else base.SetInitialEventState(false);
    }

    private Task Leave()
    {
        SetEventFinished(PageDescription("LEAVE"));
        return Task.CompletedTask;
    }
}

