shader_type spatial;
render_mode unshaded;

uniform vec3 tint : source_color = vec3(0.2, 0.9, 0.6);
uniform float energy = 1.4;
uniform float seed = 0.0;
uniform int kind = 0;

float hash(vec2 p) {
	vec3 q = fract(vec3(p.xyx) * 0.1031);
	q += dot(q, q.yzx + 33.33);
	return fract((q.x + q.y) * q.z);
}

void fragment() {
	vec2 uv = UV;
	float light = 0.04;
	float time = TIME + seed * 7.0;
	if (kind == 0) {
		vec2 cell = floor(uv * vec2(26.0, 12.0));
		cell.y += floor(time * 1.5);
		float row = hash(vec2(cell.y, seed));
		float on = step(0.45, hash(cell + seed)) * step(cell.x / 26.0, row);
		vec2 dot_place = fract(uv * vec2(26.0, 12.0));
		light += on * step(0.2, dot_place.y) * step(dot_place.x, 0.75) * 0.8;
	} else if (kind == 1) {
		float wave = 0.5 + 0.22 * sin(uv.x * 14.0 + time * 3.0) * sin(uv.x * 3.0 - time) + 0.05 * sin(uv.x * 60.0 + time * 9.0);
		light += smoothstep(0.035, 0.0, abs(uv.y - wave));
		vec2 grid = abs(fract(uv * vec2(8.0, 5.0)) - 0.5);
		light += 0.12 * step(0.47, max(grid.x, grid.y));
	} else {
		vec2 center = (uv - 0.5) * vec2(2.0, 2.0);
		float radius = length(center);
		float angle = atan(center.y, center.x);
		float sweep = fract((angle / TAU) - time * 0.25);
		light += step(radius, 0.95) * pow(sweep, 6.0) * 0.8;
		light += 0.3 * smoothstep(0.03, 0.0, abs(fract(radius * 3.0) - 0.5) / 3.0) * step(radius, 1.0);
	}
	light *= 0.75 + 0.25 * sin(uv.y * 220.0);
	light *= 0.9 + 0.1 * hash(vec2(floor(time * 18.0), seed));
	vec2 border = smoothstep(vec2(0.0), vec2(0.06), uv) * smoothstep(vec2(0.0), vec2(0.06), 1.0 - uv);
	ALBEDO = tint * light * energy * border.x * border.y;
}
