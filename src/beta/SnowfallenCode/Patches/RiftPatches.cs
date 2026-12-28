using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.CardRewardAlternatives;
using MegaCrit.Sts2.Core.Entities.Rewards;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Encounters;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Multiplayer.Messages.Game.Sync;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Runs.History;
using MegaCrit.Sts2.Core.Saves;
using SnowfallenMod.SnowfallenCode.Ancients;
using SnowfallenMod.SnowfallenCode.Events;
using SnowfallenMod.SnowfallenCode.Mechanics;
using MegaCrit.Sts2.addons.mega_text;

namespace SnowfallenMod.SnowfallenCode.Patches;

[HarmonyPatch(typeof(EventSynchronizer), "ChooseSharedEventOption")]
public static class RiftMajorityPatch
{
    public static uint Decide(IReadOnlyList<uint?> votes) =>
        votes.Count > 0 && votes.Count(v => v == 0) > votes.Count / 2 ? 0u : 1u;

    [HarmonyPrefix]
    public static bool Prefix(EventSynchronizer __instance, EventModel ____canonicalEvent,
        List<uint?> ____playerVotes, uint ____pageIndex, INetGameService ____netService,
        RunLocationTargetedMessageBuffer ____messageBuffer)
    {
        if (____pageIndex != 0 ||
            ____canonicalEvent is not (YueZhuoChenPreludeEvent or RiftEntranceEvent) ||
            __instance.Events.FirstOrDefault()?.CurrentOptions.Count != 2) return true;
        if (____netService.Type == NetGameType.Client) throw new InvalidOperationException("Only host may resolve rift vote");
        uint index = Decide(____playerVotes);
        ____netService.SendMessage(new SharedEventOptionChosenMessage
        {
            optionIndex = index, pageIndex = ____pageIndex, location = ____messageBuffer.CurrentLocation
        });
        AccessTools.Method(typeof(EventSynchronizer), "ChooseOptionForSharedEvent").Invoke(__instance, [index]);
        return false;
    }
}

[HarmonyPatch(typeof(EventSynchronizer), "ChooseOptionForSharedEvent")]
public static class RiftSharedChoicePatch
{
    [HarmonyPostfix]
    public static void Postfix(EventModel ____canonicalEvent)
    {
        if (____canonicalEvent is YueZhuoChenPreludeEvent or RiftEntranceEvent)
            TaskHelper.RunSafely(RiftRuntime.AfterSharedChoice());
    }
}

[HarmonyPatch(typeof(Hook), nameof(Hook.AfterCombatVictory))]
public static class RiftVictoryPatch
{
    [HarmonyPostfix]
    public static void Postfix(IRunState __0, CombatRoom __2, ref Task __result) =>
        __result = After(__result, __0, __2);
    private static async Task After(Task original, IRunState run, CombatRoom room)
    {
        await original;
        await RiftRuntime.CountVictory(run, room);
    }
}

[HarmonyPatch(typeof(RunManager), "RollRoomTypeFor")]
public static class RiftUnknownPatch
{
    [HarmonyPrefix]
    public static bool Prefix(MapPointType pointType, ref RoomType __result)
    {
        if (pointType != MapPointType.Unknown || !RiftStates.Get(RunManager.Instance.DebugOnlyGetState()).Eligible) return true;
        __result = RoomType.Event;
        return false;
    }
}

[HarmonyPatch(typeof(RunManager), "CreateRoom")]
public static class RiftCreateRoomPatch
{
    [HarmonyPrefix]
    public static bool Prefix(RunManager __instance, MapPointType mapPointType, ref AbstractRoom __result)
    {
        RunState run = __instance.DebugOnlyGetState();
        if (RiftRuntime.Active(run))
        {
            __result = run.CurrentMapCoord?.row switch
            {
                0 => new EventRoom(ModelDb.AncientEvent<YueZhuoChen>()),
                1 or 2 => new RestSiteRoom(),
                3 => new CombatRoom(run.Rng.Niche.NextItem(run.Acts[1].AllRegularEncounters).ToMutable(), run),
                4 => new MerchantRoom(),
                5 => new CombatRoom(ModelDb.Encounter<WaterfallGiantBoss>().ToMutable(), run),
                _ => throw new InvalidOperationException("Invalid rift coordinate")
            };
            return false;
        }
        if (mapPointType == MapPointType.Unknown && RiftStates.Get(run).Eligible)
        {
            __result = new EventRoom(ModelDb.Event<RiftEntranceEvent>());
            return false;
        }
        return true;
    }
}

[HarmonyPatch(typeof(RunManager), nameof(RunManager.EnterMapPointInternal))]
public static class RiftActFloorPatch
{
    [HarmonyPrefix]
    public static void Prefix(RunManager __instance, ref int actFloor)
    {
        RunState run = __instance.DebugOnlyGetState();
        RiftState state = RiftStates.Get(run);
        if (RiftRuntime.Active(run)) actFloor = state.MainFloor;
        else if (state.AtReturnedEntrance && run.CurrentMapCoord == state.MainVisited.LastOrDefault())
            AccessTools.PropertySetter(typeof(RunState), nameof(RunState.NextRoomId)).Invoke(run, [RiftRuntime.NavigationRoomId]);
    }
}

[HarmonyPatch(typeof(RunManager), nameof(RunManager.GenerateMap))]
public static class RiftLoadMapPatch
{
    [HarmonyPrefix]
    public static bool Prefix(RunManager __instance, ref Task __result)
    {
        RunState run = __instance.DebugOnlyGetState();
        if (!RiftRuntime.Active(run)) return true;
        // Loading the side map must not run main-act map modification hooks.
        // Its topology is fixed; visited coords and all RNG counters were saved.
        __instance.MapSelectionSynchronizer.BeforeMapGenerated();
        run.Map = new RiftMap();
        if (run.VisitedMapCoords.Count == 0)
            AccessTools.PropertySetter(typeof(RunState), nameof(RunState.NextRoomId)).Invoke(run, [RiftRuntime.NavigationRoomId]);
        run.RemoveStaleVisitedMapCoords(run.Map);
        NMapScreen.Instance?.SetMap(run.Map, run.Rng.Seed, clearDrawings: true);
        __result = Task.CompletedTask;
        return false;
    }
}

[HarmonyPatch(typeof(MapSelectionSynchronizer), nameof(MapSelectionSynchronizer.BeforeMapGenerated))]
public static class RiftMapGenerationPatch
{
    [HarmonyPostfix]
    public static void Postfix(MapSelectionSynchronizer __instance)
    {
        RunState run = RunManager.Instance.DebugOnlyGetState();
        if (run == null) return;
        RiftState state = RiftStates.Get(run);
        if (state.RestoreMapGeneration && state.Entered && state.MapGeneration > 0)
            AccessTools.PropertySetter(typeof(MapSelectionSynchronizer), nameof(MapSelectionSynchronizer.MapGenerationCount))
                .Invoke(__instance, [state.MapGeneration]);
        state.RestoreMapGeneration = false;
        state.MapGeneration = __instance.MapGenerationCount;
    }
}

[HarmonyPatch(typeof(RunState), nameof(RunState.AppendToMapPointHistory))]
public static class RiftHistoryAppendPatch
{
    [HarmonyPrefix]
    public static void Prefix(RunState __instance)
    {
        RiftState state = RiftStates.Get(__instance);
        if (state.AtReturnedEntrance && __instance.CurrentMapCoord != state.MainVisited.LastOrDefault())
            state.AtReturnedEntrance = false;
    }
}

[HarmonyPatch(typeof(RunState), "get_CurrentMapPointHistoryEntry")]
public static class RiftCurrentHistoryPatch
{
    [HarmonyPrefix]
    public static bool Prefix(RunState __instance, ref MapPointHistoryEntry __result)
    {
        RiftState state = RiftStates.Get(__instance);
        if (!state.AtReturnedEntrance || __instance.CurrentActIndex != state.MainAct) return true;
        __result = __instance.MapPointHistory[state.MainAct][state.MainHistoryCount - 1];
        return false;
    }
}

[HarmonyPatch(typeof(RunState), nameof(RunState.GetHistoryEntryFor))]
public static class RiftHistoryLookupPatch
{
    [HarmonyPrefix]
    public static bool Prefix(RunState __instance, MapLocation location, ref MapPointHistoryEntry __result)
    {
        RiftState state = RiftStates.Get(__instance);
        if (!state.Entered || location.actIndex != state.MainAct || !location.coord.HasValue) return true;
        MapCoord coord = location.coord.Value;
        int index = coord.col == RiftMap.Column ? state.MainHistoryCount + coord.row : coord.row;
        if (coord.col != RiftMap.Column && coord.row >= state.MainHistoryCount) index += 6;
        var history = __instance.MapPointHistory[state.MainAct];
        __result = index >= 0 && index < history.Count ? history[index] : null;
        return false;
    }
}

[HarmonyPatch(typeof(ActModel), nameof(ActModel.MarkRoomVisited))]
public static class RiftMainRoomPoolPatch
{
    [HarmonyPrefix]
    public static bool Prefix()
    {
        var run = RunManager.Instance.DebugOnlyGetState();
        return !RiftRuntime.Active(run) && (run == null || !RiftStates.Get(run).AtReturnedEntrance);
    }
}

[HarmonyPatch(typeof(ActModel), "get_BossEncounter")]
public static class RiftBossIconPatch
{
    [HarmonyPrefix]
    public static bool Prefix(ActModel __instance, ref EncounterModel __result)
    {
        if (!ReferenceEquals(RunManager.Instance.DebugOnlyGetState()?.Act, __instance) || !RiftRuntime.Active(RunManager.Instance.DebugOnlyGetState())) return true;
        __result = ModelDb.Encounter<WaterfallGiantBoss>();
        return false;
    }
}

[HarmonyPatch(typeof(ActModel), "get_Ancient")]
public static class RiftAncientIconPatch
{
    [HarmonyPrefix]
    public static bool Prefix(ActModel __instance, ref AncientEventModel __result)
    {
        if (!ReferenceEquals(RunManager.Instance.DebugOnlyGetState()?.Act, __instance) || !RiftRuntime.Active(RunManager.Instance.DebugOnlyGetState())) return true;
        __result = ModelDb.AncientEvent<YueZhuoChen>();
        return false;
    }
}

// The encounter stays WaterfallGiantBoss (same stats, AI, models and art), but
// the side-room uses ordinary-combat lifecycle so vanilla win/act/boss progress
// code cannot treat it as the main act boss. Rewards and its exit are below.
[HarmonyPatch(typeof(CombatRoom), "get_RoomType")]
public static class RiftBossLifecyclePatch
{
    [HarmonyPostfix]
    public static void Postfix(CombatRoom __instance, ref RoomType __result)
    {
        if (RiftRuntime.IsBoss(__instance)) __result = RoomType.Monster;
    }
}

[HarmonyPatch(typeof(CombatRoom), nameof(CombatRoom.OfferRoomEndRewards))]
public static class RiftBossRewardsPatch
{
    [HarmonyPrefix]
    public static bool Prefix(CombatRoom __instance, ref Task __result)
    {
        if (!RiftRuntime.IsBoss(__instance)) return true;
        __result = RiftRuntime.OfferBossRewards(__instance);
        return false;
    }
}

[HarmonyPatch(typeof(Reward), nameof(Reward.SelectUnsynchronized))]
public static class RiftRewardReceiptPatch
{
    [HarmonyPostfix]
    public static void Postfix(Reward __instance, ref Task<bool> __result)
    {
        if (RiftRuntime.IsFixedReward(__instance)) __result = After(__result, __instance);
    }
    private static async Task<bool> After(Task<bool> original, Reward reward)
    {
        bool success = await original;
        if (success) await RiftRuntime.RecordReward(Task.FromResult(true), reward);
        return success;
    }
}

[HarmonyPatch(typeof(Hook), nameof(Hook.ShouldAllowSelectingMoreCardRewards))]
public static class RiftSingleCardChoicePatch
{
    [HarmonyPostfix]
    public static void Postfix(CardReward __2, ref bool __result)
    {
        if (RiftRuntime.IsFixedReward(__2)) __result = false;
    }
}

[HarmonyPatch(typeof(CardRewardAlternative), nameof(CardRewardAlternative.Generate))]
public static class RiftCardAlternativePatch
{
    [HarmonyPrefix]
    public static bool Prefix(CardReward __0, ref IReadOnlyList<CardRewardAlternative> __result)
    {
        if (!RiftRuntime.IsFixedReward(__0)) return true;
        // Keep the vanilla Skip button while excluding rerolls and relic alternatives.
        __result = __0.CanSkip
            ? [new CardRewardAlternative("Skip", PostAlternateCardRewardAction.EndSelectionAndDoNotCompleteReward)]
            : Array.Empty<CardRewardAlternative>();
        return false;
    }
}

[HarmonyPatch(typeof(NRewardsScreen), "OnProceedButtonPressed")]
public static class RiftBossProceedPatch
{
    [HarmonyPrefix]
    public static bool Prefix(NButton ____proceedButton, RewardsSet ____rewardsSet, bool ____isTerminal,
        Godot.Control ____rewardsWindow, Godot.Control ____waitingForOtherPlayersOverlay)
    {
        RunState run = RunManager.Instance.DebugOnlyGetState();
        if (!____isTerminal || !RiftRuntime.IsBossRewardSet(____rewardsSet) ||
            run?.CurrentRoom is not CombatRoom room || !RiftRuntime.IsBoss(room)) return true;
        if (!RiftRuntime.TrySubmitProceed(____rewardsSet)) return false;
        ____proceedButton.Disable();
        // Use the native reward-skip message before the synchronized ready
        // action. Hiding the old rewards also prevents clicks into a completed
        // backend reward set while another player is still choosing.
        if (!RunManager.Instance.RewardsSetSynchronizer.IsRewardsSetCompleted(____rewardsSet))
            RunManager.Instance.RewardsSetSynchronizer.SkipLocalRewardsSet();
        ____rewardsWindow.Hide();
        ____waitingForOtherPlayersOverlay.Visible = run.Players.Count > 1;
        RunManager.Instance.ActChangeSynchronizer.SetLocalPlayerReady();
        return false;
    }
}

[HarmonyPatch]
public static class RiftBossContinueUiPatch
{
    public static IEnumerable<System.Reflection.MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(typeof(NRewardsScreen), nameof(NRewardsScreen._Ready));
        yield return AccessTools.Method(typeof(NRewardsScreen), "UpdateScreenState");
    }

    [HarmonyPostfix]
    public static void Postfix(NRewardsScreen __instance, RewardsSet ____rewardsSet,
        NProceedButton ____proceedButton, bool ____isTerminal)
    {
        if (!____isTerminal || !RiftRuntime.IsBossRewardSet(____rewardsSet)) return;
        if (RiftRuntime.WasProceedSubmitted(____rewardsSet))
        {
            ____proceedButton.Disable();
            return;
        }
        ____proceedButton.UpdateText(NProceedButton.ProceedLoc);
        ____proceedButton.Show();
        AccessTools.Method(typeof(NRewardsScreen), "TryEnableProceedButton").Invoke(__instance, null);
    }
}

[HarmonyPatch(typeof(NRewardsScreen), "TryEnableProceedButton")]
public static class RiftBossWaitingButtonPatch
{
    [HarmonyPrefix]
    public static bool Prefix(RewardsSet ____rewardsSet, NProceedButton ____proceedButton)
    {
        if (!RiftRuntime.IsBossRewardSet(____rewardsSet) || !RiftRuntime.WasProceedSubmitted(____rewardsSet)) return true;
        ____proceedButton.Disable();
        return false;
    }
}

[HarmonyPatch(typeof(RewardsSetSynchronizer), "SkipRewardsSet")]
public static class RiftRewardSkipReceiptPatch
{
    [HarmonyPostfix]
    public static void Postfix(object __0)
    {
        var set = (RewardsSet)AccessTools.Field(__0.GetType(), "set").GetValue(__0);
        if (RiftRuntime.RecordSkippedRewards(set))
            _ = TaskHelper.RunSafely(SaveManager.Instance.SaveRun(set.Room));
    }
}

[HarmonyPatch(typeof(NActBanner), nameof(NActBanner._Ready))]
public static class RiftActBannerPatch
{
    [HarmonyPostfix]
    public static void Postfix(MegaLabel ____actNumber, MegaLabel ____actName)
    {
        if (!RiftRuntime.Active(RunManager.Instance.DebugOnlyGetState())) return;
        // Keep the native two-label layout and animation, replacing both parts
        // of the actual entrance banner rather than only adding a map label.
        ____actNumber.SetTextAutoSize("阶段*：");
        ____actName.SetTextAutoSize("罅隙");
    }
}

[HarmonyPatch(typeof(ActChangeSynchronizer), nameof(ActChangeSynchronizer.OnPlayerReady))]
public static class RiftBossReadyPatch
{
    [HarmonyPrefix]
    public static bool Prefix(Player player, object[] __args)
    {
        RunState run = RunManager.Instance.DebugOnlyGetState();
        if (run?.CurrentRoom is not CombatRoom room || !RiftRuntime.IsBoss(room)) return true;
        // Beta carries an act index; formal's verified API has only Player.
        if ((__args.Length > 1 && (int)__args[1] != run.CurrentActIndex) || !room.IsPreFinished) return false;
        RiftState state = RiftStates.Get(run);
        if (!RiftRuntime.PrepareReturn(state, player.NetId)) return false;
        if (run.Players.All(p => state.Ready.Contains(p.NetId)))
            TaskHelper.RunSafely(RiftRuntime.ReturnToMain());
        return false;
    }
}

[HarmonyPatch(typeof(NMapScreen), nameof(NMapScreen.SetMap))]
public static class RiftMapTitlePatch
{
    [HarmonyPostfix]
    public static void Postfix(NMapScreen __instance)
    {
        const string name = "SnowfallenRiftTitle";
        var title = __instance.GetNodeOrNull<Godot.Label>(name);
        bool active = RiftRuntime.Active(RunManager.Instance.DebugOnlyGetState());
        if (title == null && active)
        {
            title = new Godot.Label { Name = name, Text = RiftRuntime.StageTitle, MouseFilter = Godot.Control.MouseFilterEnum.Ignore };
            __instance.AddChild(title);
            title.Position = new Godot.Vector2(24, 24);
            title.AddThemeFontSizeOverride("font_size", 36);
        }
        if (title != null)
        {
            title.Visible = active;
            if (active) title.Text = RiftRuntime.StageTitle;
        }
    }
}

// Returning to the already-counted entrance is not a seventh extra floor.
// This also prevents enter-room effects being applied again when restoring it.
[HarmonyPatch(typeof(Hook), nameof(Hook.BeforeRoomEntered))]
public static class RiftReturnBeforeRoomPatch
{
    [HarmonyPrefix]
    public static bool Prefix(IRunState __0, AbstractRoom __1, ref Task __result)
    {
        if (!RiftStates.Get(__0).AtReturnedEntrance || __1 is not EventRoom { CanonicalEvent: RiftEntranceEvent }) return true;
        __result = Task.CompletedTask;
        return false;
    }
}

[HarmonyPatch(typeof(Hook), nameof(Hook.AfterRoomEntered))]
public static class RiftReturnAfterRoomPatch
{
    [HarmonyPrefix]
    public static bool Prefix(IRunState __0, AbstractRoom __1, ref Task __result) =>
        RiftReturnBeforeRoomPatch.Prefix(__0, __1, ref __result);
}

[HarmonyPatch(typeof(RunManager), nameof(RunManager.ProceedFromTerminalRewardsScreen))]
public static class RiftBossFallbackExitPatch
{
    [HarmonyPrefix]
    public static bool Prefix(RunManager __instance)
    {
        if (__instance.DebugOnlyGetState()?.CurrentRoom is not CombatRoom room || !RiftRuntime.IsBoss(room)) return true;
        __instance.ActChangeSynchronizer.SetLocalPlayerReady();
        return false;
    }
}
