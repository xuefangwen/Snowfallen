#nullable enable
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.ValueProps;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace SnowfallenMod.SnowfallenCode.Powers;

public class YeTemporaryDexterityPower:YeHuiLingPower
{
    public override PowerType Type=>PowerType.Buff;
    public override PowerStackType StackType=>PowerStackType.Counter;
    public override async Task AfterPlayerTurnStart(PlayerChoiceContext ctx,Player player)
    { if(player!=Owner.Player) return; await PowerCmd.Apply<DexterityPower>(ctx,Owner,-Amount,Owner,null); await PowerCmd.Remove(this); }
}
public class YeRestoreStrengthPower:YeHuiLingPower
{
    [SavedProperty] public string Restores {get;set;}="[]";
    public override PowerType Type=>PowerType.Buff;
    public override PowerStackType StackType=>PowerStackType.Counter;
    public override async Task AfterPlayerTurnStart(PlayerChoiceContext ctx,Player player)
    {
        var records=System.Text.Json.JsonSerializer.Deserialize<List<YeStrengthRestore>>(Restores)??[];
        var due=records.Where(r=>r.PlayerId==player.NetId.ToString() && player.PlayerCombatState!.TurnNumber>r.Turn).ToList();
        if(due.Count==0) return;
        await PowerCmd.Apply<StrengthPower>(ctx,Owner,due.Sum(r=>r.Amount),Owner,null);
        Restores=System.Text.Json.JsonSerializer.Serialize(records.Except(due));
        if(records.Count==due.Count) await PowerCmd.Remove(this);
        else await PowerCmd.ModifyAmount(ctx,this,-due.Sum(r=>r.Amount),Owner,null);
    }
    public static async Task ApplyLoss(PlayerChoiceContext ctx,Creature target,int amount,CardModel source)
    {
        // Only schedule the amount actually applied; Artifact must not turn the later restore into free Strength.
        var potential=new[]{target}.Concat(target.CombatState!.Players.SelectMany(p=>p.PlayerCombatState!.Pets))
            .Distinct().ToDictionary(c=>c,c=>c.Powers.OfType<StrengthPower>().FirstOrDefault()?.Amount??0);
        await PowerCmd.Apply<StrengthPower>(ctx,target,-amount,source.Owner.Creature,source);
        foreach(var pair in potential)
        {
            var actual=pair.Key.Powers.OfType<StrengthPower>().FirstOrDefault()?.Amount??0;
            decimal lost=Math.Max(0,pair.Value-actual);
            if(lost==0) continue;
            var power=await PowerCmd.Apply<YeRestoreStrengthPower>(ctx,pair.Key,lost,source.Owner.Creature,source);
            if(power is null) continue;
            var records=System.Text.Json.JsonSerializer.Deserialize<List<YeStrengthRestore>>(power.Restores)??[];
            records.Add(new(source.Owner.NetId.ToString(),source.Owner.PlayerCombatState!.TurnNumber,lost));
            power.Restores=System.Text.Json.JsonSerializer.Serialize(records);
        }
    }
}
public record YeStrengthRestore(string PlayerId,int Turn,decimal Amount);
public class YeFlightPower:YeHuiLingPower
{
    public override PowerType Type=>PowerType.Buff;
    public override PowerStackType StackType=>PowerStackType.Single;
    public override decimal ModifyDamageMultiplicative(Creature? target,decimal amount,ValueProp props,Creature? dealer,CardModel? source,CardPlay? play)
        =>target==Owner && props.IsPoweredAttack()?0.5m:1m;
    public override async Task AfterPlayerTurnStart(PlayerChoiceContext ctx,Player player)
    {if(player==Owner.Player) await PowerCmd.Remove(this);}
}
