using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Utils;
using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using SnowfallenMod.SnowfallenCode.CardPools;
using SnowfallenMod.SnowfallenCode.Extensions;

namespace SnowfallenMod.SnowfallenCode.Cards;

[Pool(typeof(YeHuiLingCardPool))]
public abstract class YeHuiLingCard(
    int cost,
    CardType type,
    CardRarity rarity,
    TargetType target) : CustomCardModel(cost, type, rarity, target)
{
    public bool HasHarvestHoverTip => this is YeDrain or YeSprout or YeSeedify or YeSpringGrass ||
        this is YeHuiLingAttack { HasHarvest: true } ||
        this is YeHuiLingSkill { Kind: YeSkill.Fruit or YeSkill.Storage or YeSkill.Frosting or
            YeSkill.Sprawl or YeSkill.FallenPetals or YeSkill.AllAsOne };

    protected override IEnumerable<IHoverTip> ExtraHoverTips
    {
        get
        {
            foreach(var tip in base.ExtraHoverTips) yield return tip;
            if(!HasHarvestHoverTip) yield break;
            var text=new LocString("cards",Id.Entry+".harvest.description");
            // Use the same variable providers as the card body. Safe for canonical
            // compendium models and ownerless upgraded previews as well as combat.
            DynamicVars.AddTo(text);
            AddExtraArgsToDescription(text);
            text.Add("HarvestCommon",new LocString("cards","SNOWFALLENMOD-YE_HARVEST_RULES.description").GetFormattedText());
            yield return new HoverTip(new LocString("cards",Id.Entry+".harvest.title"),text);
        }
    }

    public override string CustomPortraitPath
    {
        get
        {
            string path = $"{SnowfallenMod.SnowfallenCode.Mechanics.CardIdNaming.LegacyArtStem(Id.Entry)}.png".BigCardImagePath(fallback: false);
            return ResourceLoader.Exists(path) ? path : PortraitPath;
        }
    }

    public override string PortraitPath
    {
        get
        {
            string path = $"{SnowfallenMod.SnowfallenCode.Mechanics.CardIdNaming.LegacyArtStem(Id.Entry)}.png".CardImagePath(fallback: false);
            return ResourceLoader.Exists(path) ? path : "card.png".CardImagePath();
        }
    }
}

