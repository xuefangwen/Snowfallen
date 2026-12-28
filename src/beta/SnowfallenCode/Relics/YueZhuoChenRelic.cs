using System.Collections.Generic;
using System.Threading.Tasks;
using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.RelicPools;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using SnowfallenMod.SnowfallenCode.Ancients;
using SnowfallenMod.SnowfallenCode.Extensions;
using SnowfallenMod.SnowfallenCode.Events;
using SnowfallenMod.SnowfallenCode.Mechanics;
using MegaCrit.Sts2.Core.Map;

namespace SnowfallenMod.SnowfallenCode.Relics;

/// <summary>
/// 全队七胜试炼的信物。仅在共享任务资格已解锁时，将问号替换为
/// 罅隙入口投票；持有或调试获得信物本身不能绕过任务。
/// </summary>
[Pool(typeof(EventRelicPool))]
public sealed class YueZhuoChenRelic : CustomRelicModel
{
    [SavedProperty]
    public bool PendingAncientEvent { get; set; }

    public override RelicRarity Rarity => RelicRarity.Event;

    // 框架阶段借用钢铁之心三件套，后续替换为专属遗物素材。
    public override string PackedIconPath =>
        "iron_heart.png".RelicImagePath();

    protected override string PackedIconOutlinePath =>
        "iron_heart_outline.png".RelicImagePath();

    protected override string BigIconPath =>
        "iron_heart.png".BigRelicImagePath();

    public override async Task AfterObtained()
    {
        PendingAncientEvent = RiftStates.Get(Owner.RunState).Eligible;
        await Task.CompletedTask;
    }

    public override IReadOnlySet<RoomType> ModifyUnknownMapPointRoomTypes(
        IReadOnlySet<RoomType> roomTypes)
    {
        return PendingAncientEvent && RiftStates.Get(Owner.RunState).Eligible
            ? new HashSet<RoomType> { RoomType.Event }
            : roomTypes;
    }

    public override EventModel ModifyNextEvent(EventModel currentEvent)
    {
        if (PendingAncientEvent && RiftStates.Get(Owner.RunState).Eligible &&
            Owner.RunState.CurrentMapPoint?.PointType == MapPointType.Unknown)
            return ModelDb.Event<RiftEntranceEvent>();
        return currentEvent;
    }
}

