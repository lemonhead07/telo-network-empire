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
	float d = textureGrad(detail, uv, vec2(dot(dx, t), -dot(dx, b)) * k, vec2(dot(dy, t), -dot(dy, b)) * k).r;
	vec3 base = vertex_colour ? srgb_to_linear(COLOR.rgb) : albedo.rgb;
	ALBEDO = base * max(1.0 + strength * 2.0 * (d - 0.5), 0.0);
	ROUGHNESS = roughness;
	METALLIC = metallic;
}
