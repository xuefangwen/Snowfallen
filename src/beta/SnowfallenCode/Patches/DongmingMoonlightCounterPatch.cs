using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using SnowfallenMod.DongmingCode.Character;
using SnowfallenMod.DongmingCode.Mechanics;

namespace SnowfallenMod.SnowfallenCode.Patches;

[HarmonyPatch(typeof(NCombatUi), nameof(NCombatUi.Activate))]
public static class DongmingMoonlightCounterPatch
{
    [HarmonyAfter("BaseLib")]
    private static void Postfix(NCombatUi __instance, CombatState state)
    {
        Player player = LocalContext.GetMe(state);
        var stars = AccessTools.Field(typeof(NCombatUi), "_starCounter").GetValue(__instance) as NStarCounter;
        if (stars?.GetParent() is not Node parent) return;
        if (parent.GetNodeOrNull<MoonlightCounter>("DongmingMoonlightCounter") is { } old)
        { parent.RemoveChild(old); old.QueueFree(); }
        var counter = new MoonlightCounter { Name = "DongmingMoonlightCounter" };
        counter.Initialize(player, stars);
        parent.AddChild(counter);
    }
}

// Separate node/subscription: native NStarCounter retains all Stars behavior.
public sealed partial class MoonlightCounter : Control
{
    private const string BasePath = "res://Snowfallen/Images/Charui/Moonlight/";
    private Player _player = null!;
    private PlayerCombatState _state = null!;
    private NStarCounter _stars = null!;
    private Vector2 _starPosition;
    private Label _label = null!;
    private TextureRect _icon = null!;
    private HoverTip _hoverTip;
    private double _time;

    public void Initialize(Player player, NStarCounter stars)
    {
        _player = player; _state = player.PlayerCombatState!; _stars = stars;
        _starPosition = stars.Position;
        Position = stars.Position; Size = stars.Size;
        MouseFilter = MouseFilterEnum.Stop;
    }

    public override void _Ready()
    {
        var source = _stars.GetNode<Control>("%CountLabel");
        Theme = _stars.Theme;
        _icon = new TextureRect { Name = "Icon", ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            Texture = ResourceLoader.Load<Texture2D>(BasePath + "moon_counter_active.png"),
            Position = new Vector2(-12, -12), Size = new Vector2(120,120),
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = MouseFilterEnum.Ignore, PivotOffset = new Vector2(60,60), RotationDegrees = -30 };
        AddChild(_icon);
        foreach (string name in new[] { "dust", "halo" })
        {
            var layer = new TextureRect { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                Texture = ResourceLoader.Load<Texture2D>(BasePath + "moon_counter_" + name + ".png"), Size = new Vector2(120,120),
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, MouseFilter = MouseFilterEnum.Ignore };
            _icon.AddChild(layer);
        }
        _label = new Label { Name = "MoonlightAmount", Size = new Vector2(96,96),
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = MouseFilterEnum.Ignore };
        _label.AddThemeFontOverride("font", source.GetThemeFont("normal_font"));
        _label.AddThemeFontSizeOverride("font_size", 34);
        _label.AddThemeConstantOverride("outline_size", 8);
        _label.AddThemeColorOverride("font_outline_color", new Color("28324f"));
        AddChild(_label);
        var description = new LocString("powers", "SNOWFALLENMOD-MOONLIGHT_COUNTER.description");
        description.Add("singleStarIcon", "[img=24x24]" + BasePath + "moon_text_icon.png[/img]");
        _hoverTip = new HoverTip(new LocString("powers", "SNOWFALLENMOD-MOONLIGHT_COUNTER.title"), description);
        MouseEntered += OnHovered;
        MouseExited += OnUnhovered;
        MoonlightMechanics.Subscribe(_state, Refresh);
        Refresh();
    }

    private void OnHovered() => NHoverTipSet.CreateAndShow(this, _hoverTip, HoverTipAlignment.Right);
    private void OnUnhovered() => NHoverTipSet.Remove(this);
    private void Refresh()
    {
        int amount = MoonlightMechanics.Amount(_player);
        Visible = _player.Character is Dongming || amount > 0;
        _label.Text = amount.ToString();
        _label.AddThemeColorOverride("font_color", amount > 0 ? new Color("fff0d5") : new Color("ff6565"));
        if (GodotObject.IsInstanceValid(_stars)) _stars.Position = _starPosition + (Visible ? new Vector2(0,-112) : Vector2.Zero);
    }

    public override void _Process(double delta)
    {
        _time += delta;
        float glow = 0.94f + 0.06f * (float)(0.5 + 0.5 * Math.Sin(_time * 2.4));
        _icon.Modulate = new Color(glow,glow,glow);
    }

    public override void _ExitTree()
    {
        MoonlightMechanics.Unsubscribe(_state, Refresh);
        NHoverTipSet.Remove(this);
        if (GodotObject.IsInstanceValid(_stars)) _stars.Position = _starPosition;
    }
}
