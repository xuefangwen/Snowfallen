#pragma warning disable STS001 // The upstream analyzer derives keys from class names and does not honor BaseLib CustomID.
// Explicit IDs are checked against cards.json by tools/validate_card_ids.py.
#nullable enable
using MegaCrit.Sts2.Core.Commands;
using SnowfallenMod.SnowfallenCode.Patches;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using SnowfallenMod.SnowfallenCode.Mechanics;
using SnowfallenMod.SnowfallenCode.Powers;

namespace SnowfallenMod.SnowfallenCode.Cards;

public enum YeAttack { CutSpring, Pluck, QuietRain, Branch, VineGrip, LifeSiphon, Root, Dust, SeedCannon,
    NoRegret, NeverAbandon, Wildfire, Memory, Restart, StarFlash, VineStrike, Twitch, Heart,
    LeafSunlight, TimeFlower, MoonFall, MorningWind, MountainBreath, GentleRain }

public abstract class YeHuiLingAttack(int cost, CardRarity rarity, YeAttack kind, int damage,
    TargetType target=TargetType.AnyEnemy) : YeHuiLingCard(cost,CardType.Attack,rarity,target)
{
    public YeAttack Kind=>kind;
    protected int U=>IsUpgraded?1:0;
    private int _growthDamage;
    [SavedProperty] public int GrowthDamage
    {
        get=>_growthDamage;
        set {DynamicVars.Damage.BaseValue+=value-_growthDamage;_growthDamage=value;}
    }
    [SavedProperty] public int MatureDiscountApplied {get;set;}
    [SavedProperty] public int MemoryReplays {get;set;}
    [SavedProperty] public bool SpentStar {get;set;}
    protected override bool HasEnergyCostX=>kind is YeAttack.CutSpring or YeAttack.MorningWind;
    protected override IEnumerable<DynamicVar> CanonicalVars=>[new DamageVar(damage,ValueProp.Move)];
    public override HashSet<CardKeyword> CanonicalKeywords=>kind switch {
        YeAttack.Wildfire or YeAttack.Memory or YeAttack.Twitch or YeAttack.Heart or YeAttack.TimeFlower=>[CardKeyword.Exhaust],
        YeAttack.Restart=>[CardKeyword.Ethereal],YeAttack.CutSpring=>[CardKeyword.Retain],_=>[]};
    public override bool CanBeGeneratedInCombat=>kind!=YeAttack.LifeSiphon;
    public override bool CanBeGeneratedByModifiers=>kind!=YeAttack.LifeSiphon;
    public bool HasHarvest=>kind is YeAttack.LifeSiphon or YeAttack.Root or YeAttack.Memory or YeAttack.StarFlash
        or YeAttack.LeafSunlight or YeAttack.MorningWind;
    public decimal AttackBase()=>DynamicVars.Damage.BaseValue+(IsMutable?kind switch {
        YeAttack.NeverAbandon=>HarvestMechanics.Hand(Owner).Count(c=>c is YePlantCard),
        YeAttack.VineStrike=>(3+U)*YeVineMechanics.Units(Owner).Count,
        YeAttack.GentleRain=>YeVineMechanics.Units(Owner).Sum(v=>v.Creature.CurrentHp),_=>0}:0);
    protected override void AddExtraArgsToDescription(LocString description)
    {
        base.AddExtraArgsToDescription(description);
        description.Add("Growth",YeUpgradePresentation.Number(IsUpgraded?3:1,1));
        description.Add("VineBonus",YeUpgradePresentation.Number(3+U,3));
        description.Add("PowerDamage",YeUpgradePresentation.Number(10+2*U,10));
        description.Add("UpgradeText",kind switch {
            YeAttack.Pluck=>IsUpgraded?YeUpgradePresentation.Text("不消耗选中的成株。"):"消耗选中的成株。",
            YeAttack.MountainBreath=>IsUpgraded?YeUpgradePresentation.Text("回合结束时，各项数值+1。"):"进入弃牌堆时，各项数值+1。",
            YeAttack.GentleRain=>IsUpgraded?YeUpgradePresentation.Text("先召唤一株藤蔓。"):"",_=>""});
        description.Add("Debuff",YeUpgradePresentation.Number(kind==YeAttack.Dust?1+U:1+GrowthDamage,kind==YeAttack.Dust?1:1+GrowthDamage));
        description.Add("XBonus",YeUpgradePresentation.Number(U,0));
    }
    public List<HarvestEffect> HarvestPayload(decimal paper,int x=1)=>kind switch {
        YeAttack.LifeSiphon=>[new("Damage",paper),new("MissingHeal",30)],
        YeAttack.Memory=>[new("Damage",paper),new("MemoryGrowth",1)],
        YeAttack.LeafSunlight=>[new("Damage",paper),new("DoubleSun")],
        YeAttack.MorningWind=>[new("SetOneCost"),new("MultiDamage",x),new("MultiCount",x)],
        _=>[new("Damage",paper)]};
    // 原版在生成重放总次数时调用此钩子；此时只增加一次，重放不再递归增长。
    public override int ModifyCardPlayCount(CardModel card,Creature? target,int playCount)
        =>card==this && kind==YeAttack.Memory ? playCount+MemoryReplays:playCount;
    public override Task AfterCardPlayed(PlayerChoiceContext context,CardPlay play)
    {
        if(play.Card==this && kind==YeAttack.Memory && play.IsLastInSeries) MemoryReplays++;
        return Task.CompletedTask;
    }
    public override Task BeforeCardPlayed(CardPlay play)
    {
        if(play.Card==this && play.IsFirstInSeries) SpentStar=false;
        return Task.CompletedTask;
    }
    public override async Task AfterCardEnteredCombat(CardModel card)
    {
        if(card!=this) return;
        var tracker=await HarvestMechanics.Ensure(new BlockingPlayerChoiceContext(),Owner,this);
        if(kind==YeAttack.TimeFlower) tracker.RefreshFlowerCosts();
    }
    protected override async Task OnPlay(PlayerChoiceContext ctx,CardPlay play)
    {
        var tracker=await HarvestMechanics.Ensure(ctx,Owner,this);
        var self=Owner.Creature;
        var enemy=play.Target;
        bool Done()=>CombatManager.Instance.IsOverOrEnding || self.IsDead;
        async Task<int> Hit(decimal n,bool all=false)
        {
            var targets=all?CombatState!.HittableEnemies.ToArray():enemy is {IsAlive:true}?new[]{enemy}:[];
            if(targets.Length==0 || Done()) return 0;
            var command=DamageCmd.Attack(n).FromCard(this,play);
            if(all) command.TargetingAllOpponents(CombatState!); else command.Targeting(enemy!);
            var result=await command.Execute(ctx);
            return result.Results.SelectMany(r=>r).Sum(r=>Math.Max(0,r.UnblockedDamage-r.OverkillDamage));
        }
        async Task Extra()=>await PowerCmd.Apply<ExtraTurnPower>(ctx,self,1,self,this);
        decimal n=AttackBase();
        switch(kind)
        {
            case YeAttack.CutSpring:
                YeMaturePlant? selected=null;
                foreach(var pile in new[]{PileType.Hand,PileType.Discard,PileType.Draw})
                {
                    var choices=pile.GetPile(Owner).Cards.OfType<YeMaturePlant>().ToArray();
                    if(choices.Length==0) continue;
                    selected=await HarvestMechanics.Select(ctx,this,choices) as YeMaturePlant; break;
                }
                if(selected is null) break;
                for(int i=0;i<ResolveEnergyXValue()+U && !Done();i++)
                {
                    if(enemy is not {IsAlive:true}) enemy=Owner.RunState.Rng.CombatTargets.NextItem(CombatState!.HittableEnemies);
                    if(enemy is null) break;
                    await CardPileCmd.Add(selected,PileType.Play);
                    await CardCmd.AutoPlay(ctx,selected,enemy);
                } break;
            case YeAttack.Pluck:
                var plant=await HarvestMechanics.Select(ctx,this,HarvestMechanics.Hand(Owner).OfType<YeMaturePlant>()) as YeMaturePlant;
                if(plant is null) break;
                // 提取修正后的单次面板伤害；群伤不再二次应用力量等修正。
                decimal extracted=plant.PaperTotalDamage(null)*2;
                if(!IsUpgraded) await CardCmd.Exhaust(ctx,plant);
                await DamageCmd.Attack(extracted).FromCard(this,play).Unpowered().TargetingAllOpponents(CombatState!).Execute(ctx); break;
            case YeAttack.QuietRain:
                await Hit(n); tracker.AddGrowth(HarvestMechanics.Hand(Owner)); break;
            case YeAttack.Branch:
                bool attack=enemy?.Monster?.NextMove.Intents.Any(i=>i is AttackIntent)??false;
                await Hit(n);
                if(!attack) {await PlayerCmd.GainEnergy(3,Owner);await CreatureCmd.Heal(self,5);} break;
            case YeAttack.VineGrip:
                await Hit(n);await PlayerCmd.GainEnergy(5,Owner);await CardPileCmd.Draw(ctx,3,Owner);break;
            case YeAttack.LifeSiphon: case YeAttack.Root: case YeAttack.Memory: case YeAttack.StarFlash:
            case YeAttack.LeafSunlight: case YeAttack.MorningWind:
                int x=kind==YeAttack.MorningWind?ResolveEnergyXValue()+U:0;
                if(kind==YeAttack.MorningWind) n=x;
                decimal paper=HarvestMechanics.PaperDamage(this,kind==YeAttack.LeafSunlight?null:enemy,n);
                int actual=await Hit(n,kind==YeAttack.LeafSunlight);
                if(kind==YeAttack.LifeSiphon) await CreatureCmd.Heal(self,Math.Floor((self.MaxHp-self.CurrentHp)*0.3m));
                if(kind==YeAttack.MorningWind) await PowerCmd.Apply<VigorPower>(ctx,self,x,self,this);
                if(kind==YeAttack.StarFlash && actual>40)
                {SpentStar=true;if(enemy is {IsAlive:true}) await CreatureCmd.Stun(enemy);}
                await HarvestMechanics.Harvest(ctx,this,HarvestPayload(paper,x));
                if(kind==YeAttack.StarFlash && SpentStar && Pile?.Type==PileType.Play) await CardCmd.Exhaust(ctx,this);
                break;
            case YeAttack.Dust:
                await Hit(n,true);
                foreach(var e in CombatState!.HittableEnemies.ToArray()) await PowerCmd.Apply<WeakPower>(ctx,e,1+U,self,this);break;
            case YeAttack.SeedCannon:
                await Hit(n);for(int i=0;i<2 && !Done();i++) await HarvestMechanics.Generate(ctx,Owner,this);break;
            case YeAttack.NoRegret:
                await Hit(n);
                if(PileType.Draw.GetPile(Owner).IsEmpty || PileType.Discard.GetPile(Owner).IsEmpty) break;
                var a=await HarvestMechanics.Select(ctx,this,PileType.Draw.GetPile(Owner).Cards);
                if(a is null) break;
                var b=await HarvestMechanics.Select(ctx,this,PileType.Discard.GetPile(Owner).Cards);
                if(b is null) break;
                await YeAttackMechanics.Swap(a,b);break;
            case YeAttack.NeverAbandon: case YeAttack.VineStrike: await Hit(n,kind==YeAttack.NeverAbandon);break;
            case YeAttack.Wildfire:
                var plants=HarvestMechanics.Hand(Owner).Where(c=>c is YeSprout or YeMaturePlant).ToArray();
                foreach(var p in plants) await CardCmd.Exhaust(ctx,p);
                // 自伤同样走攻击伤害通道。
                await CreatureCmd.Damage(ctx,CombatState!.HittableEnemies.Append(self).ToArray(),plants.Length,ValueProp.Move,self,this,play);
                if(plants.Length>=3 && !Done()) await Extra();break;
            case YeAttack.Restart:
                var original=await HarvestMechanics.Select(ctx,this,Owner.PlayerCombatState!.AllCards.OfType<YeMaturePlant>()
                    .Where(c=>c.Pile?.Type is PileType.Draw or PileType.Discard or PileType.Exhaust)) as YeMaturePlant;
                if(original is not null)
                {
                    var clone=(YeMaturePlant)original.CreateClone();
                    // 使用原版打出后变形流程，避免旧实例继续结算到错误的牌堆。
                    TransformIntoAfterPlay=clone;
                } break;
            case YeAttack.Twitch: await YeVineMechanics.AttackAll(ctx,Owner);break;
            case YeAttack.Heart:
                int healed=await Hit(n);healed+=await YeVineMechanics.AttackAll(ctx,Owner);
                await CreatureCmd.Heal(self,healed);break;
            case YeAttack.TimeFlower:
                await Hit(n,true);if(!Done()) await Extra();break;
            case YeAttack.MoonFall:
                await Hit(n);
                int removed=0;
                foreach(var c in new[]{self}.Concat(YeVineMechanics.Units(Owner).Select(v=>v.Creature)).ToArray())
                    foreach(var power in c.Powers.Where(p=>YeAttackMechanics.IsVisiblePower(p) && p.Type is PowerType.Buff or PowerType.Debuff).ToArray())
                    {await PowerCmd.Remove(power);removed++;}
                for(int i=0;i<removed && !Done() && enemy is {IsAlive:true};i++) await Hit(10+2*U);break;
            case YeAttack.MountainBreath:
                await Hit(n);
                if(enemy is {IsAlive:true})
                {await PowerCmd.Apply<VulnerablePower>(ctx,enemy,1+GrowthDamage,self,this);
                 await PowerCmd.Apply<WeakPower>(ctx,enemy,1+GrowthDamage,self,this);}break;
            case YeAttack.GentleRain:
                if(IsUpgraded) await YeVineMechanics.Summon(ctx,Owner,this,8);
                await Hit(AttackBase());break;
        }
    }
    protected override void OnUpgrade()
    {
        int damageUpgrade=kind switch {
            YeAttack.Branch=>6,YeAttack.VineGrip=>4,YeAttack.LifeSiphon=>7,YeAttack.Dust=>2,
            YeAttack.SeedCannon=>2,YeAttack.NoRegret=>3,YeAttack.NeverAbandon=>3,YeAttack.Memory=>4,
            YeAttack.StarFlash=>3,YeAttack.VineStrike=>2,YeAttack.Heart=>2,YeAttack.LeafSunlight=>5,
            YeAttack.MoonFall=>10,_=>0};
        if(damageUpgrade!=0) DynamicVars.Damage.UpgradeValueBy(damageUpgrade);
        if(kind is YeAttack.QuietRain or YeAttack.LifeSiphon or YeAttack.Heart) EnergyCost.UpgradeBy(-1);
        if(kind==YeAttack.Twitch) RemoveKeyword(CardKeyword.Exhaust);
        if(kind==YeAttack.Restart) RemoveKeyword(CardKeyword.Ethereal);
        if(kind is YeAttack.Wildfire or YeAttack.TimeFlower) AddKeyword(CardKeyword.Retain);
    }
}
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_CAI_YE_CHUN_FENG")]
public sealed class YeCutSpring():YeHuiLingAttack(0,CardRarity.Uncommon,YeAttack.CutSpring,0);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_ZHAI_HUA_DA_WU")]
public sealed class YePluck():YeHuiLingAttack(1,CardRarity.Uncommon,YeAttack.Pluck,0,TargetType.Self);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_RUN_WU_WU_SHENG")]
public sealed class YeQuietRain():YeHuiLingAttack(2,CardRarity.Rare,YeAttack.QuietRain,6);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_CHOU_ZHI")]
public sealed class YeBranch():YeHuiLingAttack(2,CardRarity.Common,YeAttack.Branch,12);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_TENG_JIAO")]
public sealed class YeVineGrip():YeHuiLingAttack(4,CardRarity.Common,YeAttack.VineGrip,10);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_SHENG_MING_HONG_XI")]
public sealed class YeLifeSiphon():YeHuiLingAttack(1,CardRarity.Ancient,YeAttack.LifeSiphon,18);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_GEN_ZHI")]
public sealed class YeRoot():YeHuiLingAttack(1,CardRarity.Common,YeAttack.Root,6);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_YANG_CHEN")]
public sealed class YeDust():YeHuiLingAttack(1,CardRarity.Common,YeAttack.Dust,8,TargetType.AllEnemies);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_ZHONG_ZI_PAO")]
public sealed class YeSeedCannon():YeHuiLingAttack(1,CardRarity.Common,YeAttack.SeedCannon,3);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_WU_KUI")]
public sealed class YeNoRegret():YeHuiLingAttack(1,CardRarity.Common,YeAttack.NoRegret,9);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_BU_QI")]
public sealed class YeNeverAbandon():YeHuiLingAttack(1,CardRarity.Common,YeAttack.NeverAbandon,7,TargetType.AllEnemies);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_SHAN_HUO")]
public sealed class YeWildfire():YeHuiLingAttack(2,CardRarity.Rare,YeAttack.Wildfire,0,TargetType.AllEnemies);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_HUI_YI")]
public sealed class YeMemory():YeHuiLingAttack(1,CardRarity.Rare,YeAttack.Memory,8);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_CHONG_KAI")]
public sealed class YeRestart():YeHuiLingAttack(1,CardRarity.Uncommon,YeAttack.Restart,0,TargetType.Self);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_XING_SHAN")]
public sealed class YeStarFlash():YeHuiLingAttack(1,CardRarity.Uncommon,YeAttack.StarFlash,7);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_LIAN_CHOU_DAI_DA")]
public sealed class YeVineStrike():YeHuiLingAttack(1,CardRarity.Uncommon,YeAttack.VineStrike,9);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_CHOU_DONG")]
public sealed class YeTwitch():YeHuiLingAttack(0,CardRarity.Common,YeAttack.Twitch,0,TargetType.Self);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_YUN_CANG_YU_XIN")]
public sealed class YeHeart():YeHuiLingAttack(3,CardRarity.Rare,YeAttack.Heart,6);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_YE_JIAN_SA_XIA_DE_YANG_GUANG")]
public sealed class YeLeafSunlight():YeHuiLingAttack(1,CardRarity.Rare,YeAttack.LeafSunlight,10,TargetType.AllEnemies);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_SHI_ZHONG_HUA")]
public sealed class YeTimeFlower():YeHuiLingAttack(7,CardRarity.Rare,YeAttack.TimeFlower,28,TargetType.AllEnemies);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_YUE_YE_LUO")]
public sealed class YeMoonFall():YeHuiLingAttack(3,CardRarity.Rare,YeAttack.MoonFall,30);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_CHEN_FENG_DAI_QI")]
public sealed class YeMorningWind():YeHuiLingAttack(0,CardRarity.Rare,YeAttack.MorningWind,0);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_YU_SHAN_YUE_HU_XI")]
public sealed class YeMountainBreath():YeHuiLingAttack(0,CardRarity.Uncommon,YeAttack.MountainBreath,1);
[BaseLib.Utils.Attributes.CustomID("SNOWFALLENMOD-YE_HUI_LING_HE_FENG_MU_YU")]
public sealed class YeGentleRain():YeHuiLingAttack(1,CardRarity.Uncommon,YeAttack.GentleRain,0);

#pragma warning restore STS001
