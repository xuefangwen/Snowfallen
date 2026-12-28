using System.Runtime.CompilerServices;
using System.Text.Json;
using BaseLib.Patches.Saves;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace SnowfallenMod.SnowfallenCode.Mechanics;

public enum RiftPhase { Main, Entering, Active, Returning, Returned }

// Only navigation is restored on return. Player inventories and all RNG streams
// remain live throughout the excursion. Stored on the run through BaseLib's
// disk AND packet serializers so save/rejoin use the same state.
public sealed class RiftState
{
    public int Version { get; set; } = 1;
    public bool QuestAccepted { get; set; }
    public int Wins { get; set; }
    public bool Entered { get; set; }
    public RiftPhase Phase { get; set; }
    public string LastVictory { get; set; } = "";
    public int MainAct { get; set; }
    public int MainFloor { get; set; }
    public int MainHistoryCount { get; set; }
    public SerializableActMap MainMap { get; set; }
    public List<MapCoord> MainVisited { get; set; } = [];
    public bool AtReturnedEntrance { get; set; }
    public int MapGeneration { get; set; }
    public Dictionary<ulong, RiftPrize> Prizes { get; set; } = [];

    [System.Text.Json.Serialization.JsonIgnore]
    public bool TransitionRunning { get; set; }
    [System.Text.Json.Serialization.JsonIgnore]
    public bool RestoreMapGeneration { get; set; }
    public HashSet<ulong> Ready { get; set; } = [];
    [System.Text.Json.Serialization.JsonIgnore]
    public HashSet<int> OfferedRooms { get; } = [];

    public bool Eligible => QuestAccepted && Wins >= 7 && !Entered;
}

public sealed class RiftPrize
{
    public List<SerializableCard> First { get; set; } = [];
    public List<SerializableCard> Second { get; set; } = [];
    public string PotionOne { get; set; } = "";
    public string PotionTwo { get; set; } = "";
    public bool[] Taken { get; set; } = new bool[6];
    public bool[] Skipped { get; set; } = new bool[6];

    public bool IsResolved(int index) => Taken[index] || Skipped[index];

    public void SkipUnclaimed()
    {
        for (int i = 0; i < Taken.Length; i++)
            if (!Taken[i]) Skipped[i] = true;
    }
}

public static class RiftStates
{
    private static readonly ConditionalWeakTable<IRunState, RiftState> States = new();
    internal static readonly JsonSerializerOptions Json = new() { IncludeFields = true };
    private static bool _initialized;

    public static void Initialize()
    {
        if (_initialized) return;
        _initialized = true;
        ExtendedSaveHandlers<IRunState, SerializableRun>.RegisterSave<string>(
            "Snowfallen.Rift.v1", run => JsonSerializer.Serialize(Get(run), Json),
            (run, text) =>
            {
                RiftState state = JsonSerializer.Deserialize<RiftState>(text, Json)
                    ?? throw new InvalidOperationException("Missing rift state");
                if (state.Version != 1) throw new InvalidOperationException("Unsupported rift save version");
                if (state.Phase == RiftPhase.Entering)
                {
                    state.Phase = RiftPhase.Main;
                    state.Entered = false;
                }
                if (state.Phase == RiftPhase.Returning) state.Phase = RiftPhase.Active;
                state.RestoreMapGeneration = true;
                States.Remove(run);
                States.Add(run, state);
            }, (text, writer) => writer.WriteString(text), reader => reader.ReadString());
    }

    public static RiftState Get(IRunState run)
    {
        return States.GetValue(run, _ => new RiftState());
    }
}

// Columns 0..6 belong to the vanilla main map. Column 7 gives the side map
// distinct RunLocations even if its row equals the entrance's row.
public sealed class RiftMap : ActMap
{
    public const int Column = 7;
    protected override MapPoint[,] Grid { get; } = new MapPoint[15, 5];
    public override MapPoint StartingMapPoint { get; } = new(Column, 0) { PointType = MapPointType.Ancient, CanBeModified = false };
    public override MapPoint BossMapPoint { get; } = new(Column, 5) { PointType = MapPointType.Boss, CanBeModified = false };

    public RiftMap()
    {
        MapPoint previous = StartingMapPoint;
        MapPointType[] types = [MapPointType.RestSite, MapPointType.RestSite, MapPointType.Monster, MapPointType.Shop];
        for (int row = 0; row < types.Length; row++)
        {
            MapPoint point = new(Column, row + 1) { PointType = types[row], CanBeModified = false };
            Grid[Column, row + 1] = point;
            previous.AddChildPoint(point);
            previous = point;
        }
        previous.AddChildPoint(BossMapPoint);
        startMapPoints.Add(StartingMapPoint);
    }
}
