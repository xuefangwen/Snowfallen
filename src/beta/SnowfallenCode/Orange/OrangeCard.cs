#pragma warning disable STS001
#nullable enable
using System.Text.Json;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using SnowfallenMod.SnowfallenCode.Cards;
using SnowfallenMod.SnowfallenCode.Powers;

namespace SnowfallenMod.SnowfallenCode.Orange;

[Pool(typeof(OrangeCardPool))]
public abstract class OrangeCard(int group,int index,int cost,CardRarity rarity,TargetType target)
    : YeHuiLingCard(cost,group==0?CardType.Attack:group==3?CardType.Power:CardType.Skill,rarity,target)
{
    public int Group=>group;
    public int Index=>index;
    [SavedProperty] public int LockedFace {get;set;}
    [SavedProperty] public bool LockedBoth {get;set;}
    [SavedProperty] public int LockedGroups {get;set;}=1;
    [SavedProperty] public int TossDamage {get;set;}
    public void SyncTossDamage(int tosses)
    {
        if(group!=0 || index!=17)return;
        int bonus=tosses*(2+U);DynamicVars.Damage.BaseValue+=bonus-TossDamage;TossDamage=bonus;
    }
    public override Task AfterCardEnteredCombat(CardModel card)
    {
        if(card==this && group==0 && index==17)SyncTossDamage(Owner.Creature.Powers.OfType<OrangeTracker>().FirstOrDefault()?.Tosses??0);
        return Task.CompletedTask;
    }
    public bool TossCard => group==2 && index!=16 || group==0 && index is 1 or 4 or 5 or 10 or 12 or 13 or 14 or 22 or 25 or 26
        || group==1 && index is 1 or 7 or 8 or 15 or 17 or 18 or 30;
    [SavedProperty] public int CostTosses {get;set;}
    [SavedProperty] public int TrapUses {get;set;}
    internal void RefreshBleedCost()=>InvokeEnergyCostChanged();
    public void RefreshTossCost(){if(group==1 && index==26){CostTosses++;InvokeEnergyCostChanged();}}
    public override bool TryModifyEnergyCostInCombat(CardModel card,decimal originalCost,out decimal modifiedCost)
    {
        modifiedCost=originalCost;
        if(card!=this)return false;
        if(group==1 && index==26)modifiedCost=Math.Max(0,originalCost-CostTosses);
        if(this is OrangeA20 && IsMutable)modifiedCost=Math.Max(0,originalCost-OrangeV11.BleedCount(Owner));
        if(group==1 && index==4)modifiedCost=originalCost+TrapUses;
        return modifiedCost!=originalCost;
    }
    private int U=>IsUpgraded?1:0;
    public override bool GainsBlock=>group==1 && index==29 || OrangeCardData.Blocks(group,index,false).Length>0 || OrangeCardData.Blocks(group,index,true).Length>0;
    public override CardMultiplayerConstraint MultiplayerConstraint=>group==1 && index is 24 or 25?CardMultiplayerConstraint.MultiplayerOnly:CardMultiplayerConstraint.None;
    protected override IEnumerable<DynamicVar> CanonicalVars=>OrangeCardData.Vars(group,index);
    protected override IEnumerable<IHoverTip> ExtraHoverTips
    {
        get
        {
            foreach(var tip in base.ExtraHoverTips)yield return tip;
            if(TossCard)yield return new HoverTip(
                new LocString("cards","SNOWFALLENMOD-CHENG_ZI_PAO_YING_BI.title"),
                new LocString("cards","SNOWFALLENMOD-CHENG_ZI_PAO_YING_BI.description"));
            string body=new LocString("cards",Id.Entry+(IsUpgraded?".upgraded":".base")).GetRawText();
            if(body.Contains("流血"))yield return HoverTipFactory.FromPower<OrangeBleed>();
            if(body.Contains("破绽"))yield return HoverTipFactory.FromPower<OrangeBreach>();
            if(body.Contains("临时抵御"))yield return HoverTipFactory.FromPower<OrangeTemporaryResist>();
            else if(body.Contains("抵御"))yield return HoverTipFactory.FromPower<OrangeResist>();
            if(body.Contains("悬赏"))yield return HoverTipFactory.FromPower<OrangeBounty>();
            if(body.Contains("再生"))yield return HoverTipFactory.FromPower<RegenPower>();
            if(body.Contains("凝霜"))yield return HoverTipFactory.FromPower<FrostPower>();
            if(body.Contains("过云"))yield return HoverTipFactory.FromPower<OverCloudPower>();
            if(body.Contains("铭黄"))yield return HoverTipFactory.FromPower<MingHuangPower>();
            if(body.Contains("虚弱"))yield return HoverTipFactory.FromPower<WeakPower>();
            if(body.Contains("易伤"))yield return HoverTipFactory.FromPower<VulnerablePower>();
            if(body.Contains("活力"))yield return HoverTipFactory.FromPower<VigorPower>();
            if(body.Contains("无实体"))yield return HoverTipFactory.FromPower<IntangiblePower>();
            if(body.Contains("覆甲"))yield return HoverTipFactory.FromPower<PlatingPower>();
        }
    }
    public override bool CanBeGeneratedInCombat=>group!=2 && this is not OrangeS30;
    public override bool CanBeGeneratedByModifiers=>CanBeGeneratedInCombat;
    public override HashSet<CardKeyword> CanonicalKeywords => group==2?
        index is 14 or 16 or 19?[CardKeyword.Exhaust,CardKeyword.Retain]:[CardKeyword.Exhaust]:
        this is OrangeS30?[CardKeyword.Exhaust,CardKeyword.Innate]:
        group==1 && index is 16 or 20 or 24 or 25?[CardKeyword.Exhaust]:[];
    protected override HashSet<CardTag> CanonicalTags=>group==0 && index==0?[CardTag.Strike]:group==1 && index==0?[CardTag.Defend]:[];
    protected override bool IsPlayable=>!(group==1 && index==10) || !IsMutable || Owner.Creature.CombatState?.HittableEnemies.Any(e=>OrangeMechanics.Amount<OrangeBleed>(e)>0)==true;
    protected override void AddExtraArgsToDescription(LocString text)
    {
        base.AddExtraArgsToDescription(text);
        var effect=new LocString("cards",Id.Entry+(IsUpgraded?".upgraded":".base"));
        DynamicVars.AddTo(effect);
        text.Add("Effect",effect.GetFormattedText());
        if(TossCard)text.Add("CoinTossKeyword",new LocString("cards","SNOWFALLENMOD-CHENG_ZI_PAO_YING_BI.title").GetFormattedText());
    }
    protected override void OnUpgrade()
    {
        OrangeCardData.Upgrade(this,group,index);
        if(group==0 && index==17 && IsMutable && Owner is not null)SyncTossDamage(Owner.Creature.Powers.OfType<OrangeTracker>().FirstOrDefault()?.Tosses??0);
        if(group==3 && index is 1 or 2 or 8 or 10 or 11 or 12)EnergyCost.UpgradeBy(-1);
        if(this is OrangeC18 || group==1 && index==14 || group==3 && index==4)AddKeyword(CardKeyword.Retain);
        if(group==3 && index is 7 or 9 or 14)AddKeyword(CardKeyword.Innate);
    }
    protected override async Task OnPlay(PlayerChoiceContext ctx,CardPlay play)
    {
        var p=Owner;var self=p.Creature;var enemy=play.Target;
        var t=await OrangeMechanics.Ensure(ctx,p,this);
        bool End()=>CombatManager.Instance.IsOverOrEnding || self.IsDead;
        Creature[] Enemies()=>CombatState!.HittableEnemies.ToArray();
        async Task Buff<T>(int n,Creature? c=null)where T:PowerModel=>await OrangeMechanics.Apply<T>(ctx,c??self,n,p,this);
        async Task Block(int n)=>await CreatureCmd.GainBlock(self,OrangeCardData.Resolve(this,group,index,n,false),ValueProp.Move,play);
        async Task Draw(int n=1)=>await CardPileCmd.Draw(ctx,n,p);
        async Task Bleed(int n,Creature? c=null)=>await OrangeMechanics.Bleed(ctx,c??enemy!,n,p,this);
        async Task Breach(int n,Creature? c=null)=>await OrangeMechanics.Break(ctx,c??enemy!,n,p,this);
        async Task Hit(int n,int count=1,bool all=false,int bleed=0,int breach=0)
        {
            for(int k=0;k<count && !End();k++)
            {
                var targets=all?Enemies():enemy is {IsAlive:true}?new[]{enemy}:[];
                if(targets.Length==0)break;
                var command=DamageCmd.Attack(OrangeCardData.Resolve(this,group,index,n,true)).FromCard(this,play);
                if(all)command.TargetingAllOpponents(CombatState!);else command.Targeting(enemy!);
                await command.Execute(ctx);
                if(bleed>0)await OrangeMechanics.BleedMany(ctx,targets,bleed,p,this);
                foreach(var e in targets.Where(e=>e.IsAlive))if(breach>0)await Breach(breach,e);
            }
        }
        async Task AllBuff<T>(int n)where T:PowerModel {if(typeof(T)==typeof(OrangeBleed))await OrangeMechanics.BleedMany(ctx,Enemies(),n,p,this);else foreach(var e in Enemies())await Buff<T>(n,e);}
        Task Bounty(Creature e)=>OrangeMechanics.Bounty(ctx,p,e,1,this);
        // Lock the next card, not each separate toss. Extra groups repeat the complete card effect.
        bool eligible=TossCard && !(group==1 && index==18 && !(t.LostGold || t.GainedBleed));
        if(play.IsFirstInSeries)
        {
            LockedFace=eligible?t.ForcedFace:0;LockedBoth=eligible && t.FateBoth;LockedGroups=1;
            if(eligible){t.ForcedFace=0;t.FateBoth=false;if(t.Doubles>0){t.Doubles--;LockedGroups=2;}}
            await t.SyncCoinBuffs(ctx);
        }
        if(play.IsFirstInSeries && group==1 && index==26){CostTosses=0;InvokeEnergyCostChanged();}
        if(group==1 && index==4){TrapUses++;InvokeEnergyCostChanged();}
        int forced=LockedFace;bool both=LockedBoth || group==1 && index==15 && OrangeMechanics.Amount<OrangeBleed>(self)>=5;int groups=LockedGroups;
        for(int g=0;g<groups && !End();g++)
        {
            if(this is OrangeS30){await OrangeV11.Roll(ctx,this,g==0?forced:0,g==0 && both);continue;}
            bool doToss=TossCard && !(group==0 && index==25) && !(group==1 && index==18 && !(t.LostGold || t.GainedBleed));
            int face=doToss?await OrangeMechanics.Toss(ctx,p,this,forced,both):0;
            bool heads=(face&1)!=0,tails=(face&2)!=0;
            if(this is OrangeC18)
            {
                var history=t.PlayHistory.ToArray();
                if(heads)await OrangeV11.Replay(ctx,p,history,true);
                if(tails)await OrangeV11.Replay(ctx,p,history,false);
                continue;
            }
            if(this is OrangeC19)
            {
                if(heads)await OrangeV11.ConvertHand(ctx,this,3+U);
                if(tails){await AllBuff<OrangeBleed>(5);if(U>0)foreach(var e in Enemies())await Breach(1,e);}
                continue;
            }
            if(group==0)
            {
                switch(index)
                {
                    case 0:await Hit(6+3*U);break;
                    case 1:
                        if(heads){await Buff<VulnerablePower>(1+U,enemy);await Hit(9+U);}
                        if(tails){await Buff<WeakPower>(1+U,enemy);await Hit(9+U);}break;
                    case 2:await Hit(8);if(enemy is {IsAlive:true} && OrangeMechanics.Amount<OrangeBreach>(enemy)>=3-U)await OrangeMechanics.Coins(p,2,U>0);break;
                    case 3:await Hit(9);await OrangeMechanics.Coins(p,1,U>0);break;
                    case 4: // The workbook's fifth named card is 押注一击; indices are zero based.
                        if(heads){await Hit(7);await OrangeMechanics.Coins(p,1,U>0);}if(tails){await Hit(7);await Bleed(2);}break;
                    case 5:await Hit(2+U,3,true);if(heads)await OrangeMechanics.UpgradeRandom(p,PileType.Hand);if(tails){var h=OrangeMechanics.Hand(p);if(h.Count>0)await CardCmd.Discard(ctx,p.RunState.Rng.CombatCardGeneration.NextItem(h)!);}break;
                    case 6:if(await OrangeMechanics.Pay(p,5))await Hit(12+3*U);break;
                    case 7:await Hit(6+2*U,2,true);foreach(var e in Enemies())await Breach(1+U,e);break;
                    case 8:await Hit(9+3*U);if(U>0 || await OrangeMechanics.ConsumeCoin(ctx,this))await Breach(1);break;
                    case 9:await Hit(9+U);await Bleed(2+U);break;
                    case 10:if(heads){await Hit(8+2*U);if(await OrangeMechanics.ConsumeCoin(ctx,this))await Draw(1+U);}if(tails){await Hit(5);await Buff<VigorPower>(3+2*U);if(U==0 && await OrangeMechanics.ConsumeCoin(ctx,this))await Bleed(2);}break;
                    case 11:await Hit(7+2*U);if(enemy is {IsAlive:true} && OrangeMechanics.Amount<OrangeBleed>(enemy)>0)await Hit(OrangeMechanics.Amount<OrangeBleed>(enemy)/2);break;
                    case 12:if(heads){await Draw();await Hit(7+U,all:true);}if(tails){await Draw();await Hit(3+U,2,true);}break;
                    case 13:if(heads){await Hit(9+U);await Buff<OrangeResist>(2+U);}if(tails)await Hit(4+U,2,bleed:1);break;
                    case 14:if(heads){await Hit(13+2*U);await Bleed(3-U,self);}if(tails){await Hit(11+U);await Bleed(1+U);}break;
                    case 15:int n=Enemies().Length;await Hit(9,all:true);await OrangeMechanics.Coins(p,n,U>0);break;
                    case 16:await Hit(20);await OrangeMechanics.Coins(p,3,U>0);break;
                    case 17:await Hit((int)DynamicVars.Damage.BaseValue);break;
                    case 18:
                        await Hit(4,3+U,true);
                        await AllBuff<OrangeBleed>(1+U);
                        int resist=OrangeMechanics.Amount<OrangeResist>(self);
                        await OrangeMechanics.RemoveLayers(ctx,self,typeof(OrangeResist),2);
                        var hand=OrangeMechanics.Hand(p);
                        if(resist!=1 && hand.Count>0)await CardCmd.Exhaust(ctx,p.RunState.Rng.CombatCardGeneration.NextItem(hand)!);
                        await OrangeMechanics.Coins(p,1);
                        break;
                    case 19:await Hit(1,2,bleed:U);if(U==0)await Bleed(1);await Draw();break;
                    case 20:await Hit(1+U,6,true,1);if(U>0)await Buff<OrangeResist>(3);break;
                    case 21:await Hit(7+2*U,2,breach:U);if(U==0 && enemy is {IsAlive:true})await Breach(1);break;
                    case 22:bool existing=enemy is not null && OrangeMechanics.Amount<OrangeBreach>(enemy)>0;bool bloody=enemy is not null && OrangeMechanics.Amount<OrangeBleed>(enemy)>0;if(heads){await Hit(9);await Breach(1+(existing?1+U:0));}if(tails){await Hit(12);await Bleed(2+(bloody?2+2*U:0));}break;
                    case 23:await Hit(10+2*U);break;
                    case 24:await Hit(6+2*U,2);if(await OrangeMechanics.ConsumeCoin(ctx,this)){t.Doubles++;await t.SyncCoinBuffs(ctx);}break;
                    case 25:for(int i=0;i<5+U && !End();i++){int f=await OrangeMechanics.Toss(ctx,p,this,forced,both);if((f&1)!=0)await Hit(1<<(4+U-i));}break;
                    case 26:if(heads){await AllBuff<VulnerablePower>(2+U);await Hit(4+2*U,2,true);}if(tails){await AllBuff<WeakPower>(2+U);await Hit(4+2*U,2,true);}break;
                    case 27:await Hit(10+U);await Bleed(2-U,self);break;
                    case 28:await Hit(3+U,2);if(enemy is {IsAlive:true}){if(U==0)await Bleed(2);await OrangeMechanics.TransferBleed(ctx,p,enemy,3+U);}break;
                }
            }
            else if(group==1)
            {
                switch(index)
                {
                    case 0:await Block(5+3*U);break;
                    case 1:
                        await Draw();await CreatureCmd.Heal(self,2+U);
                        if(OrangeFateCoin.Find(p) is OrangeBlessedCoin)t.FateBoth=true;
                        else if(heads && tails)t.FateBoth=true;
                        else t.ForcedFace=heads?1:2;
                        await t.SyncCoinBuffs(ctx);
                        if(U>0){if(heads)await Buff<VigorPower>(3);if(tails)await Buff<DrawCardsNextTurnPower>(1);}break;
                    case 2:await Block(7+U);await OrangeMechanics.Coins(p,1+U);break;
                    case 3:await Block(6+3*U);await Buff<EnergyNextTurnPower>(1);foreach(var e in Enemies())await Breach(1,e);break;
                    case 4:await AllBuff<OrangeBleed>(5);if(U>0)foreach(var e in Enemies())await Breach(1,e);await Draw(2);break;
                    case 5:await CreatureCmd.Heal(self,4+U);await Bleed(5-2*U,self);await Draw();if(await OrangeMechanics.Pay(p,5))await PlayerCmd.GainEnergy(1,p);break;
                    case 6:await Block(7+U);if(await OrangeMechanics.Pay(p,3-U))await Block(5+U);break;
                    case 7:if(heads)await OrangeMechanics.Coins(p,2,U>0);if(tails){await Buff<OrangeResist>(2+(U>0 && OrangeMechanics.Amount<OrangeBleed>(self)>0?2:0));await Draw();}break;
                    case 8:if(heads){await Block(2+2*U);await OrangeMechanics.Coins(p,1,U>0);}if(tails){var es=Enemies();if(es.Length>0){var e=p.RunState.Rng.CombatTargets.NextItem(es)!;await Breach(1+(U>0 && OrangeMechanics.Amount<OrangeBreach>(e)>=2?1:0),e);}}break;
                    case 9:await Block(3+2*U);var offers=Enumerable.Range(0,3).Select(_=>OrangeMechanics.MakeCoin(p)).ToArray();var selected=await OrangeMechanics.Select(ctx,this,offers,true);foreach(var offer in offers.Where(c=>c!=selected))offer.RemoveFromState();if(selected is not null)await CardPileCmd.AddGeneratedCardToCombat(selected,PileType.Hand,p);break;
                    case 10:if(enemy is not null && OrangeMechanics.Amount<OrangeBleed>(enemy)>0){await Bleed(2);await Block(3+2*U);}break;
                    case 11:await Block(8+2*U);await OrangeMechanics.Cleanse(ctx,p,self,PowerType.Debuff,1);await Buff<EnergyNextTurnPower>(1);await Buff<OrangeTreasureNext>(1+U);break;
                    case 12:await Block(7+2*U+(t.TurnTosses>0?3+2*U:0));await Bleed(2,self);await Buff<OrangeResist>(2);break;
                    case 13:await Block(12+2*U);await OrangeMechanics.Coins(p,2+U);break;
                    case 14:await OrangeMechanics.Transform(ctx,this,PileType.Hand);await OrangeMechanics.Transform(ctx,this,PileType.Draw);break;
                    case 15:if(heads){await Buff<RegenPower>(3+U);await Buff<OrangeResist>(2);}if(tails){await CreatureCmd.Heal(self,4+U);await Block(4+U);}break;
                    case 16:await Bleed(3+U);if(enemy is {IsAlive:true})await Bounty(enemy);await Block(3);break;
                    case 17:if(heads && await OrangeMechanics.Pay(p,10))await Buff<IntangiblePower>(1);if(tails){await Block(10+2*U);await Bleed(3-2*U,self);}break;
                    case 18:if(t.LostGold || t.GainedBleed){if(heads){await Buff<EnergyNextTurnPower>(1+U);await Buff<DrawCardsNextTurnPower>(1);}if(tails)await AllBuff<OrangeBleed>(3+2*U); }break;
                    case 19:await Bleed(8-2*U,self);await AllBuff<OrangeBleed>(8+2*U);if(await OrangeMechanics.Pay(p,20-5*U))await Buff<ExtraTurnPower>(1);PlayerCmd.EndTurn(p,false);break;
                    case 20:if(await OrangeMechanics.Pay(p,25-5*U)){var targets=Enemies();if(targets.Length>0)OrangeV11.CountBleed(p);foreach(var e in targets){await Buff<WeakPower>(2+U,e);await Buff<VulnerablePower>(2,e);await OrangeMechanics.Apply<OrangeBleed>(ctx,e,3+2*U,p,this);await Bounty(e);await Breach(1,e);}}if(await OrangeMechanics.Pay(p,15-5*U)){await Buff<OrangeResist>(3);await Buff<PlatingPower>(3);}break;
                    case 21:foreach(var e in Enemies())await Breach(1+U,e);await Block(10+2*U);await OrangeMechanics.Coins(p,1);break;
                    case 22:await Block(6+2*U+(t.TurnTosses>0?4+U:0));break;
                    case 23:await Block(10+2*U);await Buff<OrangeResist>(2);if(t.TurnTosses>0)await Buff<OrangeNextBlock>(4+U);break;
                    case 24:foreach(var ally in CombatState!.Players)await OrangeMechanics.Coins(ally,2+U);break;
                    case 25:foreach(var ally in CombatState!.Players)await OrangeMechanics.Coins(ally,2,U>0,14);break;
                    case 26:await Block(10+2*U);await OrangeMechanics.Coins(p,1+U);await Draw();break;
                    case 27:await Block(8+2*U);await Bleed(2-U,self);await Buff<OrangeTemporaryResist>(3);break;
                    case 28:await Block(8+2*U);await OrangeMechanics.BleedMany(ctx,Enemies().Where(e=>e.Monster?.NextMove.Intents.Any(i=>i is AttackIntent)==true),2+U,p,this);break;
                    case 29:int total=CombatState!.Creatures.Where(c=>c.IsAlive).Sum(c=>OrangeMechanics.Amount<OrangeBleed>(c));await CreatureCmd.GainBlock(self,total,ValueProp.Move,play);await OrangeMechanics.RemoveLayers(ctx,self,typeof(OrangeBleed),int.MaxValue);break;
                }
            }
            else if(group==2)
            {
                switch(index)
                {
                    case 0:if(heads)await Block(3+U);if(tails)await Draw();break;
                    case 1:if(heads)await Buff<FrostPower>(3+2*U);if(tails)await Block(3+2*U);break;
                    case 2:if(heads)await AllBuff<OverCloudPower>(2+U);if(tails)await CreatureCmd.Damage(ctx,self,2-U,ValueProp.Unblockable|ValueProp.Unpowered,self,null,null);break;
                    case 3:if(heads)await Buff<WeakPower>(1+U);if(tails){var choices=ModelDb.CardPool<MegaCrit.Sts2.Core.Models.CardPools.ColorlessCardPool>().GetUnlockedCards(p.UnlockState,CardMultiplayerConstraint.None).Where(c=>c.CanBeGeneratedInCombat).ToArray();if(choices.Length>0){var c=CombatState!.CreateCard(p.RunState.Rng.CombatCardGeneration.NextItem(choices)!,p);if(U>0)CardCmd.Upgrade(c);await CardPileCmd.AddGeneratedCardToCombat(c,PileType.Hand,p);}}break;
                    case 4:if(heads)await Hit(2+U);if(tails)await Hit(2+U,all:true);break;
                    case 5:if(heads)await Bleed(3-U,self);if(tails)await Buff<OrangeResist>(1+U);break;
                    case 6:if(heads)await AllBuff<OrangeBleed>(2+U);if(tails)await Bleed(3-U,self);break;
                    case 7:if(heads)await OrangeMechanics.Coins(p,1+U);if(tails){var c=await OrangeMechanics.Select(ctx,this,OrangeMechanics.Hand(p).Where(c=>c is OrangeCard {Group:2}));if(c is not null)await CardPileCmd.AddGeneratedCardToCombat(c.CreateClone(),PileType.Hand,p);}break;
                    case 8:if(heads){await OrangeMechanics.RemoveLayers(ctx,self,typeof(OrangeBleed),2+U);await Buff<OrangeResist>(1);}if(tails){int removed=await OrangeMechanics.RemoveLayers(ctx,self,typeof(OrangeResist),2);await Buff<RegenPower>(U>0?2:removed);}break;
                    case 9:if(heads)await OrangeMechanics.Pay(p,5-2*U);if(tails)await Buff<RegenPower>(3);break;
                    case 10:if(heads)await AllBuff<VulnerablePower>(1+U);if(tails)await AllBuff<WeakPower>(1+U);break;
                    case 11:if(heads && await OrangeMechanics.Pay(p,3-2*U))await Buff<StrengthPower>(1);if(tails && await OrangeMechanics.Pay(p,3-2*U))await Buff<DexterityPower>(1);break;
                    case 12:if(heads)for(int i=0;i<3-U;i++)await CardPileCmd.AddGeneratedCardToCombat(CombatState!.CreateCard<Dazed>(p),PileType.Hand,p);if(tails && await OrangeMechanics.Pay(p,10-5*U) && enemy is {IsAlive:true})await CreatureCmd.Stun(enemy);break;
                    case 13:if(heads)await AllBuff<MingHuangPower>(2+U);if(tails)await AllBuff<WeakPower>(1+U);break;
                    case 14:if(await OrangeMechanics.Pay(p,5)){if(heads){await PlayerCmd.GainEnergy(1+U,p);await Draw();}if(tails){await Buff<EnergyNextTurnPower>(1);await Buff<DrawCardsNextTurnPower>(1+U);}}break;
                    case 15:if(heads)await CreatureCmd.Heal(self,2+U);if(tails){int removed=await OrangeMechanics.RemoveLayers(ctx,self,typeof(OrangeBleed),2+U);await Buff<RegenPower>(removed);}break;
                    case 16:await OrangeMechanics.Coins(p,2,U>0);break;
                    case 17:if(heads)await OrangeMechanics.Cleanse(ctx,p,self,PowerType.Debuff,1+U);if(tails){var es=Enemies();if(es.Length>0)await OrangeMechanics.Cleanse(ctx,p,p.RunState.Rng.CombatTargets.NextItem(es)!,PowerType.Buff,1+U);}break;
                }
            }
            else
            {
                switch(index)
                {
                    case 0:await Buff<OrangeCruel>(2+U);break;
                    case 1:await Buff<OrangeBloodthirst>(1);break;
                    case 2:await Buff<OrangeEaster>(1);foreach(var bounty in Enemies().SelectMany(e=>e.Powers.OfType<OrangeBounty>()))bounty.Bonus+=5*(int)bounty.Amount;break;
                    case 3:await Buff<OrangeInsight>(1);await Buff<OrangeInsightDraw>(1+U);break;
                    case 4:await Buff<OrangeScheme>(1);break;
                    case 5:await Buff<OrangeSurvival>(2+U);break;
                    case 6:await Buff<OrangeFunding>(1+U);break;
                    case 7:if(OrangeMechanics.Amount<OrangeStrategy>(self)==0)await Buff<OrangeStrategy>(1);foreach(var breach in Enemies().SelectMany(e=>e.Powers.OfType<OrangeBreach>()))breach.Threshold=3;break;
                    case 8:await Buff<OrangePlans>(1);break;
                    case 9:await Buff<OrangeMoney>(1);break;
                    case 10:await Buff<OrangeHunter>(1);foreach(var e in Enemies())await Bounty(e);break;
                    case 11:await Buff<OrangeReforge>(1);foreach(var c in p.PlayerCombatState!.AllCards.OfType<OrangeCard>().Where(c=>c.Group==2 && !c.IsUpgraded))CardCmd.Upgrade(c);break;
                    case 12:await Buff<OrangeLuck>(1);break;
                    case 13:await Buff<OrangeSerrated>(2+U);break;
                    case 14:await Buff<OrangeIntel>(1);break;
                }
            }
        }
    }
}
public sealed class OrangeNextBlock:OrangePower
{
    public override async Task AfterPlayerTurnStart(PlayerChoiceContext ctx,Player p)
    {if(p==Owner.Player){await CreatureCmd.GainBlock(Owner,Amount,ValueProp.Unpowered,null);await PowerCmd.Remove(this);}}
}
