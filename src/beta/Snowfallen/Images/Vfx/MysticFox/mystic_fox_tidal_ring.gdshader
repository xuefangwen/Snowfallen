shader_type canvas_item;
render_mode unshaded;
uniform float phase = 0.0;
uniform float opacity = 1.0;
uniform int half_select = 0;
void fragment() {
    // Soft periodic radial displacement curls the painted crests without spinning the ring.
    vec2 q = UV - vec2(0.5);
    float angle = atan(q.y * 2.0, q.x);
    float ripple = sin(angle * 7.0 - phase * 8.0) * 0.004
                 + sin(angle * 11.0 + phase * 5.0) * 0.002;
    vec2 uv = UV + normalize(q + vec2(0.00001)) * ripple;
    uv.y += sin(angle * 6.0 - phase * 10.0) * 0.003;
    vec4 water = texture(TEXTURE, uv);
    // Two halves place the rear crest behind the character and the front at its feet.
    if (half_select < 0 && UV.y >= 0.5) discard;
    if (half_select > 0 && UV.y < 0.5) discard;
    water.a *= opacity;
    COLOR = water;
}
