// What a thing is made of (LOOK2): a material's own colour times a small greyscale detail texture (brick, roof tiles,
// floorboards, asphalt ...), laid flat on each face so no model needs UVs. Made by World/Surfaces.cs, one material per
// colour and surface; which surface each model material gets is game/content/surfaces.json.
//
// Where the texture lies: each face is flat (every model is flat-shaded), so its normal comes from the screen-space
// slope of its position. The texture runs along the face level with the ground and up it, so brick courses stay level
// on walls and line up round corners, and roof tiles run along the ridge. Positions are the whole model's (Surfaces.cs
// writes them into UV and UV2 when a model loads), so the courses carry on from one wall piece to the next. Code-built
// meshes use their own vertex positions; a road (in world space, on the curve) gives a fixed frame instead.
shader_type spatial;
render_mode cull_disabled;

uniform vec4 albedo : source_color = vec4(1.0);
uniform bool vertex_colour = false;          // code-built meshes: the colour is the vertex colour (sRGB), as LowPoly's material
uniform sampler2D detail : hint_default_white, filter_linear_mipmap_anisotropic, repeat_enable;
uniform float tile = 1.0;                    // metres the texture covers
uniform float strength = 0.5;                // how far the texture moves the colour: 0 none, 1 from black to twice as bright
uniform float roughness = 0.85;
uniform float metallic = 0.0;
uniform float bump = 0.0;                    // subtle height-gradient normal relief (GROUND1: softens flat ground/masonry)
uniform float macro = 0.0;                   // gentle low-frequency tonal variation so large ground quads don't feel tiled
uniform float specular = 0.25;               // lower on grass/soil/asphalt so outdoor ground reads matte and soft
uniform bool pos_from_uv = false;            // the model's own positions are in UV (x, y) and UV2 (x)
uniform vec3 frame_along = vec3(0.0);        // a fixed frame (roads): the texture's across and down directions
uniform vec3 frame_up = vec3(0.0);

varying vec3 sp;

void vertex() {
	sp = pos_from_uv ? vec3(UV.x, UV.y, UV2.x) : VERTEX;
}

vec3 srgb_to_linear(vec3 c) {
	return mix(pow((c + vec3(0.055)) * (1.0 / 1.055), vec3(2.4)), c * (1.0 / 12.92), lessThan(c, vec3(0.04045)));
}

void fragment() {
	vec3 dx = dFdx(sp), dy = dFdy(sp);
	vec3 t, b;
	if (dot(frame_along, frame_along) > 0.25) {
		t = frame_along; b = frame_up;
	} else {
		vec3 cr = cross(dx, dy);
		vec3 n = dot(cr, cr) > 1e-12 ? normalize(cr) : vec3(0.0, 1.0, 0.0);
		if (abs(n.y) > 0.98) { t = vec3(1.0, 0.0, 0.0); b = vec3(0.0, 0.0, -1.0); }   // floors and ceilings
		else { t = normalize(cross(vec3(0.0, 1.0, 0.0), n)); b = cross(n, t); }       // walls and slopes: b points up the face
	}
	float k = 1.0 / tile;
	vec2 uv = vec2(dot(sp, t), -dot(sp, b)) * k;
	vec2 ddx = vec2(dot(dx, t), -dot(dx, b)) * k;
	vec2 ddy = vec2(dot(dy, t), -dot(dy, b)) * k;
	float d = textureGrad(detail, uv, ddx, ddy).r;
	float shade = 1.0 + strength * 2.0 * (d - 0.5);
	if (macro > 0.001) {
		float m = textureGrad(detail, uv * 0.17 + vec2(0.37, 0.61), ddx * 0.17, ddy * 0.17).r;
		shade *= max(1.0 + macro * 2.0 * (m - 0.5), 0.72);
	}
	if (bump > 0.001) {
		float dist = length(VERTEX);
		float bfade = (1.0 - smoothstep(12.0, 48.0, dist)) * bump;
		if (bfade > 0.001) {
			const float EPS = 1.0 / 256.0;
			float du = textureGrad(detail, uv + vec2(EPS, 0.0), ddx, ddy).r - d;
			float dv = textureGrad(detail, uv + vec2(0.0, EPS), ddx, ddy).r - d;
			vec3 dp1 = dFdx(VERTEX);
			vec3 dp2 = dFdy(VERTEX);
			vec2 duv1 = dFdx(uv);
			vec2 duv2 = dFdy(uv);
			vec3 dp2perp = cross(dp2, NORMAL);
			vec3 dp1perp = cross(NORMAL, dp1);
			vec3 T = dp2perp * duv1.x + dp1perp * duv2.x;
			vec3 B = dp2perp * duv1.y + dp1perp * duv2.y;
			float m2 = max(dot(T, T), dot(B, B));
			if (m2 > 1e-10) {
				float invmax = inversesqrt(m2);
				NORMAL = normalize(NORMAL - (T * du + B * dv) * (invmax * bfade * 4.5));
			}
		}
	}
	vec3 base = vertex_colour ? srgb_to_linear(COLOR.rgb) : albedo.rgb;
	ALBEDO = base * max(shade, 0.0);
	ROUGHNESS = roughness;
	METALLIC = metallic;
	SPECULAR = specular;
}
