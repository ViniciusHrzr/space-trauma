shader_type spatial;

uniform vec3 paint : source_color = vec3(0.2, 0.25, 0.23);
uniform vec3 rust : source_color = vec3(0.1, 0.065, 0.045);
uniform vec2 panel = vec2(1.6, 1.0);
uniform float wear : hint_range(0.0, 1.0) = 0.5;
uniform float metal : hint_range(0.0, 1.0) = 0.55;
uniform float tread : hint_range(0.0, 1.0) = 0.0;
uniform float stripes : hint_range(0.0, 1.0) = 0.0;
uniform float rivets : hint_range(0.0, 1.0) = 1.0;
uniform float bump = 1.0;
uniform bool anchored = true;

varying vec3 place;
varying vec3 facing;

float hash(vec2 p) {
	vec3 q = fract(vec3(p.xyx) * 0.1031);
	q += dot(q, q.yzx + 33.33);
	return fract((q.x + q.y) * q.z);
}

float noise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	vec2 u = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash(i), hash(i + vec2(1.0, 0.0)), u.x), mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), u.x), u.y);
}

float fbm(vec2 p) {
	float total = 0.0;
	float weight = 0.5;
	for (int i = 0; i < 5; i++) {
		total += noise(p) * weight;
		p = p * 2.03 + vec2(17.1, 9.2);
		weight *= 0.5;
	}
	return total;
}

void vertex() {
	if (anchored) {
		place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
		facing = normalize(mat3(MODEL_MATRIX) * NORMAL);
	} else {
		place = VERTEX;
		facing = NORMAL;
	}
}

void fragment() {
	vec3 n = abs(facing);
	bool level = n.y > n.x && n.y > n.z;
	vec2 uv = level ? place.xz : (n.x > n.z ? place.zy : place.xy);
	vec2 cell = uv / panel;
	vec2 id = floor(cell);
	vec2 inside = fract(cell);
	vec2 plate_size = panel;
	float pick = hash(id + 5.3);
	if (pick > 0.6) {
		id.x += floor(inside.x * 2.0) * 0.37;
		inside.x = fract(inside.x * 2.0);
		plate_size.x *= 0.5;
	} else if (pick < 0.2) {
		id.y += floor(inside.y * 2.0) * 0.37;
		inside.y = fract(inside.y * 2.0);
		plate_size.y *= 0.5;
	}
	vec2 edge = min(inside, 1.0 - inside) * plate_size;
	float nearest = min(min(edge.x, edge.y), (edge.x + edge.y) * 0.7071 - 0.035);
	float seam = 1.0 - smoothstep(0.004, 0.013, nearest);
	float bevel = smoothstep(0.012, 0.034, nearest);
	float bolt_distance = length(edge - vec2(0.075));
	float bolt = (1.0 - smoothstep(0.011, 0.016, bolt_distance)) * rivets;
	float inset = step(0.8, hash(id + 11.7)) * rivets * step(0.3, min(plate_size.x, plate_size.y));
	float louver = inset * smoothstep(0.12, 0.13, nearest) * smoothstep(0.35, 0.6, abs(fract(uv.y * 14.0) - 0.5) * 2.0);
	vec2 turned = mat2(vec2(0.7071, 0.7071), vec2(-0.7071, 0.7071)) * uv * 11.0;
	vec2 lozenge = abs(fract(turned) - 0.5);
	float flip = mod(floor(turned.x) + floor(turned.y), 2.0);
	float plate = flip > 0.5 ? 1.0 - smoothstep(0.08, 0.13, lozenge.x) : 1.0 - smoothstep(0.08, 0.13, lozenge.y);
	plate *= tread;
	float blotch = fbm(uv * 1.3 + id * 3.7);
	float grain = fbm(uv * 9.0);
	float drip = level ? 0.4 : fbm(vec2(uv.x * 7.0, uv.y * 0.55 + 3.0));
	float decay = blotch * 0.55 + drip * 0.35 + grain * 0.25 + seam * 0.12 + bolt * 0.12;
	float limit = mix(1.02, 0.5, wear);
	float corroded = smoothstep(limit, limit + 0.14, decay);
	float chipped = smoothstep(limit - 0.03, limit - 0.015, decay + (grain - 0.5) * 0.15) * (1.0 - corroded);
	vec3 coat = paint * (0.82 + 0.28 * hash(id)) * (0.78 + 0.42 * blotch);
	if (stripes > 0.5) {
		float band = step(0.5, fract((uv.x + uv.y) * 2.6));
		coat = mix(vec3(0.02), vec3(0.62, 0.36, 0.03), band) * (0.6 + 0.6 * blotch);
	}
	vec3 bare = vec3(0.17, 0.17, 0.16) * (0.6 + 0.6 * grain);
	vec3 oxide = mix(rust * 0.35, rust * 1.15, grain);
	vec3 color = mix(coat, bare, chipped * 0.55);
	color = mix(color, oxide, corroded);
	float soot = smoothstep(0.35, 0.8, fbm(uv * 0.55 + 21.0));
	color *= mix(1.0, 0.45, soot * 0.8);
	color *= 1.0 - seam * 0.8;
	color *= 1.0 - louver * 0.7;
	color += bolt * 0.02;
	float height = -seam * 0.008 + bevel * 0.01 - louver * 0.01 + bolt * 0.006 + plate * 0.006 + (grain - 0.5) * 0.006 * corroded - chipped * 0.001;
	vec3 dx = dFdx(VERTEX);
	vec3 dy = dFdy(VERTEX);
	vec3 r1 = cross(dy, NORMAL);
	vec3 r2 = cross(NORMAL, dx);
	float det = dot(dx, r1);
	vec3 slope = sign(det) * (dFdx(height) * r1 + dFdy(height) * r2);
	float fade = 1.0 - smoothstep(6.0, 16.0, -VERTEX.z);
	NORMAL = normalize(abs(det) * NORMAL - slope * bump * fade);
	ALBEDO = color;
	METALLIC = metal * (1.0 - corroded * 0.8);
	ROUGHNESS = clamp(mix(0.36 + 0.22 * grain + soot * 0.2, 0.95, corroded) - plate * 0.1, 0.15, 1.0);
	AO = 1.0 - seam * 0.6;
	AO_LIGHT_AFFECT = 0.5;
}
