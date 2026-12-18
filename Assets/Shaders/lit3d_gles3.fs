#version 300 es
precision mediump float;

in vec3 fragPosition;
in vec2 fragTexCoord;
in vec4 fragColor;
in vec3 fragNormal;

uniform sampler2D texture0;
uniform vec4 colDiffuse;

out vec4 finalColor;

void main()
{
    vec4 texel = texture(texture0, fragTexCoord);
    vec4 base = texel * colDiffuse * fragColor;

    vec3 n = normalize(fragNormal);
    vec3 keyDir = normalize(vec3(0.45, 0.85, 0.55));
    vec3 rimDir = normalize(vec3(-0.65, 0.35, -0.70));

    float ndl = max(dot(n, keyDir), 0.0);
    float rim = pow(max(dot(n, rimDir), 0.0), 2.0);
    float hemi = n.y * 0.5 + 0.5;

    // Rich Candy-Cabinet 3-point lighting: cool indigo ambient + warm tungsten key + marquee amber rim
    vec3 ambient = mix(vec3(0.16, 0.19, 0.30), vec3(0.42, 0.46, 0.58), hemi);
    vec3 keyLight = vec3(1.00, 0.96, 0.90) * (ndl * 0.85);
    vec3 rimLight = vec3(1.00, 0.72, 0.28) * (rim * 0.45);

    vec3 lit = base.rgb * (ambient + keyLight) + rimLight * 0.25;
    finalColor = vec4(clamp(lit, 0.0, 1.0), base.a);
}
