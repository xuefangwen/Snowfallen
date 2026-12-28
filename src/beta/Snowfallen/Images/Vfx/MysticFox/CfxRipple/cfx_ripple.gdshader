// Godot adaptation of Jean Moreno's Cartoon FX Remaster Procedural Ring.
// The shared mesh is deformed in the vertex shader, without rebuilding it per frame.
shader_type canvas_item;
render_mode unshaded;
uniform sampler2D dissolve_tex : repeat_enable, filter_linear;
uniform vec4 particle_tint : source_color = vec4(1.0);
uniform float particle_size = 1.0;
uniform float ring_width = 0.15;
uniform float ring_smooth = 0.02;
uniform float ring_top_offset = 0.07;
uniform float dissolve_smooth = 0.03;
uniform float dissolve_time = 1.0;
uniform float particle_rotation = 0.0;
uniform float ring_rotation = 0.0;
uniform float pixel_scale = 135.0;
uniform float compression = 0.4057;
uniform int half_select = 0;
varying float plane_y;
varying vec2 cart;
void vertex() {
    vec2 radial = COLOR.rg * 2.0 - 1.0;
    float width = min(ring_width,particle_size);
    vec2 point = VERTEX * particle_size - radial * UV.y * width;
    float c = cos(particle_rotation);
    float s = sin(particle_rotation);
    point = vec2(point.x*c-point.y*s,point.x*s+point.y*c);
    plane_y = point.y;
    VERTEX = point * vec2(pixel_scale,pixel_scale*compression);
    cart = radial * (1.0-UV.y*width/max(particle_size,0.00001));
    UV = vec2(1.0-UV.x-ring_rotation,1.0-UV.y);
}
void fragment() {
    float gradient = dot(cart,cart);
    float bottom = pow(1.0-min(particle_size,ring_width)/max(particle_size,0.00001),2.0);
    float top = 1.0-ring_top_offset;
    float softness = max(ring_smooth/max(particle_size,0.00001),0.00001);
    float ring = clamp(smoothstep(bottom,bottom+softness,gradient)-smoothstep(top-softness,top,gradient),0.0,1.0);
    float noise = 1.0-texture(dissolve_tex,UV).r;
    float threshold = mix(-dissolve_smooth,1.0+dissolve_smooth,dissolve_time);
    float dissolved = smoothstep(noise-dissolve_smooth,noise+dissolve_smooth,threshold);
    if (half_select<0 && plane_y>=0.0) discard;
    if (half_select>0 && plane_y<0.0) discard;
    COLOR = vec4(particle_tint.rgb*ring,particle_tint.a*ring*dissolved);
}
