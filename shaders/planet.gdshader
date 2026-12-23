shader_type spatial;
render_mode fog_disabled, diffuse_lambert, specular_disabled;

uniform vec3 deep : source_color = vec3(0.09, 0.03, 0.05);
uniform vec3 pale : source_color = vec3(0.42, 0.2, 0.2);
uniform vec3 haze : source_color = vec3(0.75, 0.3, 0.28);

varying vec3 place;

float hash(vec3 p) {
	p = fract(p * 0.3183 + 0.1);
	p *= 17.0;
	return fract(p.x * p.y * p.z * (p.x + p.y + p.z));
}

float noise(vec3 p) {
	vec3 i = floor(p);
	vec3 f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(
		mix(mix(hash(i), hash(i + vec3(1, 0, 0)), f.x), mix(hash(i + vec3(0, 1, 0)), hash(i + vec3(1, 1, 0)), f.x), f.y),
		mix(mix(hash(i + vec3(0, 0, 1)), hash(i + vec3(1, 0, 1)), f.x), mix(hash(i + vec3(0, 1, 1)), hash(i + vec3(1, 1, 1)), f.x), f.y),
		f.z);
}

void vertex() {
	place = normalize(VERTEX);
}

void fragment() {
	float warp = noise(place * 3.0) * 0.6 + noise(place * 9.0) * 0.25;
	float bands = 0.5 + 0.5 * sin((place.y + warp * 0.35) * 16.0);
	float grain = noise(place * 26.0) * 0.6 + noise(place * 70.0) * 0.4;
	ALBEDO = mix(deep, pale, clamp(bands * 0.65 + grain * 0.45 - 0.15, 0.0, 1.0));
	ROUGHNESS = 1.0;
	float edge = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 3.0);
	EMISSION = haze * edge * 0.12;
}
