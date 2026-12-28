using BaseLib.Abstracts;
using Godot;
using MegaCrit.Sts2.Core.Entities.Characters;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.PotionPools;
using MegaCrit.Sts2.Core.Models.RelicPools;
using SnowfallenMod.SnowfallenCode.CardPools;
using SnowfallenMod.SnowfallenCode.Cards;
using SnowfallenMod.SnowfallenCode.PotionPools;
using SnowfallenMod.SnowfallenCode.RelicPools;
using SnowfallenMod.SnowfallenCode.Relics;

namespace SnowfallenMod.SnowfallenCode.Character;

public sealed class YeHuiLing : PlaceholderCharacterModel
{
    public const string CharacterId = "yehuiling";

    public override string PlaceholderID => "silent";
    public override Color NameColor => new("75D9FF");
    public override Color MapDrawingColor => new("75D9FF");
    public override CharacterGender Gender => CharacterGender.Feminine;
    public override int StartingHp => 72;

    public override IEnumerable<CardModel> StartingDeck =>
    [
        ModelDb.Card<YeHuiLingStrike>(),
        ModelDb.Card<YeHuiLingStrike>(),
        ModelDb.Card<YeHuiLingStrike>(),
        ModelDb.Card<YeHuiLingStrike>(),
        ModelDb.Card<YeHuiLingDefend>(),
        ModelDb.Card<YeHuiLingDefend>(),
        ModelDb.Card<YeHuiLingDefend>(),
        ModelDb.Card<YeHuiLingDefend>(),
        ModelDb.Card<YeDrain>(),
        ModelDb.Card<YePhotosynthesis>()
    ];

    public override IReadOnlyList<RelicModel> StartingRelics =>
    [
        ModelDb.Relic<FourSeasonsSeed>()
    ];

    public override CardPoolModel CardPool =>
        ModelDb.CardPool<YeHuiLingCardPool>();

    public override RelicPoolModel RelicPool =>
        ModelDb.RelicPool<YeHuiLingRelicPool>();

    public override PotionPoolModel PotionPool =>
        ModelDb.PotionPool<YeHuiLingPotionPool>();
}

