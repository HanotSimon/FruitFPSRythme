// Ciel des arènes : dégradé, étoiles, grand soleil rayé ou lune, nuages d'orage qui flashent sur le beat,
// faisceaux de concert et montagnes en dents de scie. Tout se règle par des nombres : pas d'image à fournir.
Shader "Pulp/Sky"
{
    Properties
    {
        [Header(Degrade)]
        _TopColor ("Haut du ciel", Color) = (0.039, 0.024, 0.094, 1)
        _HorizonColor ("Horizon", Color) = (0.588, 0.078, 0.373, 1)
        _NeonColor ("Néon", Color) = (1, 0.176, 0.51, 1)
        _HorizonGlow ("Lueur de l'horizon", Range(0, 3)) = 0.9
        _Falloff ("Hauteur du dégradé", Range(0.05, 1)) = 0.17

        [Header(Soleil ou lune)]
        _SunDirection ("Direction (x, y, z)", Vector) = (0.35, 0.42, 1, 0)
        _SunColor ("Couleur du haut", Color) = (1, 0.85, 0.35, 1)
        _SunLowColor ("Couleur du bas", Color) = (1, 0.176, 0.51, 1)
        _SunSize ("Taille (degrés)", Range(0, 40)) = 15
        _SunBrightness ("Éclat", Range(0, 4)) = 1.15
        _SunStripes ("Rayures", Range(0, 1)) = 1
        _Moon ("Croissant de lune", Range(0, 1)) = 0
        _SunHalo ("Halo", Range(0, 2)) = 0.5

        [Header(Etoiles)]
        _Stars ("Étoiles", Range(0, 2)) = 1
        _Galaxy ("Voie lactée", Range(0, 2)) = 0

        [Header(Nuages et orage)]
        _Clouds ("Nuages", Range(0, 1)) = 0.35
        _CloudColor ("Couleur des nuages", Color) = (0.1, 0.06, 0.16, 1)
        _Storm ("Éclairs sur le beat", Range(0, 3)) = 0.8

        [Header(Decor)]
        _Beams ("Faisceaux de concert", Range(0, 2)) = 0
        _Ridge ("Montagnes (degrés)", Range(0, 25)) = 7
        _RidgeColor ("Couleur des montagnes", Color) = (0.02, 0.012, 0.04, 1)
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Background"
            "RenderType" = "Background"
            "PreviewType" = "Skybox"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "Sky"
            Cull Off
            ZWrite Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex SkyVertex
            #pragma fragment SkyFragment

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _TopColor;
                half4 _HorizonColor;
                half4 _NeonColor;
                half _HorizonGlow;
                float _Falloff;
                float4 _SunDirection;
                half4 _SunColor;
                half4 _SunLowColor;
                float _SunSize;
                half _SunBrightness;
                half _SunStripes;
                half _Moon;
                half _SunHalo;
                half _Stars;
                half _Galaxy;
                half _Clouds;
                half4 _CloudColor;
                half _Storm;
                half _Beams;
                float _Ridge;
                half4 _RidgeColor;
            CBUFFER_END

            // 1 sur le beat, puis retombe à 0 (envoyé par RhythmManager à chaque image).
            float _BeatPulse;

            struct SkyAttributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct SkyVaryings
            {
                float4 positionCS : SV_POSITION;
                float3 direction  : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            SkyVaryings SkyVertex(SkyAttributes input)
            {
                SkyVaryings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.direction = input.positionOS.xyz;
                return output;
            }

            // ---------- Outils ----------

            float Hash21(float2 p)
            {
                float3 q = frac(float3(p.xyx) * 0.1031);
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }

            float3 Hash33(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.xxy + p.yxx) * p.zyx);
            }

            float Noise(float2 p)
            {
                float2 cell = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float low = lerp(Hash21(cell), Hash21(cell + float2(1, 0)), f.x);
                float high = lerp(Hash21(cell + float2(0, 1)), Hash21(cell + float2(1, 1)), f.x);
                return lerp(low, high, f.y);
            }

            float Cloudy(float2 p)
            {
                float sum = Noise(p) * 0.5;
                p = float2(p.x * 1.6 - p.y * 1.2, p.x * 1.2 + p.y * 1.6);
                sum += Noise(p) * 0.27;
                p = float2(p.x * 1.6 - p.y * 1.2, p.x * 1.2 + p.y * 1.6);
                sum += Noise(p) * 0.15;
                p = float2(p.x * 1.6 - p.y * 1.2, p.x * 1.2 + p.y * 1.6);
                return sum + Noise(p) * 0.08;
            }

            // Un point lumineux tiré au hasard dans chaque case d'une grille qui entoure la caméra.
            half StarLayer(float3 dir, float cells, float share, float size)
            {
                float3 p = dir * cells;
                float3 cell = floor(p);
                float3 random = Hash33(cell);
                if (random.x > share)
                    return 0;

                float3 star = cell + 0.25 + 0.5 * Hash33(cell + 57.0);
                float pixel = max(length(fwidth(p)), 1e-4);
                float radius = size * (0.6 + random.y);
                float soft = max(radius, pixel);
                half light = saturate(1.0 - length(p - star) / soft);
                half twinkle = 0.75 + 0.25 * sin(_Time.y * (1.0 + random.z * 3.0) + random.y * 40.0);
                return light * light * twinkle * (0.4 + random.z) * min(1.0, radius * radius / (soft * soft) + 0.35);
            }

            // Hauteur des montagnes dans une direction (turn : 0 à 1 pour un tour complet) : des dents de scie de deux tailles.
            float Teeth(float turn, float count, float seed)
            {
                float x = turn * count;
                float cell = floor(x);
                // Le dernier sommet rejoint le premier : aucune cassure quand on fait le tour.
                float next = cell + 1.0 >= count ? 0.0 : cell + 1.0;
                return lerp(Hash21(float2(cell, seed)), Hash21(float2(next, seed)), frac(x));
            }

            float RidgeHeight(float turn)
            {
                return 0.25 + 0.55 * Teeth(turn, 38.0, 3.0) + 0.2 * Teeth(turn, 145.0, 9.0);
            }

            // ---------- Ciel ----------

            half4 SkyFragment(SkyVaryings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float3 dir = normalize(input.direction);
                float up = saturate(dir.y);
                float elevation = asin(clamp(dir.y, -1.0, 1.0));
                float2 flat = dir.xz / max(length(dir.xz), 1e-4);

                // ---- Dégradé ----
                half blend = 1.0 - exp(-up / _Falloff);
                half3 color = lerp(_HorizonColor.rgb * 0.75, _TopColor.rgb, blend);
                color += _HorizonColor.rgb * _HorizonGlow * exp(-up * 9.0) * (0.55 + 0.12 * _BeatPulse);

                // ---- Voie lactée et étoiles ----
                float band = dot(dir, normalize(float3(0.55, 0.45, -0.7)));
                UNITY_BRANCH
                if (_Galaxy > 0.001)
                {
                    float dust = Cloudy(float2(dot(dir, normalize(float3(0.8, 0.1, 0.6))) * 5.0, band * 9.0) + 11.0);
                    half milk = exp(-band * band * 14.0) * smoothstep(0.25, 0.85, dust);
                    color += lerp(_NeonColor.rgb, half3(0.75, 0.85, 1.0), dust) * milk * _Galaxy * 0.22;
                }

                UNITY_BRANCH
                if (_Stars > 0.001)
                {
                    half stars = StarLayer(dir, 38.0, 0.30, 0.055) * 1.6 + StarLayer(dir, 90.0, 0.22 + 0.25 * _Galaxy * exp(-band * band * 14.0), 0.07) * 0.7;
                    color += half3(0.85, 0.9, 1.0) * stars * _Stars * smoothstep(0.02, 0.35, up);
                }

                // ---- Soleil rayé ou lune ----
                float3 sunDir = normalize(_SunDirection.xyz);
                float3 side = normalize(cross(float3(0, 1, 0), sunDir));
                float3 top = cross(sunDir, side);
                float size = max(radians(_SunSize), 1e-3);
                float ahead = dot(dir, sunDir);
                // Place dans le disque : (0, 0) au centre, longueur 1 au bord.
                float2 disc = float2(dot(dir, side), dot(dir, top)) / (sin(size) * max(ahead, 1e-3));
                float rim = length(disc);
                float angle = acos(clamp(ahead, -1.0, 1.0));
                half sunOn = step(0.0001, _SunSize) * step(0.0, ahead);

                color += _SunLowColor.rgb * exp(-max(angle - size, 0.0) / (size * 0.75)) * _SunHalo * 0.55 * sunOn;

                float soft = max(fwidth(rim), 1e-4);
                half body = saturate((1.0 - rim) / soft + 0.5) * sunOn;
                half3 sun = lerp(_SunLowColor.rgb, _SunColor.rgb, smoothstep(-0.75, 0.65, disc.y)) * _SunBrightness;

                // Rayures de plus en plus épaisses vers le bas, qui descendent lentement.
                float stripe = disc.y * 5.5 + _Time.y * 0.12;
                float gap = saturate(0.12 - disc.y * 0.75) * 0.72;
                float stripeSoft = max(fwidth(stripe), 1e-4);
                half cut = saturate((gap - abs(frac(stripe) - 0.5) * 2.0) / (2.0 * stripeSoft) + 0.5) * step(disc.y, 0.18);
                half visible = body * (1.0 - cut * _SunStripes);

                // Lune : un croissant, et le reste du disque à peine deviné.
                half shadow = smoothstep(0.80, 0.92, length(disc - float2(0.42, 0.22)));
                half craters = 0.82 + 0.18 * Noise(disc * 5.0 + 20.0);
                sun *= lerp(1.0, (0.05 + 0.95 * shadow) * craters, _Moon);

                color = lerp(color, sun, visible);

                // ---- Nuages, éclairés de l'intérieur sur le beat ----
                UNITY_BRANCH
                if (_Clouds > 0.001 && dir.y > 0.0)
                {
                    float2 plane = dir.xz / (dir.y + 0.18);
                    float drift = _Time.y * 0.012;
                    float cloud = Cloudy(plane * 1.3 + float2(drift, drift * 0.4));
                    half cover = smoothstep(1.0 - _Clouds, 1.35 - _Clouds, cloud + 0.18) * smoothstep(0.0, 0.18, up);
                    half lit = smoothstep(0.35, 0.8, Cloudy(plane * 1.3 + float2(drift, drift * 0.4) + 0.07));
                    half3 cloudColor = _CloudColor.rgb * (0.7 + 0.6 * lit) + _HorizonColor.rgb * 0.18 * (1.0 - up);

                    // La zone qui flashe change toutes les deux secondes environ.
                    float turn = floor(_Time.y * 0.47);
                    half zone = smoothstep(0.45, 0.9, Noise(plane * 0.55 + turn * 7.3));
                    half flash = _BeatPulse * _BeatPulse * zone * _Storm;
                    cloudColor += (_NeonColor.rgb * 0.7 + 0.12) * flash * (0.35 + lit);

                    // Le soleil perce toujours un peu les nuages.
                    color = lerp(color, cloudColor, cover * (0.88 - 0.55 * visible));
                }

                // ---- Faisceaux de concert ----
                float azimuth = atan2(dir.x, dir.z);
                UNITY_BRANCH
                if (_Beams > 0.001 && dir.y > 0.0)
                {
                    half beams = 0;
                    for (int i = 0; i < 7; i++)
                    {
                        float home = (i - 3) * 0.42;
                        float sway = sin(_Time.y * (0.35 + i * 0.06) + i * 2.1) * 0.55;
                        float x = azimuth - home - elevation * sway;
                        float width = 0.018 + elevation * 0.05;
                        beams += exp(-(x * x) / (width * width)) * exp(-elevation * 1.6);
                    }
                    color += lerp(_NeonColor.rgb, half3(1, 1, 1), 0.25) * beams * _Beams * (0.22 + 0.35 * _BeatPulse);
                }

                // ---- Montagnes ----
                float ridge = RidgeHeight(frac(azimuth / 6.2831853 + 0.5)) * radians(_Ridge);
                float above = elevation - ridge;
                float ridgeSoft = max(fwidth(elevation), 1e-4) * 1.5;
                half mountain = saturate(-above / ridgeSoft + 0.5) * step(0.01, _Ridge);
                half crest = exp(-abs(above) / 0.006) * step(0.01, _Ridge);
                half3 ridgeColor = lerp(_RidgeColor.rgb, _HorizonColor.rgb * 0.35, saturate(1.0 - elevation / 0.14) * 0.55);
                color = lerp(color, ridgeColor, mountain);
                color += _NeonColor.rgb * crest * (0.35 + 0.65 * _BeatPulse);

                // ---- Sous l'horizon : le vide ----
                half below = smoothstep(0.0, -0.45, dir.y);
                half3 abyss = lerp(_HorizonColor.rgb * 0.16, _TopColor.rgb * 0.15, below);
                color = lerp(color, abyss, smoothstep(0.004, -0.02, dir.y));

                // Un grain infime évite les bandes dans les dégradés sombres.
                color = max(color, 0.0);
                color += (Hash21(input.positionCS.xy + frac(_Time.y) * 61.0) - 0.5) * (0.0002 + sqrt(color) * 0.006);
                return half4(max(color, 0.0), 1);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
