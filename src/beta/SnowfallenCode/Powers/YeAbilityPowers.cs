#nullable enable
using System.Text.Json;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using SnowfallenMod.SnowfallenCode.Cards;
using SnowfallenMod.SnowfallenCode.Mechanics;

namespace SnowfallenMod.SnowfallenCode.Powers;

public abstract class YeAbilityPower:YeHuiLingPower
{
    public override PowerType Type=>PowerType.Buff;
    public override PowerStackType StackType=>PowerStackType.Counter;
}
public class YeVineCapacityPower:YeAbilityPower;
public class YeSpringAwakenPower:YeAbilityPower;
public class YeGrainRainPower:YeAbilityPower;
public class YeFlockPower:YeAbilityPower;
public class YeRegrowPower:YeAbilityPower;
public class YeSpreadPower:YeAbilityPower;
public class YeRenewPower:YeAbilityPower;
public class YeSpringGrassPower:YeAbilityPower;

// One saved counter per application; stacked cards never share their caps/progress.
public abstract class YeIndependentPower:YeAbilityPower
{
    [SavedProperty] public string Counters {get;set;}="[]";
    public List<int> ReadCounters()=>JsonSerializer.Deserialize<List<int>>(Counters)??[];
    public void AddCounter(int value) {var c=ReadCounters();c.Add(value);Counters=JsonSerializer.Serialize(c);}
    public void WriteCounters(List<int> values)=>Counters=JsonSerializer.Serialize(values);
}
public class YeLeafRootPower:YeIndependentPower
{
    public override Task BeforeSideTurnStart(PlayerChoiceContext ctx,CombatSide side,IReadOnlyList<Creature> participants,ICombatState state)
    {if(side==CombatSide.Player && participants.Contains(Owner)) WriteCounters(ReadCounters().Select(_=>0).ToList());return Task.CompletedTask;}
    public override async Task AfterCardPlayed(PlayerChoiceContext ctx,CardPlay play)
    {
        if(play.Card.Owner!=Owner.Player || play.Card is not (YeSprout or YeMaturePlant))return;
        var c=ReadCounters();int energy=0;
        for(int i=0;i<c.Count;i++)if(c[i]<3){c[i]++;energy++;}
        WriteCounters(c);
        if(energy>0)
        {
            await PlayerCmd.GainEnergy(energy,Owner.Player!);
            await CardPileCmd.Draw(ctx,energy,Owner.Player!);
        }
    }
}
public class YeGrainPower:YeIndependentPower
{
    // Negative encoding marks an upgraded instance: -1 means 0 progress, -12 means 11.
    public async Task Harvest(PlayerChoiceContext ctx)
    {
        var (block,turns)=Advance();
        if(block>0)await CreatureCmd.GainBlock(Owner,block,ValueProp.Unpowered,null);
        if(turns>0)await PowerCmd.Apply<ExtraTurnPower>(ctx,Owner,turns,Owner,null);
    }
    public (int Block,int Turns) Advance()
    {
        var values=ReadCounters();int block=0,turns=0;
        for(int i=0;i<values.Count;i++)
        {
            bool upgraded=values[i]<0;int n=(upgraded?-values[i]-1:values[i])+1;
            if(n%(upgraded?3:4)==0)block+=10;
            if(n==12){turns++;n=0;}
            values[i]=upgraded?-n-1:n;
        }
        WriteCounters(values);
        return (block,turns);
    }
}
public class YeColdSpringPower:YeAbilityPower
{
    [SavedProperty] public int EndBlock {get;set;}
    public override async Task BeforeSideTurnStart(PlayerChoiceContext ctx,CombatSide side,IReadOnlyList<Creature> participants,ICombatState state)
    {
        if(side!=CombatSide.Player || !participants.Contains(Owner))return;
        int n=EndBlock/3*(int)Amount;EndBlock=0;
        if(n<=0)return;
        await CreatureCmd.LoseBlock(ctx,Owner,Math.Min(Owner.Block,n),Owner);
        await FrostMechanics.Gain(ctx,Owner,n,Owner,null!);
    }
}
public class YeWoodStonePower:YeAbilityPower
{
    public override async Task AfterPowerAmountChanged(PlayerChoiceContext ctx,PowerModel power,decimal amount,Creature? applier,CardModel? source)
    {
        if(power is not FrostPower || power.Owner!=Owner || amount<=0 || Owner.Player is null)return;
        foreach(var v in YeVineMechanics.Units(Owner.Player))
            await FrostMechanics.Gain(ctx,v.Creature,amount*Amount,applier??Owner,source!);
    }
    public override async Task AfterBlockGained(Creature creature,decimal amount,ValueProp props,CardModel? source)
    {
        if(creature!=Owner || amount<=0 || Owner.Player is null)return;
        foreach(var v in YeVineMechanics.Units(Owner.Player))
            await CreatureCmd.GainBlock(v.Creature,amount*Amount,ValueProp.Unpowered,null);
    }
}
public class YeParasiteLinkPower:YeAbilityPower
{
    [SavedProperty] public int EnemyId {get;set;}=-1;
    public override async Task AfterDeath(PlayerChoiceContext ctx,Creature creature,CardModel? source,bool prevented,float length)
    {
        if(!prevented && creature.CombatId.HasValue && unchecked((int)creature.CombatId.Value)==EnemyId && Owner.IsAlive)
            await CreatureCmd.Kill(Owner,force:true);
    }
}
