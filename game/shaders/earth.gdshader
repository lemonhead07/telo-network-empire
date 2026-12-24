// Bare, trodden earth laid over the ground (LOOK1): along road verges and under hedgerows. Built by GroundDecal:
// vertex alpha is how much earth shows (1 at the road's edge or the hedge's foot, 0 where it fades into the grass);
// the same 3D noise as the ground breaks the edge up so it never reads as a stripe.
shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_back, diffuse_burley;

uniform sampler3D noise3d : filter_linear, repeat_enable;
uniform int detail = 1;   // Settings: 0 Low (one noise sample), 1 Medium, 2 High
uniform vec3 earth : source_color = vec3(0.34, 0.29, 0.20);
uniform vec3 worn : source_color = vec3(0.42, 0.45, 0.25);   // flattened, yellowed grass between earth and lawn

varying vec3 wpos;
varying float amount;

void vertex() {
    wpos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
    amount = COLOR.a;
}

void fragment() {
    float dist = length(VERTEX);
    float n = texture(noise3d, wpos / 11.0).r;
    float f = detail > 0 ? texture(noise3d, wpos / 1.4 + vec3(0.5)).r : 0.5;
    float a = clamp(amount * (0.55 + 0.9 * n) + (f - 0.5) * 0.28, 0.0, 1.0);

    if (detail > 0 && dist < 80.0) {
        const float STEP_UV = 1.0 / 64.0;
        vec3 p = wpos / 3.4 + vec3(0.27);
        float n0 = texture(noise3d, p).r;
        vec3 g = vec3(
            texture(noise3d, p + vec3(STEP_UV, 0.0, 0.0)).r - n0,
            texture(noise3d, p + vec3(0.0, STEP_UV, 0.0)).r - n0,
            texture(noise3d, p + vec3(0.0, 0.0, STEP_UV)).r - n0) / STEP_UV;
        vec3 nw = normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz);
        vec3 sg = g - nw * dot(g, nw);
        float fade = 1.0 - smoothstep(18.0, 80.0, dist);
        NORMAL = normalize((VIEW_MATRIX * vec4(normalize(nw - sg * (0.055 * fade)), 0.0)).xyz);
    }

    ALBEDO = mix(worn, earth, smoothstep(0.42, 0.86, a)) * (0.87 + 0.26 * f);
    ALPHA = smoothstep(0.02, 0.72, a) * 0.86;
    ROUGHNESS = 0.97;
    SPECULAR = 0.08;
}
