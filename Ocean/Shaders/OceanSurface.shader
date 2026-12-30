// TinySwod / Ocean Surface (v6 - calm blue sea, sparse white wave marks)
// Endless top-down sea evaluated in WORLD SPACE on a camera-following quad:
//   - flat, calm blue water (#5A82C2 family) with very soft, slowly drifting deep/light patches
//   - sparse white "wave mark" ticks: each mark is a thin, low, hand-drawn hill/ridge that
//     tapers to nothing at both ends; every mark has its own width, height, tilt and opacity
//   - marks are scattered by a per-cell hash so open water always keeps breathing room
//   - every mark drifts, bobs, tilts and breathes on its own slow rhythm for gentle motion
Shader "TinySwod/Ocean Surface"
{
    Properties
    {
        _WaterDeep ("Deep Water Colour", Color) = (0.302, 0.443, 0.678, 1)
        _WaterLight ("Light Water Colour", Color) = (0.404, 0.569, 0.800, 1)
        _WaveColor ("Wave Mark Colour", Color) = (0.945, 0.972, 1.0, 1)
        _DepthScale ("Depth Variation Scale", Float) = 0.013
        _DepthSpeed ("Depth Drift Speed", Float) = 0.008
        _SwellStrength ("Swell Band Strength", Range(0, 1)) = 0.30
        _SwellScale ("Swell Band Scale", Float) = 0.011
        _SwellSpeed ("Swell Drift Speed", Float) = 0.006
        _WaveCell ("Wave Grid Cell (xy world units)", Vector) = (2.7, 1.9, 0, 0)
        _WaveSize ("Wave Mark Size (half width, half height)", Vector) = (0.62, 0.12, 0, 0)
        _WaveDensity ("Wave Density", Range(0, 1)) = 0.42
        _WaveStrength ("Wave Opacity", Range(0, 1)) = 0.95
        _WaveDrift ("Wave Drift Speed", Float) = 0.050
        _WaveBreath ("Wave Breath Speed", Float) = 1.20
        _WaveBreathAmount ("Wave Breath Amount", Range(0, 0.5)) = 0.18
        _WaveSway ("Wave Sway Speed", Float) = 1.60
        _WaveSwayAmount ("Wave Sway Amount (x,y world units)", Vector) = (0.12, 0.05, 0, 0)
        _WaveTilt ("Wave Tilt Sway (radians)", Float) = 0.05
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Opaque" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite On
        ZTest LEqual

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _WaterDeep;
            fixed4 _WaterLight;
            fixed4 _WaveColor;
            float _DepthScale;
            float _DepthSpeed;
            float _SwellStrength;
            float _SwellScale;
            float _SwellSpeed;
            float4 _WaveCell;
            float4 _WaveSize;
            float _WaveDensity;
            float _WaveStrength;
            float _WaveDrift;
            float _WaveBreath;
            float _WaveBreathAmount;
            float _WaveSway;
            float4 _WaveSwayAmount;
            float _WaveTilt;

            struct appdata { float4 vertex : POSITION; };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 world : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                float4 wp = mul(unity_ObjectToWorld, v.vertex);
                o.pos = mul(UNITY_MATRIX_VP, wp);
                o.world = wp.xy;
                return o;
            }

            float hash21(float2 p)
            {
                float3 p3 = frac(float3(p.x, p.y, p.x) * 0.1031);
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.x + p3.y) * p3.z);
            }

            float valueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(hash21(i), hash21(i + float2(1, 0)), u.x),
                            lerp(hash21(i + float2(0, 1)), hash21(i + float2(1, 1)), u.x), u.y);
            }

            float fbm(float2 p)
            {
                float v = 0.0;
                float amp = 0.5;
                for (int k = 0; k < 3; k++)
                {
                    v += amp * valueNoise(p);
                    p = p * 2.07 + float2(13.7, 7.9);
                    amp *= 0.5;
                }
                return v;
            }

            float2 rot2(float2 p, float a)
            {
                float s = sin(a);
                float c = cos(a);
                return float2(c * p.x - s * p.y, s * p.x + c * p.y);
            }

            // Very soft diagonal swell bands, warped by low-frequency noise so they never look striped.
            float swellBands(float2 wp, float t)
            {
                float2 drift = float2(t * _SwellSpeed, -t * _SwellSpeed * 0.7);
                float warp = fbm(wp * 0.008 + drift * 0.6) * 4.5;
                float phase = dot(wp, float2(0.62, 0.78)) * _SwellScale * 48.0
                            + warp + t * _SwellSpeed * 9.0;
                return 0.5 + 0.5 * sin(phase);
            }

            // A single wave mark in local space (d = offset from the mark centre, world units).
            // Shape: thin low hill - a small peak in the middle, two long tails tapering to nothing.
            float waveShape(float2 d, float halfW, float halfH, float pixel)
            {
                float u = d.x / halfW;
                float au = abs(u);
                if (au >= 1.0) return 0.0;

                // Ridge: peak of height halfH at the centre, dipping slightly and lifting at the tips.
                float ridge = halfH * (pow(1.0 - au, 1.45) - 0.32 * au * (1.0 - au));
                // Thickness: thickest under the peak, thinning out toward both ends.
                float thick = halfH * (0.10 + 0.20 * pow(1.0 - au, 0.8));
                float dist = abs(d.y - ridge) - thick;
                float aa = max(pixel * 1.5, 1e-4);
                float a = 1.0 - smoothstep(-aa, aa, dist);

                float fadeU = smoothstep(1.0, 0.70, au);
                float bright = 0.80 + 0.20 * pow(1.0 - au, 0.6);
                return a * fadeU * bright;
            }

            // Scattered white wave marks. Every mark gets its own size, tilt, position and opacity.
            float waveMarks(float2 wp, float t, float pixel)
            {
                float2 cellSize = max(_WaveCell.xy, float2(0.5, 0.5));
                float2 drift = float2(t * _WaveDrift, t * _WaveDrift * 0.35);
                float2 p = wp - drift;
                float2 cell = floor(p / cellSize);
                float2 f = frac(p / cellSize);

                float sum = 0.0;
                for (int k = 0; k < 2; k++)
                {
                    float rnd = hash21(cell + float2(k * 19.7, k * 7.9) + 5.3);
                    if (k == 0)
                    {
                        if (rnd > _WaveDensity) continue;
                    }
                    else
                    {
                        // Second mark in the same cell is rare and smaller (reads as a pair).
                        if (rnd > _WaveDensity * 0.30) continue;
                    }

                    float sw = 0.55 + 0.80 * hash21(cell + float2(k * 31.1, k * 3.7) + 11.7);
                    float sh = 0.62 + 0.80 * hash21(cell + float2(k * 5.3, k * 23.9) + 17.1);
                    float halfW = _WaveSize.x * sw;
                    float halfH = _WaveSize.y * sh;
                    float ang = (hash21(cell + k * 2.3 + 43.1) - 0.5) * 0.16;

                    // Gentle bobbing: each mark sways at its own rhythm (bob + slight tilt + height breath).
                    float phase = hash21(cell + 121.7 + k * 4.3) * 6.2831;
                    float2 bob = float2(
                        sin(t * _WaveSway + phase) * _WaveSwayAmount.x,
                        sin(t * _WaveSway * 0.86 + phase + 1.3) * _WaveSwayAmount.y);
                    float tilt = sin(t * _WaveSway * 0.73 + phase * 1.7) * _WaveTilt;
                    float hScale = 1.0 + 0.14 * sin(t * _WaveSway * 1.15 + phase * 0.7);

                    float swayPad = abs(_WaveSwayAmount.x) + abs(_WaveSwayAmount.y);
                    float tiltPad = halfW * abs(sin(_WaveTilt));
                    float extX = halfW * abs(cos(ang)) + halfH * abs(sin(ang)) * 2.0 + swayPad + tiltPad + 0.02;
                    float extY = halfW * abs(sin(ang)) + halfH * 1.6 * abs(cos(ang)) + swayPad + tiltPad + 0.02;
                    float slackX = max((cellSize.x - extX * 2.0) * 0.5, 0.0);
                    float slackY = max((cellSize.y - extY * 2.0) * 0.5, 0.0);
                    float2 center = float2(0.5, 0.5) + float2(
                        (hash21(cell + 61.3 + k * 4.1) - 0.5) * 2.0 * slackX / cellSize.x,
                        (hash21(cell + 71.9 + k * 6.7) - 0.5) * 2.0 * slackY / cellSize.y);

                    float2 d = (f - center) * cellSize;
                    d -= bob;
                    d = rot2(d, ang + tilt);
                    float a = waveShape(d, halfW, halfH * hScale, pixel);

                    float breath = 1.0 - _WaveBreathAmount + _WaveBreathAmount
                                 * sin(t * _WaveBreath + hash21(cell + 83.7 + k * 2.9) * 6.2831);
                    float alphaVar = 0.78 + 0.22 * hash21(cell + 97.1 + k * 8.3);
                    sum += a * breath * alphaVar * (k == 0 ? 1.0 : 0.85);
                }
                return min(sum, 1.0);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 wp = i.world;
                float t = _Time.y;
                float pixel = max(fwidth(wp.y), 1e-4);
                float2 drift = float2(t * _DepthSpeed, -t * _DepthSpeed * 0.6);

                // 1. Calm blue water with very soft, slowly drifting deep / light patches.
                float depth = fbm(wp * _DepthScale + drift);
                depth = smoothstep(0.28, 0.72, depth);
                float swell = swellBands(wp, t);
                float light = saturate(depth * 0.86 + swell * _SwellStrength * 0.40);
                fixed3 col = lerp(_WaterDeep.rgb, _WaterLight.rgb, light);

                // 2. Sparse white wave marks.
                float marks = waveMarks(wp, t, pixel) * _WaveStrength;
                col = lerp(col, _WaveColor.rgb, saturate(marks));

                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }
}
