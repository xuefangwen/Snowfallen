#pragma warning disable STS001 // The upstream analyzer derives keys from class names and does not honor BaseLib CustomID.
// Explicit IDs are checked against cards.json by tools/validate_card_ids.py.
#nullable enable
using System.Text.Json;
using SnowfallenMod.SnowfallenCode.Patches;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Enchantments;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using SnowfallenMod.SnowfallenCode.Mechanics;
using SnowfallenMod.SnowfallenCode.Powers;

namespace SnowfallenMod.SnowfallenCode.Cards;

public enum YeSkill
{
    QuestionHeart,ScapegoatVine,ToweringForest,Photosynthesis,Fruit,Ripen,SpringRain,HandPlant,
    Phantom,FrostField,Seedify,GrassSoldiers,AnnualCycle,MorningDew,StarRiver,Purity,Storage,
    Sunshine,Frosting,Sprawl,FloatingLeaf,FallenPetals,TangledRoots,AllAsOne,AllHaveWings,SpringSmile,Bury,Blow,TeamRegeneration
}

public abstract class YeHuiLingSkill(int cost,CardRarity rarity,YeSkill kind) :
    YeHuiLingCard(cost,CardType.Skill,rarity,TargetType.Self)
{
    public YeSkill Kind=>kind;
    [SavedProperty] public int DayPhase {get;set;}
    protected int U=>IsUpgraded?1:0;
    public override bool CanBeGeneratedInCombat=>Kind!=YeSkill.Photosynthesis;
    public override bool CanBeGeneratedByModifiers=>Kind!=YeSkill.Photosynthesis;
    public override CardMultiplayerConstraint MultiplayerConstraint=>Kind==YeSkill.TeamRegeneration
        ?CardMultiplayerConstraint.MultiplayerOnly:CardMultiplayerConstraint.None;
    protected override bool IsPlayable=>Kind==YeSkill.Seedify
        ?IsMutable && Owner.PlayerCombatState is not null && HarvestMechanics.Hand(Owner).Any(c=>c is YeMaturePlant)
        :Kind!=YeSkill.AllHaveWings ||
        (IsMutable && (Owner.Creature.Powers.OfType<HarvestTrackerPower>().FirstOrDefault()?.TotalHarvests??0)>=(IsUpgraded?5:8));
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(BaseBlock(kind),ValueProp.Move)];
    private static int BaseBlock(YeSkill k)=>k switch
    {
        YeSkill.QuestionHeart=>5,YeSkill.Fruit=>9,YeSkill.Purity=>16,YeSkill.Frosting=>8,
        YeSkill.FloatingLeaf=>7,YeSkill.AllAsOne=>8,YeSkill.Bury=>7,_=>0
    };
    public override HashSet<CardKeyword> CanonicalKeywords=>kind switch
    {
        YeSkill.ToweringForest or YeSkill.Ripen or YeSkill.SpringRain or YeSkill.HandPlant or YeSkill.Sprawl
            or YeSkill.FallenPetals or YeSkill.TangledRoots or YeSkill.AllAsOne or YeSkill.SpringSmile or YeSkill.Blow or YeSkill.TeamRegeneration=>[CardKeyword.Exhaust],
        YeSkill.Phantom=>[CardKeyword.Ethereal],
        YeSkill.Seedify or YeSkill.MorningDew=>[CardKeyword.Retain],_=>[]
    };
    public override string Title => Kind==YeSkill.MorningDew && IsMutable && DayPhase!=0
        ? new LocString("cards",DayPhase==1?"SNOWFALLENMOD-YE_HUI_LING_WU_RI.title":"SNOWFALLENMOD-YE_HUI_LING_WAN_FENG.title").GetFormattedText() : base.Title;
    protected override void AddExtraArgsToDescription(LocString description)
    {
        base.AddExtraArgsToDescription(description);
        int value=Kind switch {
            YeSkill.TeamRegeneration=>5+2*U,YeSkill.QuestionHeart=>2+U,YeSkill.ScapegoatVine=>8+2*U,YeSkill.ToweringForest=>6+2*U,
            YeSkill.Photosynthesis=>1+U,YeSkill.SpringRain=>3+U,YeSkill.Phantom=>10+3*U,
            YeSkill.FrostField=>8+2*U,YeSkill.Seedify=>1+U,YeSkill.MorningDew=>5+2*U,
            YeSkill.Storage=>2+U,YeSkill.Sprawl=>2+U,YeSkill.FallenPetals=>2+U,
            YeSkill.AllHaveWings=>8-3*U,YeSkill.SpringSmile=>7-U,YeSkill.Blow=>1+U,_=>0};
        int original=Kind switch {
            YeSkill.TeamRegeneration=>5,YeSkill.QuestionHeart=>2,YeSkill.ScapegoatVine=>8,YeSkill.ToweringForest=>6,
            YeSkill.Photosynthesis=>1,YeSkill.SpringRain=>3,YeSkill.Phantom=>10,
            YeSkill.FrostField=>8,YeSkill.Seedify=>1,YeSkill.MorningDew=>5,
            YeSkill.Storage=>2,YeSkill.Sprawl=>2,YeSkill.FallenPetals=>2,
            YeSkill.AllHaveWings=>8,YeSkill.SpringSmile=>7,YeSkill.Blow=>1,_=>0};
        description.Add("Value",YeUpgradePresentation.Number(value,original));
        description.Add("Attack",Kind==YeSkill.ScapegoatVine?YeUpgradePresentation.Number(3+2*U,3):YeUpgradePresentation.Number(5+U,5));
        description.Add("Plating",YeUpgradePresentation.Number(4+U,4));
        description.Add("PhaseEffect",DayPhase==0?$"获得{YeUpgradePresentation.Number(5+2*U,5)}层再生。":DayPhase==1?$"获得{YeUpgradePresentation.Number(4+U,4)}层覆甲。":"获得8点格挡。");
        description.Add("Summon",IsUpgraded?YeUpgradePresentation.Text("召唤一株藤蔓。"):"");
        description.Add("DrawText",IsUpgraded?YeUpgradePresentation.Text("然后抽1张牌。"):"");

    }
    public List<HarvestEffect> HarvestPayload()=>Kind switch
    {
        YeSkill.Fruit or YeSkill.Frosting=>[new("Block",DynamicVars.Block.BaseValue)],
        YeSkill.Storage=>[new("BuffBlock",2+U)],YeSkill.Sprawl=>[new("Vine")],
        YeSkill.FallenPetals=>[new("Draw")],YeSkill.AllAsOne=>[],_=>[]
    };
    public static IEnumerable<CardModel> HarvestCandidates()=>new CardModel[]{
        ModelDb.Card<YeFruit>(),ModelDb.Card<YeStorage>(),ModelDb.Card<YeFrosting>(),
        ModelDb.Card<YeSprawl>(),ModelDb.Card<YeFallenPetals>(),ModelDb.Card<YeAllAsOne>(),
        ModelDb.Card<YeRoot>(),ModelDb.Card<YeMemory>(),
        ModelDb.Card<YeStarFlash>(),ModelDb.Card<YeLeafSunlight>(),ModelDb.Card<YeMorningWind>()};
    protected override async Task OnPlay(PlayerChoiceContext ctx,CardPlay play)
    {
        var tracker=await HarvestMechanics.Ensure(ctx,Owner,this);
        var self=Owner.Creature;
        async Task Block(decimal n)=>await CreatureCmd.GainBlock(self,n,ValueProp.Move,play);
        switch(Kind)
        {
            case YeSkill.QuestionHeart:
                await CreatureCmd.GainBlock(self,DynamicVars.Block,play);
                await PowerCmd.Apply<DexterityPower>(ctx,self,2+U,self,this);
                await PowerCmd.Apply<YeTemporaryDexterityPower>(ctx,self,2+U,self,this); break;
            case YeSkill.ScapegoatVine:
                await YeVineMechanics.Summon(ctx,Owner,this,8+2*U,attack:3+2*U);
                var newest=YeVineMechanics.Units(Owner).FirstOrDefault();
                if(newest is not null) await YeVineMechanics.TransferDebuffs(ctx,self,newest.Creature,this); break;
            case YeSkill.ToweringForest:
                foreach(var vine in YeVineMechanics.Units(Owner))
                {
                    vine.AttackDamage+=5+U;
                    await CreatureCmd.GainMaxHp(vine.Creature,6+2*U);
                }
                await PowerCmd.Apply<BufferPower>(ctx,self,1,self,this); break;
            case YeSkill.Photosynthesis:
                var springTargets=await CardSelectCmd.FromHand(ctx,Owner,new CardSelectorPrefs(SelectionScreenPrompt,0,1+U),
                    c=>c!=this,this);
                foreach(var card in springTargets)
                {
                    CardCmd.ClearEnchantment(card);
                    CardCmd.Enchant<YeSpringEnchantment>(card,1);
                    HarvestMechanics.Refresh(card);
                }
                break;
            case YeSkill.Fruit: case YeSkill.AllAsOne:
                await CreatureCmd.GainBlock(self,DynamicVars.Block,play);
                await HarvestMechanics.Harvest(ctx,this,HarvestPayload(),Kind==YeSkill.AllAsOne); break;
            case YeSkill.Ripen:
                var sprout=await HarvestMechanics.Select(ctx,this,HarvestMechanics.Hand(Owner).OfType<YeSprout>());
                if(sprout is YeSprout s) await HarvestMechanics.Mature(ctx,s,retain:true); break;
            case YeSkill.SpringRain:
                var candidates=HarvestCandidates().ToArray();
                List<HarvestEffect> effects=[];
                bool unlimited=false;
                for(int i=0;i<3+U;i++)
                {
                    var selected=Owner.RunState.Rng.CombatCardGeneration.NextItem(candidates)!;
                    if(selected is YeHuiLingSkill skill)
                    { effects.AddRange(skill.HarvestPayload()); unlimited|=skill.Kind==YeSkill.AllAsOne; }
                    else if(selected is YeHuiLingAttack attack) effects.AddRange(attack.HarvestPayload(attack.DynamicVars.Damage.BaseValue));
                    else effects.AddRange(new[]{new HarvestEffect("Damage",6),new HarvestEffect("Heal",2)});
                }
                await HarvestMechanics.Generate(ctx,Owner,this,effects,unlimited); break;
            case YeSkill.HandPlant:
                var model=Owner.RunState.Rng.CombatCardGeneration.NextItem(HarvestCandidates().ToArray())!;
                var generated=CombatState!.CreateCard(model,Owner);
                generated.EnergyCost.SetThisTurn(0);
                await CardPileCmd.AddGeneratedCardToCombat(generated,PileType.Hand,Owner); break;
            case YeSkill.Phantom:
                foreach(var c in CombatState!.HittableEnemies.Append(self).ToArray())
                { await YeRestoreStrengthPower.ApplyLoss(ctx,c,10+3*U,this);
                  await PowerCmd.Apply<WeakPower>(ctx,c,1,self,this); } break;
            case YeSkill.FrostField: await FrostMechanics.Gain(ctx,self,8+2*U,self,this); break;
            case YeSkill.Seedify:
                if(await HarvestMechanics.Select(ctx,this,HarvestMechanics.Hand(Owner).OfType<YeMaturePlant>()) is YeMaturePlant mature)
                {
                    await HarvestMechanics.RevertToSprout(mature);
                    await YeVineMechanics.Summon(ctx,Owner,this,8);
                }
                break;
            case YeSkill.GrassSoldiers:
                if(IsUpgraded) await YeVineMechanics.Summon(ctx,Owner,this,8);
                int count=YeVineMechanics.Units(Owner).Count;
                await Block(2*count);
                if(count>0) foreach(var c in CombatState!.HittableEnemies.ToArray())
                    await PowerCmd.Apply<VulnerablePower>(ctx,c,count,self,this); break;
            case YeSkill.AnnualCycle: tracker.ReviveUntilTurn=Owner.PlayerCombatState!.TurnNumber; break;
            case YeSkill.MorningDew:
                if(DayPhase==0) await PowerCmd.Apply<RegenPower>(ctx,self,5+2*U,self,this);
                else if(DayPhase==1) await PowerCmd.Apply<PlatingPower>(ctx,self,4+U,self,this);
                else await Block(8);
                DayPhase=(DayPhase+1)%3;
                EnergyCost.UpgradeBy(DayPhase==2?1:DayPhase==0?-1:0);
                if(DayPhase==0) CardCmd.ApplyKeyword(this,CardKeyword.Retain); else CardCmd.RemoveKeyword(this,CardKeyword.Retain);
                HarvestMechanics.Refresh(this); break;
            case YeSkill.StarRiver:
                foreach(var pile in new[]{PileType.Draw,PileType.Hand,PileType.Discard})
                {
                    var pool=SownCandidates(pile.GetPile(Owner).Cards.Where(c=>c!=this)).ToArray();
                    if(pool.Length==0)continue;
                    var card=Owner.RunState.Rng.CombatCardGeneration.NextItem(pool)!;
                    // Only a spent Sown may be replaced, never another enchantment.
                    if(card.Enchantment is Sown)CardCmd.ClearEnchantment(card);
                    CardCmd.Enchant<Sown>(card,1);
                }
                if(IsUpgraded) await CardPileCmd.Draw(ctx,1,Owner); break;
            case YeSkill.Purity:
                await Block(Math.Max(0,DynamicVars.Block.BaseValue-5*self.Powers.Count(p=>p.Type==PowerType.Debuff))); break;
            case YeSkill.Storage:
                await Block((2+U)*self.Powers.Count(p=>p.Type==PowerType.Buff));
                await HarvestMechanics.Harvest(ctx,this,HarvestPayload()); break;
            case YeSkill.Sunshine: tracker.Sunshine++; break;
            case YeSkill.Frosting:
                foreach(var card in HarvestMechanics.Hand(Owner).OfType<YeSprout>())
                {CardCmd.ClearEnchantment(card); CardCmd.Enchant<YeFrostEnchantment>(card,1); HarvestMechanics.Refresh(card);}
                await CreatureCmd.GainBlock(self,DynamicVars.Block,play);
                await HarvestMechanics.Harvest(ctx,this,HarvestPayload()); break;
            case YeSkill.Sprawl:
                await YeVineMechanics.Summon(ctx,Owner,this,8); await PlayerCmd.GainEnergy(2+U,Owner);
                await HarvestMechanics.Harvest(ctx,this,HarvestPayload()); break;
            case YeSkill.FloatingLeaf:
                await CreatureCmd.GainBlock(self,DynamicVars.Block,play); await CardPileCmd.Draw(ctx,1,Owner); break;
            case YeSkill.FallenPetals:
                await CardPileCmd.Draw(ctx,2+U,Owner); await HarvestMechanics.Harvest(ctx,this,HarvestPayload()); break;
            case YeSkill.TangledRoots:
                HashSet<CardModel> played=[];
                while(!CombatManager.Instance.IsOverOrEnding && !self.IsDead)
                {
                    var next=Owner.PlayerCombatState!.AllCards
                        .FirstOrDefault(c=>c is (YeMaturePlant or YeSprout) && !played.Contains(c) && c.Pile?.Type is PileType.Hand or PileType.Draw or PileType.Discard or PileType.Exhaust);
                    if(next is null) break;
                    played.Add(next);
                    await CardPileCmd.Add(next,PileType.Play);
                    await CardCmd.AutoPlay(ctx,next,null);
                } break;
            case YeSkill.AllHaveWings:
                await PowerCmd.Apply<DexterityPower>(ctx,self,1,self,this);
                await PowerCmd.Apply<YeFlightPower>(ctx,self,1,self,this); break;
            case YeSkill.SpringSmile:
                var cards=HarvestMechanics.Hand(Owner).Where(c=>c!=this).ToArray();
                bool extra=cards.Length>=7-U || cards.Any(c=>c is YeMaturePlant);
                foreach(var card in cards) await CardCmd.Exhaust(ctx,card);
                if(extra) await PowerCmd.Apply<ExtraTurnPower>(ctx,self,1,self,this); break;
            case YeSkill.Bury:
                await CreatureCmd.GainBlock(self,DynamicVars.Block,play);
                var turns=JsonSerializer.Deserialize<List<int>>(tracker.BurySchedule)??[];
                turns.Add(Owner.PlayerCombatState!.TurnNumber+1);
                turns.Add(Owner.PlayerCombatState.TurnNumber+2);
                tracker.BurySchedule=JsonSerializer.Serialize(turns); break;
            case YeSkill.TeamRegeneration:
                foreach(var player in Owner.RunState.Players.Where(p=>p.Creature.IsAlive))
                    await PowerCmd.Apply<RegenPower>(ctx,player.Creature,5+2*U,self,this);
                break;
            case YeSkill.Blow:
                foreach(var c in CombatState!.HittableEnemies.ToArray())
                { await PowerCmd.Apply<WeakPower>(ctx,c,2,self,this);
                  await YeRestoreStrengthPower.ApplyLoss(ctx,c,1+U,this); } break;
        }
    }
    public override CardLocation ModifyCardPlayResultLocation(CardModel card,bool auto,ResourceInfo resources,CardLocation location)
        =>card==this && Kind==YeSkill.MorningDew ? new CardLocation(Owner,PileType.Hand,CardPilePosition.Bottom):location;
    public static IEnumerable<CardModel> SownCandidates(IEnumerable<CardModel> cards)
    {
        var sown=ModelDb.Enchantment<Sown>();
        var all=cards.ToArray();
        var clean=all.Where(c=>c.Enchantment is null && sown.CanEnchant(c)).ToArray();
        return clean.Length>0?clean:all.Where(c=>c.Enchantment is Sown {Status:MegaCrit.Sts2.Core.Entities.Enchantments.EnchantmentStatus.Disabled});
    }
    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(Kind switch {
            YeSkill.TeamRegeneration=>5,YeSkill.QuestionHeart=>2,YeSkill.Fruit=>3,YeSkill.Purity=>5,
            YeSkill.Frosting or YeSkill.FloatingLeaf or YeSkill.AllAsOne or YeSkill.Bury=>3,_=>0});
        if(Kind is YeSkill.HandPlant or YeSkill.AnnualCycle or YeSkill.TangledRoots or YeSkill.Seedify) EnergyCost.UpgradeBy(-1);
        if(Kind==YeSkill.Ripen) RemoveKeyword(CardKeyword.Exhaust);
        if(Kind==YeSkill.Sunshine) AddKeyword(CardKeyword.Retain);
    }
}

[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_WEN_XIN")]
public sealed class YeQuestionHeart():YeHuiLingSkill(1,CardRarity.Common,YeSkill.QuestionHeart);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_TI_ZUI_TENG")]
public sealed class YeScapegoatVine():YeHuiLingSkill(2,CardRarity.Uncommon,YeSkill.ScapegoatVine);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_CAN_TIAN_LIN_MU")]
public sealed class YeToweringForest():YeHuiLingSkill(2,CardRarity.Rare,YeSkill.ToweringForest);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_GUANG_HE")]
public sealed class YePhotosynthesis():YeHuiLingSkill(0,CardRarity.Basic,YeSkill.Photosynthesis);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_GUO_SHI")]
public sealed class YeFruit():YeHuiLingSkill(1,CardRarity.Common,YeSkill.Fruit);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_CUI_SHU")]
public sealed class YeRipen():YeHuiLingSkill(0,CardRarity.Common,YeSkill.Ripen);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_HUA_YU_CHUN_FENG")]
public sealed class YeSpringRain():YeHuiLingSkill(2,CardRarity.Uncommon,YeSkill.SpringRain);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_SHOU_ZHI")]
public sealed class YeHandPlant():YeHuiLingSkill(1,CardRarity.Common,YeSkill.HandPlant);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_HUAN_YING_GUANG_LIN")]
public sealed class YePhantom():YeHuiLingSkill(1,CardRarity.Uncommon,YeSkill.Phantom);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_DONG_YUAN")]
public sealed class YeFrostField():YeHuiLingSkill(1,CardRarity.Common,YeSkill.FrostField);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_HUA_ZHONG")]
public sealed class YeSeedify():YeHuiLingSkill(1,CardRarity.Common,YeSkill.Seedify);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_CAO_MU_JIE_BING")]
public sealed class YeGrassSoldiers():YeHuiLingSkill(1,CardRarity.Uncommon,YeSkill.GrassSoldiers);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_YI_SUI_KU_RONG")]
public sealed class YeAnnualCycle():YeHuiLingSkill(1,CardRarity.Rare,YeSkill.AnnualCycle);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_CHEN_LU")]
public sealed class YeMorningDew():YeHuiLingSkill(1,CardRarity.Uncommon,YeSkill.MorningDew);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_QING_MENG_LUO_XING_HE")]
public sealed class YeStarRiver():YeHuiLingSkill(2,CardRarity.Uncommon,YeSkill.StarRiver);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_ZHI_JIE")]
public sealed class YePurity():YeHuiLingSkill(1,CardRarity.Uncommon,YeSkill.Purity);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_ZHU_CANG")]
public sealed class YeStorage():YeHuiLingSkill(1,CardRarity.Common,YeSkill.Storage);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_CAN_YANG_RU_YU")]
public sealed class YeSunshine():YeHuiLingSkill(1,CardRarity.Uncommon,YeSkill.Sunshine);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_DA_SHUANG")]
public sealed class YeFrosting():YeHuiLingSkill(1,CardRarity.Uncommon,YeSkill.Frosting);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_HENG_SHENG")]
public sealed class YeSprawl():YeHuiLingSkill(1,CardRarity.Uncommon,YeSkill.Sprawl);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_PIAO_YE")]
public sealed class YeFloatingLeaf():YeHuiLingSkill(1,CardRarity.Common,YeSkill.FloatingLeaf);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_LUO_HONG")]
public sealed class YeFallenPetals():YeHuiLingSkill(0,CardRarity.Uncommon,YeSkill.FallenPetals);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_LUAN_GEN_PAN_QIU")]
public sealed class YeTangledRoots():YeHuiLingSkill(3,CardRarity.Rare,YeSkill.TangledRoots);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_WAN_WO_GUI_YI")]
public sealed class YeAllAsOne():YeHuiLingSkill(1,CardRarity.Rare,YeSkill.AllAsOne);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_ZHONG_SHENG_YOU_LING")]
public sealed class YeAllHaveWings():YeHuiLingSkill(1,CardRarity.Rare,YeSkill.AllHaveWings);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_XIAO_CHUN_FENG")]
public sealed class YeSpringSmile():YeHuiLingSkill(1,CardRarity.Rare,YeSkill.SpringSmile);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_MAI_XIA")]
public sealed class YeBury():YeHuiLingSkill(1,CardRarity.Common,YeSkill.Bury);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_CHUI_FU")]
public sealed class YeBlow():YeHuiLingSkill(1,CardRarity.Common,YeSkill.Blow);

[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_REN_RAN")]
public sealed class YeTeamRegeneration():YeHuiLingSkill(1,CardRarity.Uncommon,YeSkill.TeamRegeneration);

[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_JI_QU")]
public sealed class YeDrain():YeHuiLingCard(1,CardType.Attack,CardRarity.Basic,TargetType.AnyEnemy)
{
    public override bool CanBeGeneratedInCombat=>false;
    public override bool CanBeGeneratedByModifiers=>false;
    protected override IEnumerable<DynamicVar> CanonicalVars=>[new DamageVar(6,ValueProp.Move),new HealVar(2)];
    protected override async Task OnPlay(PlayerChoiceContext ctx,CardPlay play)
    {
        if(play.Target is null) return;
        await HarvestMechanics.Ensure(ctx,Owner,this);
        decimal paper=HarvestMechanics.PaperDamage(this,play.Target,DynamicVars.Damage.BaseValue);
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this,play).Targeting(play.Target).Execute(ctx);
        await CreatureCmd.Heal(Owner.Creature,DynamicVars.Heal.BaseValue);
        await HarvestMechanics.Harvest(ctx,this,new[]{new HarvestEffect("Damage",paper),new HarvestEffect("Heal",DynamicVars.Heal.BaseValue)});
    }
    protected override void OnUpgrade()
    {DynamicVars.Damage.UpgradeValueBy(3);DynamicVars.Heal.UpgradeValueBy(1);}
}

#pragma warning restore STS001
