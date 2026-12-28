#nullable enable
using System.Text.Json;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Entities.Players;

namespace SnowfallenMod.SnowfallenCode.Mechanics;

public static class YeAttackMechanics
{
    // 使用能力本身的显示定义，不依赖本机玩家身份，保证联机各端选择相同。
    public static bool IsVisiblePower(PowerModel power)=>(bool)(HarmonyLib.AccessTools.Property(power.GetType(),"IsVisibleInternal").GetValue(power)??false);
    public static async Task Swap(CardModel a,CardModel b)
    {
        var ap=a.Pile!;var bp=b.Pile!;
        int ai=ap.Cards.ToList().IndexOf(a),bi=bp.Cards.ToList().IndexOf(b);
        await CardPileCmd.Add(a,bp);await CardPileCmd.Add(b,ap);
        ap.RemoveInternal(b);ap.AddInternal(b,ai);
        bp.RemoveInternal(a);bp.AddInternal(a,bi);
    }
}

// 通过当前牌堆及位置存储引用，在读档后延迟恢复，避免保存原生对象引用。
public sealed record YeGrowthSlot(PileType Pile,int Index,int Count);
public sealed class YePendingGrowth
{
    private Dictionary<CardModel,int>? _cards;
    private string _saved="[]";
    public string Save()
    {
        if(_cards is null) return _saved;
        return JsonSerializer.Serialize(_cards.Where(p=>p.Key.Pile is not null && !p.Key.HasBeenRemovedFromState)
            .Select(p=>new YeGrowthSlot(p.Key.Pile!.Type,p.Key.Pile.Cards.ToList().IndexOf(p.Key),p.Value)));
    }
    public void Load(string value){_saved=value;_cards=null;}
    public Dictionary<CardModel,int> Cards(Player player)
    {
        if(_cards is not null) return _cards;
        _cards=[];
        foreach(var s in JsonSerializer.Deserialize<List<YeGrowthSlot>>(_saved)??[])
        {
            var cards=s.Pile.GetPile(player).Cards;
            if(s.Index>=0 && s.Index<cards.Count) _cards[cards[s.Index]]=s.Count;
        }
        return _cards;
    }
}
