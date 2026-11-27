#version 330

in vec2 fragTexCoord;
in vec4 fragColor;

uniform sampler2D texture0;
uniform vec2 resolution;
uniform float time;
uniform float bloomIntensity;
uniform float crtIntensity;
uniform int shaderPack; // 0=CandyHDR, 1=ArcadeCRT, 2=NeonSynthwave, 3=EmeraldMatrix, 4=PocketAmber

out vec4 finalColor;

void main()
{
    vec2 uv = fragTexCoord;
    vec4 base = texture(texture0, uv);
    vec3 col = base.rgb;

    // Subtle chromatic edge split in Neon Synthwave pack (2)
    if (shaderPack == 2)
    {
        vec2 offset = (uv - 0.5) * 0.0028;
        col.r = texture(texture0, uv + offset).r;
        col.b = texture(texture0, uv - offset).b;
    }

    // Crisp selective HDR Bloom on bright emissive accents
    float effBloom = bloomIntensity + (shaderPack == 2 ? 0.35 : 0.0);
    if (effBloom > 0.001)
    {
        vec2 px = vec2(2.0) / max(resolution, vec2(1.0));
        vec3 glow = vec3(0.0);
        for (int x = -1; x <= 1; x++)
        {
            for (int y = -1; y <= 1; y++)
            {
                vec3 s = texture(texture0, uv + vec2(float(x), float(y)) * px).rgb;
                float lum = dot(s, vec3(0.299, 0.587, 0.114));
                vec3 bright = max(s - vec3(0.68), vec3(0.0)) * smoothstep(0.64, 1.0, lum);
                float w = (x == 0 && y == 0) ? 0.25 : 0.09375;
                glow += bright * w;
            }
        }
        col += glow * (1.45 * effBloom);
    }

    // Community Shader Pack Color Grading
    if (shaderPack == 2)
    {
        // Neon Synthwave twilight warmth
        col = vec3(col.r * 1.08 + 0.015, col.g * 0.96, col.b * 1.12 + 0.02);
    }
    else if (shaderPack == 3)
    {
        // Emerald Matrix phosphor terminal
        float l = dot(col, vec3(0.299, 0.587, 0.114));
        col = mix(vec3(0.02, 0.07, 0.05), vec3(0.22, 0.96, 0.65), pow(l, 0.92));
    }
    else if (shaderPack == 4)
    {
        // Pocket Amber retro monochrome CRT
        float l = dot(col, vec3(0.299, 0.587, 0.114));
        col = mix(vec3(0.06, 0.03, 0.01), vec3(1.0, 0.72, 0.20), pow(l, 0.92));
    }

    // Refined Candy-Cabinet CRT phosphor scanlines + vignette
    float effCrt = crtIntensity + (shaderPack == 1 ? 0.78 : (shaderPack >= 3 ? 0.45 : 0.0));
    if (effCrt > 0.001)
    {
        float scan = sin(uv.y * resolution.y * 3.14159) * 0.5 + 0.5;
        col *= mix(1.0, 0.87 + 0.13 * scan, clamp(effCrt, 0.0, 1.0));
        vec2 centered = uv * 2.0 - 1.0;
        float vig = 1.0 - dot(centered, centered) * 0.22 * clamp(effCrt, 0.0, 1.0);
        col *= clamp(vig, 0.58, 1.0);
    }

    finalColor = vec4(clamp(col, 0.0, 1.0), base.a) * fragColor;
}
