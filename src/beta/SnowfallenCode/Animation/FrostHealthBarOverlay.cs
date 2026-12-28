using Godot;
using System.Text;

namespace SnowfallenMod.SnowfallenCode.Animation;

/// <summary>Fixed-scale, transparent, horizontally tiled frost. No gameplay dependencies.</summary>
public partial class FrostHealthBarOverlay : Control
{
    public const string NodeName = "SnowfallenFrostFrame";
    private static Texture2D _edgeTexture;
    private static readonly Texture2D[] EdgeLevels = new Texture2D[17];
    private static Texture2D _snowTexture;
    private TextureRect _top, _bottom, _snow;
    private Label _amountLabel;
    private int _amount;
    private float _healthRatio = 1f;
    public Vector2 SnowCenter => _snow.Position + _snow.Size * 0.5f;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        EnsureTextures();
        _top = MakeTexture("TopFrost", _edgeTexture);
        _bottom = MakeTexture("BottomFrost", _edgeTexture);
        _top.StretchMode = TextureRect.StretchModeEnum.Tile;
        _bottom.StretchMode = TextureRect.StretchModeEnum.Tile;
        _bottom.FlipV = true;
        _snow = MakeTexture("RightSnowflake", _snowTexture);
        _snow.Size = new Vector2(44, 44);
        _amountLabel = new Label { Name = "FrostAmount", MouseFilter = MouseFilterEnum.Ignore,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            GrowHorizontal = GrowDirection.Both, GrowVertical = GrowDirection.Both };
        _snow.AddChild(_amountLabel);
        _amountLabel.SetAnchorsAndOffsetsPreset(LayoutPreset.Center);
        SetFrostAmount(_amount);
        Resized += LayoutFrame;
        LayoutFrame();
    }

    /// <summary>Copy the effective native block-number style, including user font/theme overrides.</summary>
    public void ConfigureAmountLabel(Label template)
    {
        _amountLabel.Theme = template.Theme;
        _amountLabel.ThemeTypeVariation = template.ThemeTypeVariation;
        _amountLabel.AddThemeFontOverride("font", template.GetThemeFont("font"));
        _amountLabel.AddThemeFontSizeOverride("font_size", template.GetThemeFontSize("font_size"));
        foreach (string key in new[] { "font_color", "font_shadow_color", "font_outline_color" })
            _amountLabel.AddThemeColorOverride(key, template.GetThemeColor(key));
        foreach (string key in new[] { "shadow_offset_x", "shadow_offset_y", "outline_size", "shadow_outline_size" })
            _amountLabel.AddThemeConstantOverride(key, template.GetThemeConstant(key));
        var parentSize = template.GetParent<Control>().Size;
        var origin = template.Position - parentSize * 0.5f;
        _amountLabel.OffsetLeft = origin.X;
        _amountLabel.OffsetTop = origin.Y;
        _amountLabel.OffsetRight = origin.X + template.Size.X;
        _amountLabel.OffsetBottom = origin.Y + template.Size.Y;
    }

    public void SetFrostAmount(int amount)
    {
        _amount = amount;
        if (_amountLabel != null)
            _amountLabel.Text = amount > 0 ? amount.ToString(System.Globalization.CultureInfo.InvariantCulture) : "";
    }

    public void SetState(int amount, int currentHp, int maxHp)
    {
        SetFrostAmount(amount);
        _healthRatio = maxHp > 0 ? Mathf.Clamp((float)currentHp / maxHp, 0f, 1f) : 0f;
        if (_snow == null) return;
        float frostRatio = maxHp > 0 ? Mathf.Clamp((float)amount / maxHp, 0f, 1f) : 0f;
        int level = Mathf.CeilToInt(frostRatio * 16);
        _top.Texture = _bottom.Texture = EdgeLevels[level];
        // SelfModulate affects the snowflake image only, never its child number.
        _snow.SelfModulate = new Color(1, 1, 1, frostRatio);
        LayoutFrame();
    }

    private TextureRect MakeTexture(string name, Texture2D texture)
    {
        var node = new TextureRect { Name = name, Texture = texture,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            MouseFilter = MouseFilterEnum.Ignore };
        AddChild(node);
        return node;
    }

    private void LayoutFrame()
    {
        // The center stays fully transparent, including damage previews and HP text.
        _top.Position = new Vector2(8, -10);
        _bottom.Position = new Vector2(8, Size.Y - 6);
        _top.Size = _bottom.Size = new Vector2(Mathf.Max(0, Size.X * _healthRatio - 8), 16);
        _snow.Position = new Vector2(Size.X - 19, Size.Y * 0.5f - 22);
    }

    private static Texture2D Svg(string content, int width, int height)
    {
        using var image = new Image();
        var error = image.LoadSvgFromString($"<svg xmlns='http://www.w3.org/2000/svg' width='{width}' height='{height}' viewBox='0 0 {width} {height}'>{content}</svg>");
        if (error != Error.Ok) throw new System.InvalidOperationException($"Frost SVG: {error}");
        return ImageTexture.CreateFromImage(image);
    }

    private static string Flake(float x, float y, float radius)
    {
        var b = new StringBuilder();
        for (int i = 0; i < 6; i++)
        {
            float a = i * Mathf.Pi / 3 - Mathf.Pi / 2;
            Vector2 d = Vector2.FromAngle(a), p = new Vector2(x, y);
            Vector2 end = p + d * radius;
            b.Append(System.FormattableString.Invariant($"M{x},{y} L{end.X},{end.Y} "));
            foreach (float t in new[] { 0.48f, 0.73f })
            {
                Vector2 v = p + d * radius * t;
                foreach (float side in new[] { -1f, 1f })
                {
                    Vector2 tip = v + Vector2.FromAngle(a + side * 0.95f) * radius * 0.23f;
                    b.Append(System.FormattableString.Invariant($"M{v.X},{v.Y} L{tip.X},{tip.Y} "));
                }
            }
        }
        return b.ToString();
    }

    private static void EnsureTextures()
    {
        if (_edgeTexture != null) return;
        for (int level = 0; level <= 16; level++)
        {
            var detail = new StringBuilder();
            // Stable branch positions: increasing frost only adds detail, without changing tile scale.
            for (int i = 0; i < level; i++)
            {
                int x = (i * 61 + 12) % 160;
                int tip = 2 + i % 5;
                detail.Append($"M{x} 12 l8 -6 l7 -1 M{x + 8} 6 l2 -{tip} ");
                if (i % 4 == 0) detail.Append(Flake((x + 28) % 160, 4, 3));
            }
            EdgeLevels[level] = Svg($"<g fill='none' stroke='#e7f7ff' stroke-opacity='.9' stroke-width='1'><path d='M0 12 L160 12 {detail}'/><path transform='translate(-160 0)' d='{detail}'/></g>", 160, 16);
        }
        _edgeTexture = EdgeLevels[16];
        string flake = Flake(22, 22, 19);
        _snowTexture = Svg($"<path d='{flake}' fill='none' stroke='#77bde7' stroke-opacity='.35' stroke-width='4' stroke-linecap='round'/><path d='{flake}' fill='none' stroke='#eefaff' stroke-width='1.35' stroke-linecap='round'/><circle cx='22' cy='22' r='2' fill='white'/>", 44, 44);
    }
}
