using Godot;
using System.Text.Json;

namespace SnowfallenMod.SnowfallenCode.Animation;

/// <summary>Native Godot adaptation of CFXR Water Ripples. All rings and pulses
/// share one immutable mesh; only instance material uniforms change each frame.</summary>
internal sealed class MysticFoxRipplePulse
{
    internal const string AssetDirectory = "res://Snowfallen/Images/Vfx/MysticFox/CfxRipple/";
    internal const float Duration = 2f;
    private record V2(float x, float y);
    private record V3(float x, float y, float z);
    private record V4(float x, float y, float z, float w);
    private record Rgba(float r, float g, float b, float a);
    private record Particle(uint id, float size, float rotation, V3 position, Rgba color, V4 custom1, V4 custom2);
    private record Frame(float time, Particle[] particles);
    private record MeshData(V3[] vertices, V3[] normals, V2[] uv, V2[] uv2, int[] triangles);
    private record Motion(int fps, float ringTopOffset, float dissolveSmooth, Frame[] frames, MeshData mesh);
    private static Motion _motion;
    private static ArrayMesh _mesh;
    private static Shader _shader;
    private static Texture2D _noise;
    internal readonly Node2D Root;
    internal readonly Node2D FrontRoot;
    private readonly MeshInstance2D[] _back = new MeshInstance2D[4];
    private readonly MeshInstance2D[] _front = new MeshInstance2D[4];
    private readonly ShaderMaterial[] _backMaterials = new ShaderMaterial[4];
    private readonly ShaderMaterial[] _frontMaterials = new ShaderMaterial[4];
    internal float Age;
    internal int ActiveRings { get; private set; }

    internal static void Preload()
    {
        if (_mesh is not null) return;
        var motion = JsonSerializer.Deserialize<Motion>(Godot.FileAccess.GetFileAsString(AssetDirectory + "ripple_motion.json"));
        if (motion is null || motion.fps != 60 || motion.frames.Length != 121 ||
            motion.mesh.vertices.Length != 50 || motion.frames.Any(frame => frame.particles.Length > 4))
            throw new InvalidOperationException("Invalid MysticFox ripple motion resource");
        using var image = Image.LoadFromFile(AssetDirectory + "ring_ripple_dissolve.png");
        if (image is null || image.IsEmpty()) throw new InvalidOperationException("Missing ripple dissolve texture");
        string shaderCode = Godot.FileAccess.GetFileAsString(AssetDirectory + "cfx_ripple.gdshader");
        if (string.IsNullOrWhiteSpace(shaderCode)) throw new InvalidOperationException("Missing ripple shader");
        var vertices = new Vector2[motion.mesh.vertices.Length];
        var uv = new Vector2[vertices.Length];
        var colors = new Color[vertices.Length];
        for (int i = 0; i < vertices.Length; i++)
        {
            vertices[i] = new Vector2(motion.mesh.vertices[i].x, motion.mesh.vertices[i].y);
            uv[i] = new Vector2(motion.mesh.uv[i].x, motion.mesh.uv[i].y);
            colors[i] = new Color(motion.mesh.uv2[i].x * 0.5f + 0.5f, motion.mesh.uv2[i].y * 0.5f + 0.5f, 1, 1);
        }
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = vertices;
        arrays[(int)Mesh.ArrayType.TexUV] = uv;
        arrays[(int)Mesh.ArrayType.Color] = colors;
        arrays[(int)Mesh.ArrayType.Index] = motion.mesh.triangles;
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        _motion = motion;
        _noise = ImageTexture.CreateFromImage(image);
        _shader = new Shader { Code = shaderCode };
        _mesh = mesh;
    }

    internal MysticFoxRipplePulse(Node2D backParent, Node2D frontParent)
    {
        Preload();
        Root = new Node2D { Name = "OutwardWaterPulse", Position = new Vector2(0, -15) };
        FrontRoot = new Node2D { Name = "FrontWaterPulse", Position = Root.Position };
        for (int i = 0; i < 4; i++)
        {
            _back[i] = CreateRing(Root, -1, i, out _backMaterials[i]);
            _front[i] = CreateRing(FrontRoot, 1, i, out _frontMaterials[i]);
        }
        backParent.AddChild(Root);
        frontParent.AddChild(FrontRoot);
        Update();
    }

    private static MeshInstance2D CreateRing(Node2D parent, int half, int index, out ShaderMaterial material)
    {
        material = new ShaderMaterial { Shader = _shader };
        material.SetShaderParameter("dissolve_tex", _noise);
        material.SetShaderParameter("half_select", half);
        material.SetShaderParameter("ring_top_offset", _motion.ringTopOffset);
        material.SetShaderParameter("dissolve_smooth", _motion.dissolveSmooth);
        var ring = new MeshInstance2D { Name = $"CfxRipple{index}", Mesh = _mesh, Material = material, Visible = false };
        // Vertex shader expansion exceeds the source mesh's unit-size bounds.
        RenderingServer.CanvasItemSetCustomRect(ring.GetCanvasItem(), true, new Rect2(-280, -130, 560, 260));
        parent.AddChild(ring);
        return ring;
    }

    internal void Update()
    {
        if (Age < 0 || Age >= Duration)
        {
            ActiveRings = 0;
            for (int i = 0; i < 4; i++) { _back[i].Hide(); _front[i].Hide(); }
            return;
        }
        float time = Age * _motion.fps;
        int index = Math.Min((int)time, _motion.frames.Length - 1);
        var frame = _motion.frames[index];
        var next = _motion.frames[Math.Min(index + 1, _motion.frames.Length - 1)];
        float fraction = time - index;
        ActiveRings = frame.particles.Length;
        for (int i = 0; i < 4; i++)
        {
            if (i >= ActiveRings) { _back[i].Hide(); _front[i].Hide(); continue; }
            var particle = frame.particles[i];
            var following = particle;
            for (int n = 0; n < next.particles.Length; n++)
                if (next.particles[n].id == particle.id) { following = next.particles[n]; break; }
            float size = Mathf.Lerp(particle.size, following.size, fraction);
            float width = Mathf.Lerp(particle.custom2.x, following.custom2.x, fraction);
            float smooth = Mathf.Lerp(particle.custom2.y, following.custom2.y, fraction);
            float dissolve = Mathf.Lerp(particle.custom1.x, following.custom1.x, fraction);
            float alpha = Mathf.Lerp(particle.color.a, following.color.a, fraction);
            var tint = new Color(particle.color.r * 0.28f, particle.color.g * 0.75f, particle.color.b, alpha);
            UpdateMaterial(_backMaterials[i], particle, size, width, smooth, dissolve, tint);
            UpdateMaterial(_frontMaterials[i], particle, size, width, smooth, dissolve, tint);
            _back[i].Show();
            _front[i].Show();
        }
    }

    private static void UpdateMaterial(ShaderMaterial material, Particle particle, float size,
        float width, float smooth, float dissolve, Color tint)
    {
        material.SetShaderParameter("particle_size", size);
        material.SetShaderParameter("ring_width", width);
        material.SetShaderParameter("ring_smooth", smooth);
        material.SetShaderParameter("dissolve_time", dissolve);
        material.SetShaderParameter("particle_rotation", Mathf.DegToRad(particle.rotation));
        material.SetShaderParameter("ring_rotation", particle.custom2.z);
        material.SetShaderParameter("particle_tint", tint);
    }

    internal void Release()
    {
        Root.Hide();
        FrontRoot.Hide();
        Root.QueueFree();
        FrontRoot.QueueFree();
    }
}
