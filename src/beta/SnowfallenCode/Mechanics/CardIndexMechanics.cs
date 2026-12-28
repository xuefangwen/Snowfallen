using System.Text.Json;
using System.Text.Json.Serialization;
using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using SnowfallenMod.Snowfallen;

namespace SnowfallenMod.SnowfallenCode.Mechanics;

public sealed class CardIndexReference
{
    [JsonPropertyName("kind")] public string Kind { get; set; } = "";
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("upgrade")] public bool Upgrade { get; set; }
    [JsonPropertyName("amount")] public int Amount { get; set; } = 1;
    [JsonPropertyName("when")] public string When { get; set; } = "always";
}

public sealed class CardIndexTerm
{
    [JsonPropertyName("title")] public string Title { get; set; } = "";
    [JsonPropertyName("description")] public string Description { get; set; } = "";
}

public sealed class CardBuiltinRule
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("when")] public string When { get; set; } = "always";
}
public sealed class CardDisplayValue
{
    [JsonPropertyName("base")] public string Base { get; set; }
    [JsonPropertyName("upgraded")] public string Upgraded { get; set; }
}
public sealed class CardWorkshopEdit
{
    [JsonPropertyName("portrait")] public string Portrait { get; set; }
    [JsonPropertyName("variables")] public Dictionary<string, CardDisplayValue> Variables { get; set; } = [];
    [JsonPropertyName("builtins")] public List<CardBuiltinRule> Builtins { get; set; } = [];
    [JsonPropertyName("keywords")] public Dictionary<string, Dictionary<string, bool>> Keywords { get; set; } = [];
    [JsonPropertyName("texts")] public Dictionary<string, string> Texts { get; set; } = [];
}

public sealed class CardIndexDocument
{
    [JsonPropertyName("version")] public int Version { get; set; } = 1;
    [JsonPropertyName("cards")] public Dictionary<string, List<CardIndexReference>> Cards { get; set; } = [];
    [JsonPropertyName("subjects")] public Dictionary<string, CardWorkshopEdit> Subjects { get; set; } = [];
    [JsonPropertyName("edits")] public Dictionary<string, CardWorkshopEdit> Edits { get; set; } = [];
    [JsonPropertyName("terms")] public Dictionary<string, CardIndexTerm> Terms { get; set; } = [];
}

/// <summary>Configured display, Chinese text and four explicit local keyword overrides.</summary>
public static class CardIndexMechanics
{
    public const string ResourcePath = "res://Snowfallen/config/card-indexes.json";
    public const int PackedPortraitVersion = 3;
    private const string DefaultPortraitsPath = "res://Snowfallen/config/default-card-portraits.json";
    private const string PortraitRoot = "res://Snowfallen/card-portraits/";
    [ThreadStatic] public static bool SuppressConfiguredTips;
    [ThreadStatic] public static bool SuppressConfiguredKeywords;
    private static CardIndexDocument _document;
    private static readonly HashSet<string> Logged = [];
    private const string TermTable = "snowfallen_configured_card_index_terms";

    private static CardIndexDocument Document
    {
        get
        {
            if (_document != null) return _document;
            try
            {
                if (!Godot.FileAccess.FileExists(ResourcePath)) return _document = new();
                var doc = JsonSerializer.Deserialize<CardIndexDocument>(Godot.FileAccess.GetFileAsString(ResourcePath));
                if (doc == null || (doc.Version < 1 || doc.Version > 3) || doc.Cards == null || doc.Terms == null || doc.Cards.Count > 10000)
                    throw new InvalidDataException("Unsupported card-index configuration");
                const string former="SNOWFALLENMOD-CHENG_ZI_GU_ZHU_YI_ZHI";
                const string current="SNOWFALLENMOD-CHENG_ZI_JUE_JING_QIU_SHENG";
                if(doc.Edits.Remove(former,out var formerEdit) && !doc.Edits.ContainsKey(current))doc.Edits[current]=formerEdit;
                if(doc.Cards.Remove(former,out var formerTips) && !doc.Cards.ContainsKey(current))doc.Cards[current]=formerTips;
                _document = doc;
            }
            catch (Exception ex) { Warn("load", ex); _document = new(); }
            return _document;
        }
    }

    public static IEnumerable<IHoverTip> Append(CardModel source, IEnumerable<IHoverTip> original)
    {
        if (SuppressConfiguredTips) return original;
        var doc = Document;
        var originalList = original.ToList();
        if (doc.Edits.TryGetValue(source.Id.Entry, out var edit))
        {
            var ordered = new List<IHoverTip>();
            var controlled = edit.Builtins.Select(r => r.Id).ToHashSet(StringComparer.Ordinal);
            foreach (var rule in edit.Builtins)
                if (rule.When == "native" || rule.When == "always" || rule.When == (source.IsUpgraded ? "upgraded" : "base"))
                {
                    var matching = originalList.Where(t => t.Id == rule.Id).ToArray();
                    if (matching.Length > 0) ordered.AddRange(matching);
                    else if (rule.When != "native")
                    {
                        // Explicitly show a hint supplied only by the other version without changing this card.
                        bool previous = SuppressConfiguredTips;
                        try
                        {
                            SuppressConfiguredTips = true;
                            var canonical = ModelDb.GetByIdOrNull<CardModel>(source.Id);
                            if (canonical != null)
                            {
                                var preview = canonical.ToMutable();
                                if (!source.IsUpgraded && preview.MaxUpgradeLevel > 0)
                                { preview.UpgradeInternal(true); preview.FinalizeUpgradeInternal(); }
                                ordered.AddRange(preview.HoverTips.Where(t => t.Id == rule.Id));
                            }
                        }
                        catch (Exception ex) { Warn(source.Id.Entry + "/builtin/" + rule.Id, ex); }
                        finally { SuppressConfiguredTips = previous; }
                    }
                }
            ordered.AddRange(originalList.Where(t => !controlled.Contains(t.Id)));
            originalList = ordered;
        }
        original = originalList;
        if (!doc.Cards.TryGetValue(source.Id.Entry, out var references) || references == null || references.Count == 0)
            return original;
        var result = original.ToList();
        var seen = result.Select(t => t.Id).ToHashSet(StringComparer.Ordinal);
        foreach (var reference in references.Take(32))
        {
            if (reference == null || (reference.When == "base" && source.IsUpgraded) ||
                (reference.When == "upgraded" && !source.IsUpgraded)) continue;
            try
            {
                foreach (var tip in Resolve(reference, doc).ToArray())
                    if (seen.Add(tip.Id)) result.Add(tip);
            }
            catch (Exception ex) { Warn(source.Id.Entry + "/" + reference.Kind + "/" + reference.Id, ex); }
        }
        return result;
    }

    private static IEnumerable<IHoverTip> Resolve(CardIndexReference reference, CardIndexDocument doc)
    {
        int amount = Math.Clamp(reference.Amount, 1, 999);
        switch (reference.Kind)
        {
            case "card":
                var card = ModelDb.GetByIdOrNull<CardModel>(new ModelId("CARD", reference.Id));
                if (card != null && (!reference.Upgrade || card.MaxUpgradeLevel > 0))
                    yield return HoverTipFactory.FromCard(card, reference.Upgrade);
                break;
            case "power":
                var power = ModelDb.GetByIdOrNull<PowerModel>(new ModelId("POWER", reference.Id));
                if (power != null) yield return HoverTipFactory.FromPower(power, amount);
                break;
            case "enchantment":
                var enchantment = ModelDb.GetByIdOrNull<EnchantmentModel>(new ModelId("ENCHANTMENT", reference.Id));
                if (enchantment != null)
                    foreach (var tip in HoverTipFactory.FromEnchantment(enchantment, amount)) yield return tip;
                break;
            case "keyword":
                if (Enum.TryParse<CardKeyword>(reference.Id, out var keyword) && Enum.IsDefined(keyword))
                    yield return HoverTipFactory.FromKeyword(keyword);
                break;
            case "static":
                if (Enum.TryParse<StaticHoverTip>(reference.Id, out var rule) && Enum.IsDefined(rule))
                    yield return rule == StaticHoverTip.SummonDynamic
                        ? HoverTipFactory.Static(rule, new SummonVar(amount))
                        : rule == StaticHoverTip.ReplayDynamic
                            ? HoverTipFactory.Static(rule, new DynamicVar("Times", amount))
                            : HoverTipFactory.Static(rule);
                break;
            case "text":
                if (!doc.Terms.TryGetValue(reference.Id, out var term) || term == null) break;
                var tables = (Dictionary<string, LocTable>)AccessTools.Field(typeof(LocManager), "_tables").GetValue(LocManager.Instance);
                if (!tables.ContainsKey(TermTable)) tables[TermTable] = new LocTable(TermTable, []);
                tables[TermTable].MergeWith(new Dictionary<string, string> {
                    [reference.Id + ".title"] = "{IndexTitle}" });
                var title = new LocString(TermTable, reference.Id + ".title");
                title.Add("IndexTitle", term.Title);
                yield return new HoverTip(title, term.Description);
                break;
            case "localized":
                var parts = reference.Id.Split('/');
                if (parts.Length == 2 && new[] { "cards", "powers", "enchantments", "card_keywords", "static_hover_tips" }.Contains(parts[0]))
                    yield return new HoverTip(new LocString(parts[0], parts[1] + ".title"), new LocString(parts[0], parts[1] + ".description"));
                break;
        }
    }

    public static IReadOnlySet<CardKeyword> LocalKeywords(CardModel source, IReadOnlySet<CardKeyword> original)
    {
        if (SuppressConfiguredTips || SuppressConfiguredKeywords || !Document.Edits.TryGetValue(source.Id.Entry, out var edit) ||
            !edit.Keywords.TryGetValue(source.IsUpgraded ? "upgraded" : "base", out var values)) return original;
        var result = original.ToHashSet();
        foreach (var pair in values)
            if (pair.Key is "Retain" or "Exhaust" or "Ethereal" or "Innate")
                if (Enum.TryParse<CardKeyword>(pair.Key, out var keyword))
                { if (pair.Value) result.Add(keyword); else result.Remove(keyword); }
        return result;
    }

    private static CardWorkshopEdit TextEdit(string table,string key)
    {
        int dot=key.IndexOf('.'); if(dot<1)return null;
        string id=key[..dot];
        if(table=="cards")return Document.Edits.GetValueOrDefault(id);
        string kind=table switch {"powers"=>"power","enchantments"=>"enchantment","card_keywords"=>"keyword","static_hover_tips"=>"static",_=>""};
        // Subject keys store the actual localization prefix, not a CLR model name.
        return Document.Subjects.GetValueOrDefault(table+"/"+id);
    }
    public static string Text(string key,string original)=>TextInTable("cards",key,original);
    public static string TextInTable(string table,string key,string original)
    {
        if(SuppressConfiguredTips || LocManager.Instance?.Language!="zhs")return original;
        var edit=TextEdit(table,key);
        return edit!=null && edit.Texts.TryGetValue(key,out var value)?value:original;
    }
    public static bool FormatDisplay(LocString source,out string result)
    {
        result=null;
        if(SuppressConfiguredTips || LocManager.Instance?.Language!="zhs")return false;
        var edit=TextEdit(source.LocTable,source.LocEntryKey);
        if(edit==null || edit.Variables.Count==0)return false;
        try {
            bool upgraded=source.Variables.Values.OfType<IfUpgradedVar>().Any(v=>v.upgradeDisplay!=UpgradeDisplay.Normal);
            var arguments=source.Variables.ToDictionary(p=>p.Key,p=>p.Value);
            int index=0;
            string raw=System.Text.RegularExpressions.Regex.Replace(source.GetRawText(),@"\{([A-Za-z_]\w*)(?::[^{}]*)?\}",m=>{
                if(!edit.Variables.TryGetValue(m.Groups[1].Value,out var values))return m.Value;
                string value=upgraded?(values.Upgraded??values.Base):values.Base;
                if(value==null)return m.Value;
                string alias;do{alias="__SnowfallenDisplay"+(index++);}while(arguments.ContainsKey(alias));
                arguments[alias]=value;return "{"+alias+"}";
            });
            const string tableName="snowfallen_display_variables";
            var tables=(Dictionary<string,LocTable>)AccessTools.Field(typeof(LocManager),"_tables").GetValue(LocManager.Instance);
            if(!tables.ContainsKey(tableName))tables[tableName]=new LocTable(tableName,[]);
            string key=source.LocTable+"/"+source.LocEntryKey;
            tables[tableName].MergeWith(new Dictionary<string,string>{{key,raw}});
            result=LocManager.Instance.SmartFormat(new LocString(tableName,key),arguments);
            return true;
        }catch(Exception ex){Warn("display/"+source.LocTable+"/"+source.LocEntryKey,ex);return false;}
    }

    public static string GameplayFingerprint()
    {
        var rows = Document.Edits.OrderBy(e => e.Key, StringComparer.Ordinal)
            .SelectMany(e => e.Value.Keywords.OrderBy(v => v.Key, StringComparer.Ordinal)
                .SelectMany(v => v.Value.OrderBy(k => k.Key, StringComparer.Ordinal).Select(k => $"{e.Key}/{v.Key}/{k.Key}={k.Value}"))).ToArray();
        return rows.Length == 0 ? "" : Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(string.Join("\n", rows))));
    }

    private static readonly Dictionary<string,Texture2D> PortraitCache=[];
    private static readonly Lazy<Dictionary<string, string>> DefaultPortraits = new(() =>
    {
        try
        {
            if (!Godot.FileAccess.FileExists(DefaultPortraitsPath)) return [];
            return JsonSerializer.Deserialize<Dictionary<string, string>>(
                Godot.FileAccess.GetFileAsString(DefaultPortraitsPath)) ?? [];
        }
        catch (Exception ex) { Warn("default-portraits", ex); return []; }
    });

    public static Texture2D CustomPortrait(CardModel card)
    {
        string id = card.Id.Entry;
        if (!SuppressConfiguredTips && Document.Edits.TryGetValue(id, out var edit))
        {
            var custom = ReadPortrait(edit.Portrait, allowLegacy: true);
            if (custom != null) return custom;
        }
        return ReadPortrait(DefaultPortraits.Value.GetValueOrDefault(id), allowLegacy: false);
    }

    private static Texture2D ReadPortrait(string hash, bool allowLegacy)
    {
        if (string.IsNullOrEmpty(hash) || !System.Text.RegularExpressions.Regex.IsMatch(hash, "\\A[0-9a-f]{64}\\z"))
            return null;
        if (PortraitCache.TryGetValue(hash, out var cached)) return cached;
        try
        {
            string resource = PortraitRoot + hash + ".bin";
            byte[] bytes;
            if (Godot.FileAccess.FileExists(resource))
                bytes = Godot.FileAccess.GetFileAsBytes(resource);
            else if (allowLegacy)
                bytes = System.IO.File.ReadAllBytes(Path.Combine(
                    Path.GetDirectoryName(typeof(CardIndexMechanics).Assembly.Location), "card-portraits", hash + ".png"));
            else
                throw new FileNotFoundException("Packed default portrait missing", resource);
            if (!Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)).Equals(hash, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Portrait hash mismatch");
            using var image = new Image();
            var result = bytes.AsSpan().StartsWith("RIFF"u8)
                ? image.LoadWebpFromBuffer(bytes)
                : image.LoadPngFromBuffer(bytes);
            if (result != Error.Ok) throw new InvalidDataException("Invalid portrait");
            var texture = ImageTexture.CreateFromImage(image);
            PortraitCache[hash] = texture;
            return texture;
        }
        catch (Exception ex) { Warn("portrait/" + hash, ex); return null; }
    }

    private static void Warn(string key, Exception ex)
    {
        if (Logged.Add(key)) MainFile.Logger.Warn("Card index ignored " + key + ": " + ex.Message);
    }
}
