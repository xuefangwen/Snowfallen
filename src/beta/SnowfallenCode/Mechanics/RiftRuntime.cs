using SnowfallenMod.SnowfallenCode.Orange;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Encounters;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.TestSupport;
using SnowfallenMod.SnowfallenCode.Ancients;
using SnowfallenMod.SnowfallenCode.Cards;
using SnowfallenMod.SnowfallenCode.Events;
using SnowfallenMod.SnowfallenCode.Relics;

namespace SnowfallenMod.SnowfallenCode.Mechanics;

public static class RiftRuntime
{
    // RunLocation serializes room IDs in four bits. This separate return-room
    // ID must also be reconstructed on load/rejoin, rather than resetting to 0.
    public const int NavigationRoomId = 8;
    public const int BossCardOptionCount = 3;
    public const string StageTitle = "阶段*：罅隙";
    public static bool Active(IRunState run) => run != null && RiftStates.Get(run).Phase == RiftPhase.Active;
    public static bool IsBoss(CombatRoom room) => room != null && Active(room.CombatState.RunState)
        && room.Encounter is WaterfallGiantBoss && room.CombatState.RunState.CurrentMapCoord?.row == 5;

    private static Task InvokeTask(object target, string name, params object[] args) =>
        (Task)AccessTools.Method(target.GetType(), name).Invoke(target, args);

    private static void SetNavigation(RunState run, ActMap map, IEnumerable<MapCoord> visited, int floor)
    {
        run.Map = map;
        var coords = (List<MapCoord>)AccessTools.Field(typeof(RunState), "_visitedMapCoords").GetValue(run);
        coords.Clear();
        coords.AddRange(visited);
        run.ActFloor = floor;
        // New navigation domain; stale map votes are invalid, and existing room
        // IDs cannot be reused by a delayed reward/event message.
        AccessTools.PropertySetter(typeof(RunState), nameof(RunState.NextRoomId)).Invoke(run, [NavigationRoomId]);
        RunManager.Instance.MapSelectionSynchronizer.BeforeMapGenerated();
        RunManager.Instance.MapSelectionSynchronizer.OnLocationChanged(run.MapLocation);
        RunManager.Instance.RunLocationTargetedBuffer.OnLocationChanged(run.RunLocation);
        NMapScreen.Instance?.SetMap(map, run.Rng.Seed, clearDrawings: true);
    }

    public static async Task AfterSharedChoice()
    {
        RunManager manager = RunManager.Instance;
        RunState run = manager.DebugOnlyGetState();
        RiftState state = RiftStates.Get(run);
        if (state.TransitionRunning) return;
        state.TransitionRunning = true;
        try
        {
            // This task is started from the synchronizer's POSTFIX, after all
            // owner callbacks have been registered. Never await this from one
            // of those callbacks: EventRoom.Exit waits for them itself.
            await manager.EventSynchronizer.AwaitPendingOptionTasks();
            if (state.Phase == RiftPhase.Entering)
            {
                using var loading = new NetLoadingHandle(manager.NetService);
                manager.ActionExecutor.Pause();
                manager.CombatStateSynchronizer.StartSync();
                await manager.CombatStateSynchronizer.WaitForSync();
                state.MainMap = SerializableActMap.FromActMap(run.Map);
                state.MainVisited = run.VisitedMapCoords.ToList();
                state.MainFloor = run.ActFloor;
                state.MainAct = run.CurrentActIndex;
                state.MainHistoryCount = run.MapPointHistory[run.CurrentActIndex].Count;
                await InvokeTask(manager, "ExitCurrentRooms");
                state.Phase = RiftPhase.Active;
                SetNavigation(run, new RiftMap(), [], 0);
                await manager.EnterRoom(new MapRoom());
                await SaveManager.Instance.SaveRun(null);
                NMapScreen.Instance?.SetTravelEnabled(true);
                NMapScreen.Instance?.Open();
            }
            else if (run.CurrentRoom is EventRoom room &&
                     room.CanonicalEvent is YueZhuoChenPreludeEvent or RiftEntranceEvent &&
                     manager.EventSynchronizer.Events.All(e => e.IsFinished))
            {
                room.MarkPreFinished();
                await SaveManager.Instance.SaveRun(room);
            }
        }
        finally { state.TransitionRunning = false; }
    }

    public static async Task ReturnToMain()
    {
        RunManager manager = RunManager.Instance;
        RunState run = manager.DebugOnlyGetState();
        RiftState state = RiftStates.Get(run);
        if (state.Phase != RiftPhase.Active || state.TransitionRunning) return;
        state.TransitionRunning = true;
        try
        {
            using var loading = new NetLoadingHandle(manager.NetService);
            manager.ActionExecutor.Pause();
            manager.CombatStateSynchronizer.StartSync();
            await manager.CombatStateSynchronizer.WaitForSync();
            // The formal API has no RunManager.FadeOut helper; both verified
            // builds expose the same transition node API.
            if (TestMode.IsOff) await NGame.Instance.Transition.RoomFadeOut();
            await InvokeTask(manager, "ExitCurrentRooms");
            AccessTools.Method(typeof(RunManager), "ClearScreens").Invoke(manager, null);
            state.Phase = RiftPhase.Returned;
            state.AtReturnedEntrance = true;
            SetNavigation(run, new SavedActMap(state.MainMap), state.MainVisited, state.MainFloor);
            // The original entrance is recreated from its persisted phase;
            // no player, RNG, act-room pool or main-map history is rolled back.
            await manager.EnterRoom(new EventRoom(ModelDb.Event<RiftEntranceEvent>()));
            await SaveManager.Instance.SaveRun(run.CurrentRoom);
            if (TestMode.IsOff) await NGame.Instance.Transition.RoomFadeIn(true);
        }
        finally { state.TransitionRunning = false; }
    }

    public static async Task CountVictory(IRunState run, CombatRoom room)
    {
        RiftState state = RiftStates.Get(run);
        // Legacy in-progress quest cards start the new seven-win task at zero.
        if (!state.QuestAccepted && run.Players.Any(p => p.Deck.Cards.OfType<YueZhuoChenQuest>().Any()))
            state.QuestAccepted = true;
        if (!state.QuestAccepted || state.Wins >= 7) return;
        string key = $"{run.CurrentActIndex}:{run.CurrentMapCoord}:{room.Id}:{run.TotalFloor}";
        if (state.LastVictory == key) return;
        state.LastVictory = key;
        state.Wins++;
        foreach (Player p in run.Players)
        {
            foreach (YueZhuoChenQuest quest in p.Deck.Cards.OfType<YueZhuoChenQuest>().ToList())
            {
                quest.CompletedBattles = state.Wins;
                if (state.Wins == 7)
                {
                    PlayerCmd.CompleteQuest(quest);
                    await CardPileCmd.RemoveFromDeck(quest, showPreview: false);
                }
            }
            if (state.Wins == 7)
            {
                // Grant directly inside the once-per-victory transaction so
                // every player receives the token, including a final-act boss
                // whose vanilla reward generator suppresses extra rewards.
                var tokens = p.Relics.OfType<YueZhuoChenRelic>().ToList();
                if (tokens.Count == 0) await RelicCmd.Obtain<YueZhuoChenRelic>(p);
                else foreach (var token in tokens) token.PendingAncientEvent = true;
            }
        }
    }

    private sealed record PrizeTag(RiftPrize Prize, int Index);
    private static readonly ConditionalWeakTable<Reward, PrizeTag> Tags = new();
    private static readonly ConditionalWeakTable<RewardsSet, object> FixedRewardSets = new();
    private static readonly ConditionalWeakTable<RewardsSet, object> SubmittedProceed = new();

    public static bool IsFixedReward(Reward reward) => Tags.TryGetValue(reward, out _);
    public static bool IsBossRewardSet(RewardsSet set) => set != null && FixedRewardSets.TryGetValue(set, out _);
    public static bool WasProceedSubmitted(RewardsSet set) => set != null && SubmittedProceed.TryGetValue(set, out _);
    public static bool TrySubmitProceed(RewardsSet set) => SubmittedProceed.TryAdd(set, new object());

    public static bool RecordSkippedRewards(RewardsSet set)
    {
        if (!IsBossRewardSet(set)) return false;
        foreach (Reward reward in set.Rewards)
            if (!reward.SuccessfullySelected && Tags.TryGetValue(reward, out PrizeTag tag))
                tag.Prize.Skipped[tag.Index] = true;
        return true;
    }

    public static bool PrepareReturn(RiftState state, ulong playerId)
    {
        if (!state.Prizes.TryGetValue(playerId, out RiftPrize prize)) return false;
        prize.SkipUnclaimed();
        state.Ready.Add(playerId);
        return true;
    }

    internal static List<SerializableCard> RollBossCards(Player player, int count, ISet<ModelId> excluded = null)
    {
        var options = new CardCreationOptions([player.Character.CardPool], CardCreationSource.Encounter,
            CardRarityOddsType.Uniform, c => c.Rarity == CardRarity.Rare && (excluded == null || !excluded.Contains(c.Id)))
            .WithFlags(CardCreationFlags.NoCardPoolModifications | CardCreationFlags.NoCardModelModifications | CardCreationFlags.NoModifyHooks);
        return CardFactory.CreateForReward(player, count, options).Select(c => c.Card.ToSerializable()).ToList();
    }

    internal static void ExpandUnclaimedBossCards(Player player, RiftPrize prize)
    {
        void Expand(List<SerializableCard> cards, int index)
        {
            if (prize.IsResolved(index) || cards.Count >= BossCardOptionCount) return;
            cards.AddRange(RollBossCards(player, BossCardOptionCount - cards.Count, cards.Select(c => c.Id).ToHashSet()));
        }
        Expand(prize.First, 0);
        Expand(prize.Second, 1);
    }

    public static async Task RecordReward(Task<bool> original, Reward reward)
    {
        if (await original && Tags.TryGetValue(reward, out PrizeTag tag))
        {
            tag.Prize.Taken[tag.Index] = true;
            tag.Prize.Skipped[tag.Index] = false;
            // Save current players alongside the receipt, never a pre-reward
            // player snapshot. Rejoining receives exactly this same context.
            await SaveManager.Instance.SaveRun(reward.Player.RunState.CurrentRoom);
        }
    }

    internal static RelicReward CreateCrystalReward(Player player)
    {
        RelicModel relic = player.Character is ChengZi
            ? ModelDb.Relic<OrangeEightSidedDie>().ToMutable()
            : ModelDb.Relic<VirtualRealCrystal>().ToMutable();
        // Official update added rngOverride; resolve both supported runtime signatures.
        var current = AccessTools.Constructor(typeof(RelicReward),
            [typeof(RelicModel), typeof(Player), typeof(MegaCrit.Sts2.Core.Random.Rng)]);
        if (current is not null)
            return (RelicReward)current.Invoke([relic, player, null]);
        var legacy = AccessTools.Constructor(typeof(RelicReward), [typeof(RelicModel), typeof(Player)])
            ?? throw new MissingMethodException(typeof(RelicReward).FullName, ".ctor(RelicModel, Player[, Rng])");
        return (RelicReward)legacy.Invoke([relic, player]);
    }

    public static async Task OfferBossRewards(CombatRoom room)
    {
        IRunState run = room.CombatState.RunState;
        RiftState state = RiftStates.Get(run);
        if (!state.OfferedRooms.Add(room.Id ?? -1)) return;
        List<RewardsSet> sets = [];
        foreach (Player p in run.Players)
        {
            if (!state.Prizes.TryGetValue(p.NetId, out RiftPrize prize))
            {
                var first = RollBossCards(p, BossCardOptionCount);
                var second = RollBossCards(p, BossCardOptionCount);
                PotionReward one = new(p);
                PotionReward two = new(p);
                one.Populate();
                two.Populate();
                prize = new RiftPrize
                {
                    First = first,
                    Second = second,
                    PotionOne = one.Potion.Id.ToString(),
                    PotionTwo = two.Potion.Id.ToString()
                };
                state.Prizes.Add(p.NetId, prize);
            }
            // Existing saves keep the two already-rolled choices. Add only the
            // missing third option to unclaimed groups; never reroll a claimed
            // or skipped reward, and never recreate a second copy of the group.
            ExpandUnclaimedBossCards(p, prize);
            CardModel Load(SerializableCard saved) => run.LoadCard(saved, p);
            CardReward Cards(List<SerializableCard> saved) => new(saved.Select(Load),
                CardCreationSource.Encounter, p, CardCreationOptions.ForRoom(p, RoomType.Boss)) { CanSkip = true };
            Reward[] rewards =
            [
                Cards(prize.First), Cards(prize.Second), new GoldReward(60, p),
                new PotionReward(ModelDb.GetById<PotionModel>(ModelId.Deserialize(prize.PotionOne)).ToMutable(), p),
                new PotionReward(ModelDb.GetById<PotionModel>(ModelId.Deserialize(prize.PotionTwo)).ToMutable(), p),
                CreateCrystalReward(p)
            ];
            RewardsSet set = new RewardsSet(p).EmptyForRoom(room);
            FixedRewardSets.Add(set, new object());
            for (int i = 0; i < rewards.Length; i++)
            {
                if (prize.IsResolved(i)) continue;
                Tags.Add(rewards[i], new PrizeTag(prize, i));
                set.Rewards.Add(rewards[i]);
            }
            // Fixed boss replacement rewards do not invoke the room's default
            // generator or reward-addition hooks. Their card/potion rolls used
            // the ordinary factories above; these populated instances are final.
            AccessTools.Field(typeof(RewardsSet), "_isGenerated").SetValue(set, true);
            sets.Add(set);
        }
        await SaveManager.Instance.SaveRun(room);
        foreach (RewardsSet set in sets) _ = TaskHelper.RunSafely(set.Offer());
    }
}
