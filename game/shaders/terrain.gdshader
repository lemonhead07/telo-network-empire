// The planet's ground (LOOK1, GROUND1). Built by PlanetBuilder: smooth normals on rolling hills (crisp at cliffs);
// each triangle carries its three corners' biomes in UV/UV2 (works identically on Vulkan and OpenGL3) and each corner
// its barycentric place (COLOR), so every spot blends softly across biome borders with zero triangle-edge seams.
// Detail and multi-scale micro-normal relief come from one tiling 3D noise texture sampled in world space, so flat
// plains and rolling hills catch warm sunlight softly instead of reading as sharp flat polygons.
// `detail` follows Settings: 0 Low, 1 Medium, 2 High.
shader_type spatial;
render_mode blend_mix, depth_draw_opaque, cull_back, diffuse_burley, specular_schlick_ggx;

uniform sampler3D noise3d : filter_linear, repeat_enable;
uniform int detail = 1;
uniform vec3 biome_col[9];    // linear colour of each Biome (PlanetGen's enum order)
uniform vec2 biome_kind[9];   // x: how grassy, y: rocky where steep
uniform float planet_r = 2500.0;
uniform vec3 rock_color : source_color = vec3(0.50, 0.47, 0.45);
uniform vec3 dry_tint : source_color = vec3(0.80, 0.77, 0.44);   // sun-bleached patches of grass
uniform vec3 lush_tint : source_color = vec3(0.32, 0.52, 0.30);  // damp hollows

varying vec3 wpos;
varying vec3 bary;
varying vec3 corner_biome;

void vertex() {
    wpos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
    bary = COLOR.rgb;
    corner_biome = vec3(UV.x, UV.y, UV2.x);
}

// World-space noise keyed strictly by biome ID so adjacent triangles share identical edge weights (zero polygon cuts).
float biome_warp(int bid, vec3 p) {
    vec3 off = vec3(float(bid) * 0.173, float(bid) * 0.317, float(bid) * 0.491);
    float n1 = texture(noise3d, p / 64.0 + off).r - 0.5;
    float n2 = texture(noise3d, p / 24.0 + off * 1.7 + vec3(0.29)).r - 0.5;
    return n1 * 0.72 + n2 * 0.42;
}

// Finite-difference gradient of the seamless 3D noise for soft world-space normal relief.
vec3 noise_grad(vec3 p, float step_uv) {
    float n0 = texture(noise3d, p).r;
    float nx = texture(noise3d, p + vec3(step_uv, 0.0, 0.0)).r;
    float ny = texture(noise3d, p + vec3(0.0, step_uv, 0.0)).r;
    float nz = texture(noise3d, p + vec3(0.0, 0.0, step_uv)).r;
    return vec3(nx - n0, ny - n0, nz - n0) / step_uv;
}

void fragment() {
    float dist = length(VERTEX);
    vec3 up = normalize(wpos);
    vec3 n_world = normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz);

    // Multi-scale world-space noise: broad meadow patches, medium turf rolls, and close grass speckle
    float far_n = texture(noise3d, wpos / 900.0).r;
    float roll_n = texture(noise3d, wpos / 120.0 + vec3(0.19)).r;
    float mid_n = 0.5, fine_n = 0.5, blade = 0.5;
    if (detail > 0) {
        float fade_mid = 1.0 - smoothstep(350.0, 750.0, dist);
        if (fade_mid > 0.0) mid_n = mix(0.5, texture(noise3d, wpos / 65.0 + vec3(0.37)).r, fade_mid);
        float fade_fine = 1.0 - smoothstep(22.0, float(detail > 1 ? 85 : 55), dist);
        if (fade_fine > 0.0) fine_n = mix(0.5, texture(noise3d, wpos / 6.0 + vec3(0.71)).r, fade_fine);
        // up close, a gentle organic tuft mottle
        float fade_blade = 1.0 - smoothstep(6.0, 20.0, dist);
        if (fade_blade > 0.0) blade = mix(0.5, smoothstep(0.20, 0.80, texture(noise3d, wpos / 0.85 + vec3(0.13)).r), fade_blade);
    }

    // Seamless biome blend: multiplicative noise warp keeps zero-weight opposite corners strictly 0 on shared edges.
    ivec3 id = clamp(ivec3(round(corner_biome)), ivec3(0), ivec3(8));
    vec3 b = bary;
    if (dist < 1200.0 && (id.x != id.y || id.y != id.z)) {
        vec3 bias = vec3(biome_warp(id.x, wpos), biome_warp(id.y, wpos), biome_warp(id.z, wpos));
        b *= max(vec3(0.15), 1.0 + bias * 0.78);
    }
    float m = max(b.x, max(b.y, b.z));
    vec3 w = smoothstep(vec3(m - 0.34), vec3(m), b);
    w /= max(w.x + w.y + w.z, 1e-4);
    vec3 base = biome_col[id.x] * w.x + biome_col[id.y] * w.y + biome_col[id.z] * w.z;
    vec2 kind = biome_kind[id.x] * w.x + biome_kind[id.y] * w.y + biome_kind[id.z] * w.z;
    float rocky = dot(bary, vec3(biome_kind[id.x].y, biome_kind[id.y].y, biome_kind[id.z].y));
    base *= 1.0 + clamp(length(wpos) - planet_r, 0.0, 150.0) / 650.0;   // a touch lighter up high

    // Soft world-space normal relief: sweeping gentle rolls dissolve flat plains and hill facets without crinkling rock.
    const float STEP_UV = 1.0 / 64.0;
    float fade_broad = 1.0 - smoothstep(420.0, 1100.0, dist);
    vec3 g_world = vec3(0.0);
    if (fade_broad > 0.0) {
        g_world += noise_grad(wpos / 42.0 + vec3(0.11), STEP_UV) * (0.036 * fade_broad);
    }
    if (detail > 0) {
        float fade_turf = 1.0 - smoothstep(26.0, 115.0, dist);
        if (fade_turf > 0.0) {
            g_world += noise_grad(wpos / 5.2 + vec3(0.41), STEP_UV) * (0.042 * fade_turf);
        }
        float fade_grain = 1.0 - smoothstep(5.0, float(detail > 1 ? 26 : 18), dist);
        if (fade_grain > 0.0) {
            g_world += noise_grad(wpos / 0.95 + vec3(0.19), STEP_UV) * (0.025 * fade_grain);
        }
    }
    vec3 surf_grad = g_world - n_world * dot(g_world, n_world);
    vec3 n_soft = normalize(n_world - surf_grad);

    // Rock where steep, feathered softly so cliffs and rolling ridges blend organically instead of painting hard bands.
    float flat_ = mix(dot(n_world, up), dot(n_soft, up), 0.25);
    float edge = flat_ + (mid_n - 0.5) * 0.14 + (roll_n - 0.5) * 0.08 + (fine_n - 0.5) * 0.06;
    float rock = (1.0 - smoothstep(0.66, 0.86, edge)) * rocky;

    // Slightly firmer normal relief on stone slopes while keeping meadows smooth and cushiony.
    vec3 n_final = normalize(n_world - surf_grad * mix(1.0, 1.15, rock));
    NORMAL = normalize((VIEW_MATRIX * vec4(n_final, 0.0)).xyz);

    vec3 col = base;
    // Grass: gentle dry & lush meadow undulations, then soft close-up turf variation
    float grass = kind.x;
    float dry = smoothstep(0.48, 0.80, far_n + (mid_n - 0.5) * 0.30 + (roll_n - 0.5) * 0.20);
    float lush = 1.0 - smoothstep(0.20, 0.52, far_n + (mid_n - 0.5) * 0.28 + (roll_n - 0.5) * 0.18);
    vec3 g = col;
    g = mix(g, g * dry_tint * 1.65, dry * 0.42);
    g = mix(g, g * lush_tint * 2.10, lush * 0.38);
    g *= 0.93 + 0.14 * roll_n;
    g *= 0.92 + 0.16 * mid_n;
    g *= 0.90 + 0.20 * fine_n;
    g *= 0.88 + 0.24 * blade;
    // Sand, snow, seabed, desert: softer rolling tone drift
    vec3 o = col * (0.93 + 0.10 * far_n + 0.08 * (roll_n - 0.5) + 0.08 * (mid_n - 0.5) + 0.09 * (fine_n - 0.5));
    col = mix(o, g, grass);

    vec3 stone = rock_color * (0.82 + 0.30 * mid_n) * (0.90 + 0.20 * fine_n);
    col = mix(col, stone, rock);

    ALBEDO = col;
    ROUGHNESS = mix(0.97, 0.84, rock);
    SPECULAR = mix(0.08, 0.24, rock);
}
