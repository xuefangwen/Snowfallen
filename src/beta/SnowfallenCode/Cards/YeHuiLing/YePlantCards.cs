#pragma warning disable STS001 // The upstream analyzer derives keys from class names and does not honor BaseLib CustomID.
// Explicit IDs are checked against cards.json by tools/validate_card_ids.py.
#nullable enable
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using SnowfallenMod.SnowfallenCode.Mechanics;
using SnowfallenMod.SnowfallenCode.Powers;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Entities.Creatures;

namespace SnowfallenMod.SnowfallenCode.Cards;

public abstract class YePlantCard(int cost=0,int initialDamage=0) : YeHuiLingCard(cost,CardType.Status,CardRarity.Token,TargetType.AnyEnemy)
{
    private int _storedDamage=initialDamage;
    [SavedProperty] public int StoredDamage
    {
        get=>_storedDamage;
        set { _storedDamage=value; DynamicVars.Damage.BaseValue=value; }
    }
    [SavedProperty] public int HarvestReplayCount {get;set;}
    [SavedProperty] public int HarvestReplayGrowth {get;set;}
    [SavedProperty] public int DamageMultiplier {get;set;}=1;
    [SavedProperty] public bool SunGrowth {get;set;}
    [SavedProperty] public string Payload {get;set;} = "[]";
    [SavedProperty] public int HarvestCount {get;set;}
    [SavedProperty] public bool UnlimitedHarvest {get;set;}
    [SavedProperty] public int SpecialHarvestsUsed {get;set;}
    public override bool CanBeGeneratedInCombat => false;
    public override int MaxUpgradeLevel=>0;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(initialDamage,ValueProp.Move)];
    public void Append(IEnumerable<HarvestEffect> effects)
    {
        var items = HarvestMechanics.Read(Payload);
        foreach(var effect in effects)
        {
            if(effect.Kind == "Damage") StoredDamage += (int)Math.Floor(effect.Value)*DamageMultiplier;
            else if(effect.Kind=="MemoryGrowth")
            {
                // 每次收获既增加初始重放，也叠加以后每次原始打出的增长。
                HarvestReplayCount+=(int)effect.Value;
                HarvestReplayGrowth+=(int)effect.Value;
            }
            else if(effect.Kind=="DoubleSun")
            {
                StoredDamage*=2;
                items=items.Select(e=>e.Kind=="MultiDamage"?e with {Value=e.Value*2}:e).ToList();
                int cost=SunGrowth?EnergyCost.GetWithModifiers(CostModifiers.Local):1;
                EnergyCost.SetThisCombat(cost*2);SunGrowth=true;DamageMultiplier*=2;
            }
            else if(effect.Kind=="SetOneCost") EnergyCost.SetThisCombat(1);
            else items.Add(effect.Kind=="MultiDamage"?effect with {Value=effect.Value*DamageMultiplier}:effect);
        }
        Payload=HarvestMechanics.Write(items);
    }
    public override int ModifyCardPlayCount(CardModel card,Creature? target,int playCount)
        =>card==this?playCount+HarvestReplayCount:playCount;
    public override Task AfterCardPlayed(PlayerChoiceContext context,CardPlay play)
    {
        if(play.Card==this && play.IsLastInSeries) HarvestReplayCount+=HarvestReplayGrowth;
        return Task.CompletedTask;
    }
    public bool CountHarvest()
    {
        HarvestCount++;
        bool mature=HarvestRules.IsMature(HarvestCount,UnlimitedHarvest);
        if(!mature) EnergyCost.AddThisCombat(1);
        ApplyUnlimitedCostCap();
        return mature;
    }
    internal void ApplyUnlimitedCostCap()
    {
        if(UnlimitedHarvest && this is YeSprout && EnergyCost.GetWithModifiers(CostModifiers.Local)>2)
            EnergyCost.SetThisCombat(2);
    }
    public override bool TryModifyEnergyCostInCombatLate(CardModel card,decimal originalCost,out decimal modifiedCost)
    {
        modifiedCost=originalCost;
        if(card!=this || this is not YeSprout || !UnlimitedHarvest || originalCost<=2) return false;
        modifiedCost=2;
        return true;
    }
    public void GrowAtTurnEnd()
    {
        if(this is not YeSprout) return;
        StoredDamage+=(HarvestRules.TurnGrowth+YeAbilityMechanics.Amount<YeGrainRainPower>(Owner))*DamageMultiplier;
        if(SunGrowth) EnergyCost.SetThisCombat(Math.Max(0,EnergyCost.GetWithModifiers(CostModifiers.Local)/2));
    }
    public decimal PaperTotalDamage(MegaCrit.Sts2.Core.Entities.Creatures.Creature? target)
    {
        decimal total=Math.Floor(HarvestMechanics.PaperDamage(this,target,DynamicVars.Damage.BaseValue));
        var effects=HarvestMechanics.Read(Payload);
        for(int i=0;i<effects.Count;i++)
            if(effects[i].Kind=="MultiDamage")
            {
                var damage=effects[i].Value;
                int count=i+1<effects.Count && effects[i+1].Kind=="MultiCount"?(int)effects[++i].Value:1;
                total+=Math.Floor(HarvestMechanics.PaperDamage(this,target,damage))*count;
            }
        return total;
    }
    public void SyncKeywords(int total)
    {
        if(this is YeSprout)
        {
            CardCmd.ApplyKeyword(this,CardKeyword.Retain);
            if(UnlimitedHarvest && HarvestCount>=4) CardCmd.RemoveKeyword(this,CardKeyword.Exhaust);
            else CardCmd.ApplyKeyword(this,CardKeyword.Exhaust);
        }
    }
    protected override void AddExtraArgsToDescription(LocString description)
    {
        base.AddExtraArgsToDescription(description);
        description.Add("HarvestCount",HarvestCount);
        if(this is YeSprout)
        {
            string FormatRule(string suffix)
            {
                var rule=new LocString("cards",Id.Entry+".harvest."+suffix);
                int bonus=IsMutable?YeAbilityMechanics.Amount<YeGrainRainPower>(Owner):0;
                rule.Add("Growth",(HarvestRules.TurnGrowth+bonus)*DamageMultiplier);
                rule.Add("Multiplier",DamageMultiplier);
                rule.Add("Maturity",HarvestRules.Maturity);
                rule.Add("MatureCost",HarvestRules.MatureCost);
                return rule.GetFormattedText();
            }
            description.Add("HarvestRule",FormatRule(UnlimitedHarvest?"unlimited":"normal"));
            description.Add("HarvestState",(UnlimitedHarvest?FormatRule("unlimitedExhaust"):"")+
                (DamageMultiplier>1?FormatRule("multiplier"):"")+(SunGrowth?FormatRule("sunlight"):""));
        }
        var effects=HarvestMechanics.Read(Payload);
        var labels=effects.Select(e=>e.Kind switch {
            "Heal"=>$"回复{e.Value}点生命。", "Block"=>$"获得{e.Value}点格挡。",
            "BuffBlock"=>$"每有一种增益，获得{e.Value}点格挡。", "Vine"=>"召唤一株藤蔓。",
            "MissingHeal"=>"回复已损失生命值的30%。",
            "MultiDamage"=>$"额外造成{e.Value}点伤害", "MultiCount"=>$"，共{e.Value}次。",
            "Draw"=>"抽1张牌；本牌伤害大于15时获得2能量。", _=>"" });
        description.Add("Effects",string.Concat(labels)+
            (this is not YeSprout && DamageMultiplier>1?$"后续收获与自然成长伤害×{DamageMultiplier}。":"")+
            (HarvestReplayGrowth>0?$"当前重放{HarvestReplayCount}；每次打出时重放次数+{HarvestReplayGrowth}，在本次全部打出结束后增长，下次生效，重放本身不增加次数。":""));
    }
    protected override async Task OnPlay(PlayerChoiceContext ctx,CardPlay play)
    {
        if(play.Target is null) return;
        decimal paper=PaperTotalDamage(play.Target);
        var result=await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this,play).Targeting(play.Target).Execute(ctx);
        if(Enchantment is SnowfallenMod.SnowfallenCode.Powers.YeFrostEnchantment)
            await FrostMechanics.Gain(ctx,Owner.Creature,Math.Floor(result.Results.SelectMany(r=>r).Sum(r=>(decimal)r.UnblockedDamage)/3),Owner.Creature,this);
        var payload=HarvestMechanics.Read(Payload);
        for(int i=0;i<payload.Count;i++)
        {
            var e=payload[i];
            switch(e.Kind)
            {
                case "MissingHeal": await CreatureCmd.Heal(Owner.Creature,Math.Floor((Owner.Creature.MaxHp-Owner.Creature.CurrentHp)*e.Value/100)); break;
                case "MultiDamage":
                    int count=i+1<payload.Count && payload[i+1].Kind=="MultiCount"?(int)payload[++i].Value:1;
                    if(play.Target.IsAlive && count>0)
                    {
                        var multi=await DamageCmd.Attack(e.Value).WithHitCount(count).FromCard(this,play).Targeting(play.Target).Execute(ctx);
                        if(Enchantment is SnowfallenMod.SnowfallenCode.Powers.YeFrostEnchantment)
                            await FrostMechanics.Gain(ctx,Owner.Creature,Math.Floor(multi.Results.SelectMany(r=>r).Sum(r=>(decimal)r.UnblockedDamage)/3),Owner.Creature,this);
                    } break;
                case "Heal": await CreatureCmd.Heal(Owner.Creature,e.Value); break;
                case "Block": await CreatureCmd.GainBlock(Owner.Creature,e.Value,ValueProp.Move,play); break;
                case "BuffBlock": await CreatureCmd.GainBlock(Owner.Creature,e.Value*Owner.Creature.Powers.Count(p=>p.Type==PowerType.Buff),ValueProp.Move,play); break;
                case "Vine": await YeVineMechanics.Summon(ctx,Owner,this,8); break;
                case "Draw": await CardPileCmd.Draw(ctx,1,Owner); if(paper>15) await PlayerCmd.GainEnergy(2,Owner); break;
            }
        }
    }
    public override async Task AfterCardEnteredCombat(MegaCrit.Sts2.Core.Models.CardModel card)
    {
        if(card==this) await HarvestMechanics.Ensure(new BlockingPlayerChoiceContext(),Owner,this);
    }
}
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_XIN_YA")]
public sealed class YeSprout() : YePlantCard(initialDamage:HarvestRules.BaseDamage)
{
    public override HashSet<CardKeyword> CanonicalKeywords => [CardKeyword.Retain,CardKeyword.Exhaust];
}
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_CHENG_ZHU")]
public sealed class YeMaturePlant() : YePlantCard(HarvestRules.MatureCost);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_SHI_JIE_SHU")]
public sealed class YeWorldTree:YePlantCard
{
    public override HashSet<CardKeyword> CanonicalKeywords=>[CardKeyword.Retain,CardKeyword.Unplayable];
    protected override CardLocation GetResultLocationForCardPlay()=>new(Owner,PileType.Hand,CardPilePosition.Bottom);
    public async Task Trigger(PlayerChoiceContext ctx)
    {
        var enemies=Owner.Creature.CombatState?.HittableEnemies;
        if(enemies is null || enemies.Count==0)return;
        var target=Owner.RunState.Rng.CombatTargets.NextItem(enemies);
        CardCmd.RemoveKeyword(this,CardKeyword.Unplayable);
        try
        {
            await CardCmd.AutoPlay(ctx,this,target);
            if(!HasBeenRemovedFromState && Owner.Creature.IsAlive && Pile?.Type!=PileType.Hand)
                await CardPileCmd.Add(this,PileType.Hand);
        }
        finally {CardCmd.ApplyKeyword(this,CardKeyword.Unplayable);}
    }
}

#pragma warning restore STS001
