shader_type canvas_item;

uniform sampler2D screen : hint_screen_texture, filter_linear_mipmap;
uniform float breath = 1.0;
uniform float hurt = 0.0;
uniform float cold = 0.0;

float hash(vec2 p) {
	vec3 q = fract(vec3(p.xyx) * 0.1031);
	q += dot(q, q.yzx + 33.33);
	return fract((q.x + q.y) * q.z);
}

void fragment() {
	vec2 center = SCREEN_UV - 0.5;
	float far = dot(center, center);
	vec2 split = center * (0.004 + 0.02 * (1.0 - breath)) * far * 4.0;
	float blur = (1.0 - breath) * 3.0 * smoothstep(0.02, 0.3, far);
	vec3 color = vec3(
		textureLod(screen, SCREEN_UV + split, blur).r,
		textureLod(screen, SCREEN_UV, blur).g,
		textureLod(screen, SCREEN_UV - split, blur).b);
	float grey = dot(color, vec3(0.3, 0.55, 0.15));
	color = mix(color, vec3(grey), 0.18 + 0.5 * (1.0 - breath));
	color = mix(color, color * vec3(0.86, 1.04, 0.98) + vec3(0.0, 0.004, 0.005), 0.8);
	float vignette = smoothstep(0.62, mix(0.02, 0.12, breath), far * mix(2.6, 1.35, breath));
	color *= vignette;
	color += (hash(FRAGCOORD.xy + fract(TIME) * 913.0) - 0.5) * 0.028;
	color = mix(color, vec3(0.45, 0.02, 0.01), hurt * smoothstep(0.08, 0.5, far) * 0.7);
	float frost = smoothstep(0.55, 0.8, far * 2.2 + 0.25 * hash(floor(FRAGCOORD.xy / 3.0)));
	color = mix(color, vec3(0.6, 0.75, 0.82), frost * cold * 0.5);
	COLOR = vec4(color, 1.0);
}
