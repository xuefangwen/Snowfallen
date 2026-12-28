using BaseLib.Abstracts;
using Godot;
using MegaCrit.Sts2.Core.Entities.Characters;
using MegaCrit.Sts2.Core.Models;
namespace SnowfallenMod.SnowfallenCode.Orange;

public sealed class ChengZi:PlaceholderCharacterModel
{
    public override string PlaceholderID=>"ironclad";
    public override Color NameColor=>new("FFAA44");
    public override Color MapDrawingColor=>new("FFAA44");
    public override CharacterGender Gender=>CharacterGender.Masculine;
    public override int StartingHp=>80;
    public override int StartingGold=>99;
    public override IEnumerable<CardModel> StartingDeck=>[
        ModelDb.Card<OrangeA0>(),ModelDb.Card<OrangeA0>(),ModelDb.Card<OrangeA0>(),ModelDb.Card<OrangeA0>(),
        ModelDb.Card<OrangeS0>(),ModelDb.Card<OrangeS0>(),ModelDb.Card<OrangeS0>(),ModelDb.Card<OrangeS0>(),
        ModelDb.Card<OrangeA1>(),ModelDb.Card<OrangeS1>()];
    public override IReadOnlyList<RelicModel> StartingRelics=>[ModelDb.Relic<OrangeFateCoin>()];
    public override CardPoolModel CardPool=>ModelDb.CardPool<OrangeCardPool>();
    public override RelicPoolModel RelicPool=>ModelDb.RelicPool<OrangeRelicPool>();
    public override PotionPoolModel PotionPool=>ModelDb.PotionPool<OrangePotionPool>();
}
public sealed class OrangeCardPool:CustomCardPoolModel
{
    public override string Title=>"chengzi";
    public override string BigEnergyIconPath=>"res://Snowfallen/Images/Charui/big_energy.png";
    public override string TextEnergyIconPath=>"res://Snowfallen/Images/Charui/text_energy.png";
    public override bool IsColorless=>false;
    public override Color DeckEntryCardColor=>new("FFAA44");
    public override Color EnergyOutlineColor=>new("965C16");
    public override float H=>1f;
    public override float S=>1f;
    public override float V=>1f;
}
public sealed class OrangeRelicPool:CustomRelicPoolModel
{public override string EnergyColorName=>"chengzi";public override Color LabOutlineColor=>new("FFAA44");}
public sealed class OrangePotionPool:CustomPotionPoolModel
{public override string EnergyColorName=>"chengzi";public override Color LabOutlineColor=>new("FFAA44");}
