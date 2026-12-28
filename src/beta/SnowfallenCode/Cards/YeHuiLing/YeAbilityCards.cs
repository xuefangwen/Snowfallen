#pragma warning disable STS001 // The upstream analyzer derives keys from class names and does not honor BaseLib CustomID.
// Explicit IDs are checked against cards.json by tools/validate_card_ids.py.
#nullable enable
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Localization;
using SnowfallenMod.SnowfallenCode.Mechanics;
using SnowfallenMod.SnowfallenCode.Powers;

namespace SnowfallenMod.SnowfallenCode.Cards;

public enum YeAbility { MountainMist,WorldSeed,LeafRoot,Intertwine,SpringAwaken,ColdSpring,Spread,Swallow,Renew,GrainRain,Regrow,Flock,WoodStone,Warmth,SpringGrass,United,Grain,Parasite }
public abstract class YeAbilityCard(int cost,CardRarity rarity,YeAbility kind) : YeHuiLingCard(cost,CardType.Power,rarity,kind==YeAbility.Parasite?TargetType.AnyEnemy:TargetType.Self)
{
    public YeAbility Kind=>kind;
    // Power-card fly-away VFX destroys the original UI node before native Transform.
    // Add the completed tree directly; the played Power leaves combat normally.
    public async Task BecomeWorldTree(YeWorldTree tree)=>await CardPileCmd.AddGeneratedCardToCombat(tree,PileType.Hand,Owner);
    protected override bool HasEnergyCostX=>kind==YeAbility.Warmth;
    public override CardMultiplayerConstraint MultiplayerConstraint=>kind==YeAbility.United?CardMultiplayerConstraint.MultiplayerOnly:CardMultiplayerConstraint.None;
    public override HashSet<CardKeyword> CanonicalKeywords=>kind switch {
        YeAbility.WorldSeed or YeAbility.Swallow=>[CardKeyword.Ethereal],
        YeAbility.LeafRoot=>[CardKeyword.Innate],YeAbility.SpringAwaken=>[CardKeyword.Retain],_=>[]};
    protected override void OnUpgrade()
    {
        if(kind is YeAbility.LeafRoot or YeAbility.Renew or YeAbility.WoodStone or YeAbility.United) EnergyCost.UpgradeBy(-1);
        if(kind is YeAbility.MountainMist or YeAbility.ColdSpring or YeAbility.Flock) AddKeyword(CardKeyword.Innate);
        if(kind==YeAbility.SpringGrass) AddKeyword(CardKeyword.Retain);
        if(kind is YeAbility.WorldSeed or YeAbility.Swallow) RemoveKeyword(CardKeyword.Ethereal);
    }
    protected override void AddExtraArgsToDescription(LocString description)
    {
        base.AddExtraArgsToDescription(description);
        int value=kind switch {YeAbility.Intertwine=>IsUpgraded?4:3,YeAbility.SpringAwaken=>IsUpgraded?2:1,
            YeAbility.Spread=>IsUpgraded?5:3,YeAbility.GrainRain=>IsUpgraded?6:4,YeAbility.Regrow=>IsUpgraded?4:3,
            YeAbility.Grain=>IsUpgraded?3:4,YeAbility.Parasite=>IsUpgraded?30:25,_=>0};
        int original=kind switch {YeAbility.Intertwine=>3,YeAbility.SpringAwaken=>1,YeAbility.Spread=>3,YeAbility.GrainRain=>4,YeAbility.Regrow=>3,YeAbility.Grain=>4,YeAbility.Parasite=>25,_=>0};
        description.Add("Value",SnowfallenMod.SnowfallenCode.Patches.YeUpgradePresentation.Number(value,original));
        description.Add("Bonus",SnowfallenMod.SnowfallenCode.Patches.YeUpgradePresentation.Number(IsUpgraded?1:0,0));
        description.Add("Summon",kind==YeAbility.Intertwine && IsUpgraded?SnowfallenMod.SnowfallenCode.Patches.YeUpgradePresentation.Text("召唤一株藤蔓。"):"");
    }
    public override int ModifyCardPlayCount(CardModel card,MegaCrit.Sts2.Core.Entities.Creatures.Creature? target,int count)
        =>card==this && kind==YeAbility.Warmth?count+ResolveEnergyXValue()+(IsUpgraded?1:0):count;
    protected override async Task OnPlay(PlayerChoiceContext ctx,CardPlay play)
    {
        await HarvestMechanics.Ensure(ctx,Owner,this);
        int u=IsUpgraded?1:0;
        switch(kind)
        {
            case YeAbility.MountainMist:
                foreach(var card in HarvestMechanics.Hand(Owner).ToArray()) YeAbilityMechanics.Enchant<YeGaleEnchantment>(card); break;
            case YeAbility.WorldSeed: await YeAbilityMechanics.Fuse(ctx,this); break;
            case YeAbility.LeafRoot:
                var root=await PowerCmd.Apply<YeLeafRootPower>(ctx,Owner.Creature,1,Owner.Creature,this);
                root?.AddCounter(0);break;
            case YeAbility.Intertwine:
                await PowerCmd.Apply<YeVineCapacityPower>(ctx,Owner.Creature,3+u,Owner.Creature,this);
                if(u>0) await YeVineMechanics.Summon(ctx,Owner,this,8);break;
            case YeAbility.SpringAwaken: await PowerCmd.Apply<YeSpringAwakenPower>(ctx,Owner.Creature,1+u,Owner.Creature,this);break;
            case YeAbility.ColdSpring: await PowerCmd.Apply<YeColdSpringPower>(ctx,Owner.Creature,1,Owner.Creature,this);break;
            case YeAbility.Spread: await PowerCmd.Apply<YeSpreadPower>(ctx,Owner.Creature,3+2*u,Owner.Creature,this);break;
            case YeAbility.Swallow: await PowerCmd.Apply<ExtraTurnPower>(ctx,Owner.Creature,1,Owner.Creature,this);break;
            case YeAbility.Renew: await PowerCmd.Apply<YeRenewPower>(ctx,Owner.Creature,1,Owner.Creature,this);break;
            case YeAbility.GrainRain: await PowerCmd.Apply<YeGrainRainPower>(ctx,Owner.Creature,4+2*u,Owner.Creature,this);break;
            case YeAbility.Regrow:
                await PowerCmd.Apply<YeRegrowPower>(ctx,Owner.Creature,1,Owner.Creature,this);
                if(u>0) await PowerCmd.Apply<YeVineCapacityPower>(ctx,Owner.Creature,1,Owner.Creature,this);break;
            case YeAbility.Flock:
                await PowerCmd.Apply<YeFlockPower>(ctx,Owner.Creature,1,Owner.Creature,this);
                await YeVineMechanics.Summon(ctx,Owner,this,8);break;
            case YeAbility.WoodStone: await PowerCmd.Apply<YeWoodStonePower>(ctx,Owner.Creature,1,Owner.Creature,this);break;
            case YeAbility.Warmth:
                await CreatureCmd.Heal(Owner.Creature,3);
                await PowerCmd.Apply<RegenPower>(ctx,Owner.Creature,2,Owner.Creature,this);break;
            case YeAbility.SpringGrass: await PowerCmd.Apply<YeSpringGrassPower>(ctx,Owner.Creature,1,Owner.Creature,this);break;
            case YeAbility.United:
                foreach(var p in Owner.Creature.CombatState!.Players.Where(p=>p.Creature.IsAlive))
                    await PowerCmd.Apply<ExtraTurnPower>(ctx,p.Creature,1,Owner.Creature,this);break;
            case YeAbility.Grain:
                var grain=await PowerCmd.Apply<YeGrainPower>(ctx,Owner.Creature,1,Owner.Creature,this);
                grain?.AddCounter(u>0?-1:0);break;
            case YeAbility.Parasite:
                if(play.Target is {} enemy) await YeVineMechanics.Summon(ctx,Owner,this,Math.Max(1,(int)Math.Floor(enemy.MaxHp*(25+5*u)/100m)),enemy);break;
        }
    }
}
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_SHAN_LAN_QI")]
public sealed class YeMountainMist():YeAbilityCard(1,CardRarity.Rare,YeAbility.MountainMist);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_SHI_JIE_SHU_DE_XIN_YA")]
public sealed class YeWorldSeed():YeAbilityCard(2,CardRarity.Rare,YeAbility.WorldSeed);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_LUO_YE_YU_GEN")]
public sealed class YeLeafRoot():YeAbilityCard(1,CardRarity.Ancient,YeAbility.LeafRoot);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_CUO_LIAN_ER_SHENG")]
public sealed class YeIntertwine():YeAbilityCard(1,CardRarity.Uncommon,YeAbility.Intertwine);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_CHUN_ZHE_BIAN")]
public sealed class YeSpringAwaken():YeAbilityCard(3,CardRarity.Rare,YeAbility.SpringAwaken);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_LIAO_QIAO_CHUN_HAN")]
public sealed class YeColdSpring():YeAbilityCard(1,CardRarity.Uncommon,YeAbility.ColdSpring);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_MAN_YAN")]
public sealed class YeSpread():YeAbilityCard(1,CardRarity.Uncommon,YeAbility.Spread);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_YAN_ZI_HUI_SHI")]
public sealed class YeSwallow():YeAbilityCard(1,CardRarity.Uncommon,YeAbility.Swallow);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_HUAN_XIN")]
public sealed class YeRenew():YeAbilityCard(2,CardRarity.Rare,YeAbility.Renew);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_GU_YU")]
public sealed class YeGrainRain():YeAbilityCard(1,CardRarity.Uncommon,YeAbility.GrainRain);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_CHUI_YOU_SHENG")]
public sealed class YeRegrow():YeAbilityCard(1,CardRarity.Rare,YeAbility.Regrow);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_ZHU_LIAN_JIU_QU")]
public sealed class YeFlock():YeAbilityCard(2,CardRarity.Uncommon,YeAbility.Flock);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_MU_SHI")]
public sealed class YeWoodStone():YeAbilityCard(2,CardRarity.Rare,YeAbility.WoodStone);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_NUAN_YI")]
public sealed class YeWarmth():YeAbilityCard(0,CardRarity.Rare,YeAbility.Warmth);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_YANG_CHUN_CAO")]
public sealed class YeSpringGrass():YeAbilityCard(1,CardRarity.Rare,YeAbility.SpringGrass);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_TONG_XIN_WEI_MIN")]
public sealed class YeUnited():YeAbilityCard(3,CardRarity.Rare,YeAbility.United);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_QIAN_QIU_YI_SU")]
public sealed class YeGrain():YeAbilityCard(2,CardRarity.Rare,YeAbility.Grain);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_JI_SHENG")]
public sealed class YeParasite():YeAbilityCard(2,CardRarity.Uncommon,YeAbility.Parasite);

#pragma warning restore STS001
