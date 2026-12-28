using BaseLib.Abstracts;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Saves.Runs;
using SnowfallenMod.SnowfallenCode.Extensions;

namespace SnowfallenMod.SnowfallenCode.Cards;

// One deck card per owner; shared progress is advanced once by the run's
// victory hook, never by combat clones or individual owners' card hooks.
[Pool(typeof(QuestCardPool))]
public sealed class YueZhuoChenQuest : CustomCardModel
{
    public YueZhuoChenQuest() : base(-1, CardType.Quest, CardRarity.Quest, TargetType.None) { }
    public override int MaxUpgradeLevel => 0;
    public override bool CanBeGeneratedByModifiers => false;
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Unplayable];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Battles", 7m), new DynamicVar("Progress", 0m)];
    private int _completedBattles;
    [SavedProperty] public int CompletedBattles
    {
        get => _completedBattles;
        set
        {
            AssertMutable();
            _completedBattles = value;
            DynamicVars["Progress"].BaseValue = value;
        }
    }
    // Read compatibility for old saves; no longer advances or rewards anything.
    [SavedProperty] public int AccumulatedDoom { get; set; }
    public override string CustomPortraitPath => "card.png".CardImagePath();
}
