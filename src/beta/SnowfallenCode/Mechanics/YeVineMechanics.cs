#nullable enable
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Entities.UI;
using MegaCrit.Sts2.Core.ValueProps;
using SnowfallenMod.SnowfallenCode.Powers;

namespace SnowfallenMod.SnowfallenCode.Mechanics;

public sealed class YeVineUnit : MonsterModel
{
    [SavedProperty] public int ConfiguredHp {get;set;}=8;
    [SavedProperty] public int AttackDamage {get;set;}=3;
    [SavedProperty] public int SummonOrder {get;set;}
    [SavedProperty] public bool DebuffIntercepted {get;set;}
    [SavedProperty] public bool IsParasite {get;set;}
    public override int MinInitialHp=>ConfiguredHp;
    public override int MaxInitialHp=>ConfiguredHp;
    protected override string VisualsPath=>SceneHelper.GetScenePath("creature_visuals/chomper");
    public override LocString Title=>new("monsters","YE_VINE_UNIT.name");
    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var attack=new SingleAttackIntent(()=>AttackDamage);
        var idle=IsParasite
            ?new MoveState("YE_VINE_WAIT",_=>Task.CompletedTask,attack)
            :new MoveState("YE_VINE_WAIT",_=>Task.CompletedTask,attack,new DefendIntent());
        idle.FollowUpState=idle;
        return new MonsterMoveStateMachine([idle],idle);
    }
    public override CreatureAnimator GenerateAnimator(MegaSprite controller)
    {
        var idle=new AnimState("idle_loop",true);
        var animator=new CreatureAnimator(idle,controller);
        animator.AddAnyState("Idle",idle);
        animator.AddAnyState("Hit",new AnimState("hurt"){NextState=idle});
        animator.AddAnyState("Attack",new AnimState("attack"){NextState=idle});
        animator.AddAnyState("Dead",new AnimState("die"));
        return animator;
    }
}

public static class YeVineMechanics
{
    public static YeVineUnit? Replacement(IReadOnlyList<YeVineUnit> ordered,int capacity)
        =>ordered.Count>=capacity?ordered.LastOrDefault(v=>!v.IsParasite):null;
    public static List<YeVineUnit> Units(Player owner)=>owner.PlayerCombatState?.Pets
        .Where(c=>c.IsAlive && c.Monster is YeVineUnit).Select(c=>(YeVineUnit)c.Monster!)
        .OrderByDescending(v=>v.SummonOrder).ToList()??[];
    public static async Task Summon(PlayerChoiceContext ctx,Player owner,CardModel? source,int hp,Creature? parasiteEnemy=null,int attack=3)
    {
        var state=owner.Creature.CombatState;
        if(state is null || owner.Creature.IsDead) return;
        await HarvestMechanics.Ensure(ctx,owner,source);
        var old=Units(owner);
        int capacity=HarvestRules.VineSlots+YeAbilityMechanics.Amount<YeVineCapacityPower>(owner);
        var replaced=Replacement(old,capacity);
        if(old.Count>=capacity && replaced is null)return;
        int damage=replaced?.Creature.MaxHp??0, block=replaced?.Creature.CurrentHp??0;
        int order=old.Select(v=>v.SummonOrder).DefaultIfEmpty(0).Max()+1;
        // Remove the old pet before adding the new one, but snapshot replacement rewards first.
        if(replaced is not null) await CreatureCmd.Kill(replaced.Creature,force:true);
        var model=(YeVineUnit)ModelDb.Monster<YeVineUnit>().ToMutable();
        model.ConfiguredHp=Math.Max(1,hp); model.SummonOrder=order;
        model.AttackDamage=attack;
        model.IsParasite=parasiteEnemy is not null;
        var creature=state.CreateCreature(model,owner.Creature.Side,null);
        await PlayerCmd.AddPet(creature,owner);
        if(parasiteEnemy is not null)
        {
            await PowerCmd.Apply<DieForYouPower>(ctx,creature,1,owner.Creature,source);
            var link=await PowerCmd.Apply<YeParasiteLinkPower>(ctx,creature,1,owner.Creature,source);
            if(link is not null && parasiteEnemy.CombatId.HasValue)link.EnemyId=unchecked((int)parasiteEnemy.CombatId.Value);
        }
        if(damage>0)
        {
            await CreatureCmd.Damage(ctx,state.HittableEnemies.ToArray(),damage,ValueProp.Unpowered,owner.Creature,source,null);
            foreach(var ally in state.Allies.Where(c=>c.IsAlive).Distinct())
                await CreatureCmd.GainBlock(ally,block,ValueProp.Unpowered,null);
        }
        RefreshDisplay(owner);
    }
    public static void RefreshDisplay(Player player)
    {
        var room=NCombatRoom.Instance;
        if(room is null) return;
        var nodes=Units(player).Select(v=>room.GetCreatureNode(v.Creature)).Where(n=>n is not null).ToArray();
        var positions=nodes.Select(n=>n!.Position).OrderBy(p=>p.X).ToArray();
        for(int i=0;i<nodes.Length;i++)
        {
            var node=nodes[i]!;
            node.Position=positions[i];
            var display=node.GetNodeOrNull<NCreatureStateDisplay>("%HealthBar");
            display?.AnimateIn(HealthBarAnimMode.FromHidden);
            display?.GetNodeOrNull<NHealthBar>("%HealthBar")?.RefreshValues();
            var powers=display?.GetNodeOrNull<NPowerContainer>("%PowerContainer");
            if(powers is not null) powers.Visible=true;
        }
    }
    public static async Task<int> AttackAll(PlayerChoiceContext ctx,Player player)
    {
        int actual=0;
        RefreshDisplay(player);
        foreach(var vine in Units(player))
        {
            var enemies=player.Creature.CombatState?.HittableEnemies;
            if(enemies is null || enemies.Count==0 || vine.Creature.IsDead) break;
            var target=player.RunState.Rng.CombatTargets.NextItem(enemies);
            if(target is not null)
            {
                var victims=YeAbilityMechanics.Amount<YeFlockPower>(player)>0?enemies.ToArray():new[]{target};
                var results=await CreatureCmd.Damage(ctx,victims,vine.AttackDamage,ValueProp.Move,vine.Creature,null,null);
                actual+=results.Sum(r=>Math.Max(0,r.UnblockedDamage-r.OverkillDamage));
            }
        }
        return actual;
    }
    public static async Task GrantEndTurnBlock(Player player)
    {
        int block=Units(player).Where(v=>!v.IsParasite).Sum(v=>v.Creature.CurrentHp/2);
        if(block>0 && player.Creature.IsAlive)
            await CreatureCmd.GainBlock(player.Creature,block,ValueProp.Unpowered,null);
    }

    public static async Task TransferDebuffs(PlayerChoiceContext ctx,Creature from,Creature to,CardModel source)
    {
        foreach(var power in from.Powers.Where(p=>p.Type==MegaCrit.Sts2.Core.Entities.Powers.PowerType.Debuff).ToArray())
        {
            decimal amount=power.Amount;
            var copy=(PowerModel)power.ClonePreservingMutability();
            await PowerCmd.Apply(ctx,copy,to,amount,from,source);
            // Leave an untransferable debuff on its original owner.
            if(to.Powers.Any(p=>p.Id==power.Id)) await PowerCmd.Remove(power);
            if(power is MegaCrit.Sts2.Core.Models.Powers.StrengthPower && amount<0 &&
                from.Powers.OfType<YeRestoreStrengthPower>().FirstOrDefault() is {} restore)
            {
                var existing=to.Powers.OfType<YeRestoreStrengthPower>().FirstOrDefault();
                string previous=existing?.Restores??"[]";
                var moved=await PowerCmd.Apply<YeRestoreStrengthPower>(ctx,to,restore.Amount,from,source);
                if(moved is not null)
                {
                    var records=System.Text.Json.JsonSerializer.Deserialize<List<YeStrengthRestore>>(previous)??[];
                    records.AddRange(System.Text.Json.JsonSerializer.Deserialize<List<YeStrengthRestore>>(restore.Restores)??[]);
                    moved.Restores=System.Text.Json.JsonSerializer.Serialize(records);
                    await PowerCmd.Remove(restore);
                }
            }
        }
    }
}
