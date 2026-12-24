// Le néon de Pulp Riff : cœur blanc, halo coloré, bords doux. Un seul shader pour tous les effets.
//
// La lumière s'ajoute au décor (mélange additif), mais « Cache le décor » l'assombrit un peu derrière :
// sans ça, un éclair rose disparaîtrait complètement devant un mur blanc. À 0, c'est un additif pur.
//
// Formes :
//   Auto   traits et disques : les bords s'adoucissent selon les UV (0 à 1). Un maillage sans UV reste plein.
//   Plein  toute la surface éclaire, sans bord doux.
//   Coque  enveloppe lumineuse autour d'un modèle (matériau ajouté à un fruit) : surtout les contours.
//   Boule  boule de feu bouillonnante d'une explosion.
//   Onde   onde de choc projetée sur le décor, à une distance exacte du centre.
//
// Marche sur MeshRenderer, LineRenderer, TrailRenderer, ParticleSystem et SkinnedMeshRenderer.
Shader "PulpRiff/Glow"
{
    Properties
    {
        [Header(Couleur)]
        _BaseColor ("Couleur (plus de 1 : plus lumineux)", Color) = (1, 1, 1, 1)
        _Intensity ("Intensité", Range(0, 12)) = 1
        _Occlusion ("Cache le décor derrière", Range(0, 1)) = 0.5

        [Header(Forme)]
        [Enum(Auto, 0, Plein, 1, Coque, 2, Boule, 3, Onde, 4)] _Shape ("Forme", Float) = 0
        _CoreSize ("Largeur du coeur blanc", Range(0, 1)) = 0.3
        _CoreWhite ("Blancheur du coeur", Range(0, 1)) = 0.85
        _HaloPower ("Finesse du halo", Range(0.5, 6)) = 2.2

        [Header(Coque)]
        _RimPower ("Finesse du contour", Range(0.5, 8)) = 2.5
        _RimFill ("Lumière au centre", Range(0, 1)) = 0.12
        _Inflate ("Gonflement (m)", Range(0, 1)) = 0

        [Header(Boule et onde)]
        [NoScaleOffset] _NoiseMap ("Bruit", 2D) = "gray" {}
        _Progress ("Avancement", Range(0, 1.2)) = 0

        [Header(Fondus)]
        _SoftDistance ("Fondu contre le décor (m)", Range(0, 3)) = 0
        _NearFade ("Fondu devant la caméra (m)", Range(0, 5)) = 0

        [Header(Options)]
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Faces cachées", Float) = 0
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("Test de profondeur", Float) = 4
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            // Sans LightMode : URP dessine cette passe avec les objets transparents, comme son propre shader Unlit.
            Name "Glow"

            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest [_ZTest]
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex GlowVertex
            #pragma fragment GlowFragment

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            #define SHAPE_AUTO 0
            #define SHAPE_FULL 1
            #define SHAPE_SHELL 2
            #define SHAPE_BALL 3
            #define SHAPE_WAVE 4

            // La sphère qui porte l'onde dépasse un peu de son rayon, pour que la ligne ne soit pas coupée.
            #define WAVE_MARGIN 1.15

            TEXTURE2D(_NoiseMap);
            SAMPLER(sampler_NoiseMap);

            // Tout doit être ici, dans cet ordre, pour que le SRP Batcher regroupe les objets.
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float _Intensity;
                float _Occlusion;
                float _Shape;
                float _CoreSize;
                float _CoreWhite;
                float _HaloPower;
                float _RimPower;
                float _RimFill;
                float _Inflate;
                float _Progress;
                float _SoftDistance;
                float _NearFade;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 color      : COLOR;
                float4 uv         : TEXCOORD0;  // pinceau (GlowBrush) : xy = position dans la forme × w, z = 1, w = diviseur
                float4 style      : TEXCOORD2;  // pinceau : cœur blanc, cache le décor, fondu décor, fondu caméra
                float2 noise      : TEXCOORD3;  // pinceau : quantité de bruit, graine
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 light      : TEXCOORD0;  // rgb = lumière, a = opacité
                float4 uv         : TEXCOORD1;
                float4 style      : TEXCOORD2;
                float4 position   : TEXCOORD3;  // xyz = position dans le monde, w = distance devant la caméra
                float3 normalWS   : TEXCOORD4;
                float2 noise      : TEXCOORD5;
            };

            float Peak(float3 color)
            {
                return max(color.r, max(color.g, color.b));
            }

            float Noise(float2 uv)
            {
                return SAMPLE_TEXTURE2D_LOD(_NoiseMap, sampler_NoiseMap, uv, 0).r;
            }

            // Bruit posé sur une sphère sans couture : trois projections mélangées selon la direction.
            float SphereNoise(float3 direction, float scale, float3 offset)
            {
                float3 weight = direction * direction;
                weight *= weight;
                weight /= weight.x + weight.y + weight.z + 1e-5;
                float3 p = direction * scale + offset;
                return Noise(p.yz) * weight.x + Noise(p.zx) * weight.y + Noise(p.xy) * weight.z;
            }

            float3 ObjectCenter()
            {
                float4x4 toWorld = GetObjectToWorldMatrix();
                return float3(toWorld._m03, toWorld._m13, toWorld._m23);
            }

            float ObjectScale()
            {
                float4x4 toWorld = GetObjectToWorldMatrix();
                return length(float3(toWorld._m00, toWorld._m10, toWorld._m20));
            }

            // Unity convertit _BaseColor de l'écran vers la lumière, et élève au passage l'intensité à la puissance 2,2.
            // On rend à l'intensité sa vraie valeur : NeonStyle.Glow(rose, 3) donne bien trois fois plus de lumière rose.
            float3 BaseLight()
            {
                float3 light = max(_BaseColor.rgb, 0);
                float peak = Peak(light);
                if (peak > 1)
                    light *= pow(peak, 1 / 2.2) / peak;
                return light * _Intensity;
            }

            Varyings GlowVertex(Attributes input)
            {
                Varyings output;

                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);

                if (_Shape > SHAPE_SHELL - 0.5 && _Shape < SHAPE_SHELL + 0.5)
                {
                    positionWS += normalWS * _Inflate;
                }
                else if (_Shape > SHAPE_BALL - 0.5 && _Shape < SHAPE_BALL + 0.5)
                {
                    // La boule bouillonne : sa surface se gonfle et se creuse.
                    float3 center = ObjectCenter();
                    float3 outward = positionWS - center;
                    float3 direction = normalize(outward + float3(0, 1e-5, 0));
                    float bump = SphereNoise(direction, 0.42, center * 0.137 + float3(0, -0.35, 0.2) * _Progress);
                    positionWS = center + outward * (0.72 + 0.62 * bump);
                    normalWS = direction;
                }

                output.positionCS = TransformWorldToHClip(positionWS);
                output.light = float4(input.color.rgb * BaseLight(), input.color.a * _BaseColor.a);
                output.uv = input.uv;
                output.style = input.style;
                output.position = float4(positionWS, -TransformWorldToView(positionWS).z);
                output.normalWS = normalWS;
                output.noise = input.noise;
                return output;
            }

            // Distance au « squelette » d'un trait ou d'un disque (0 au centre, 1 au bord), devinée d'après les UV :
            // un carré donne un disque, un rectangle allongé donne un trait aux bouts ronds.
            float CapsuleDistance(float2 uv, float2 slope)
            {
                if (max(slope.x, slope.y) < 1e-7)
                    return -1;                                  // pas d'UV : surface pleine

                float2 halfSize = 0.5 / max(slope, 1e-7);       // demi-taille de la forme, en pixels
                float radius = min(halfSize.x, halfSize.y);
                float2 fromCenter = abs(uv - 0.5);
                fromCenter *= step(fromCenter, 0.5001);         // UV répétées le long d'un trait : pas de bout au milieu
                float2 corner = max(fromCenter * 2 * halfSize - (halfSize - radius), 0) / radius;
                return length(corner);
            }

            // Boule de feu : cœur blanc face à la caméra, bords colorés, puis elle se troue et se dissipe.
            void Ball(float3 positionWS, float3 normalWS, float3 viewWS, out float mask, out float white, out float heat)
            {
                float3 direction = normalize(normalWS);
                float3 offset = ObjectCenter() * 0.137 + float3(0, -0.35, 0.2) * _Progress;
                float noise = SphereNoise(direction, 0.42, offset) * 0.62 + SphereNoise(direction, 1.15, offset * 1.7) * 0.38;
                float facing = saturate(dot(direction, viewWS));

                // Le seuil monte avec l'âge : ce qui est en dessous a déjà brûlé.
                float burned = saturate((_Progress - 0.22) / 0.78) * 0.9 + 0.02;
                float left = noise + facing * 0.12 - burned;
                mask = smoothstep(-0.03, 0.05, left) * smoothstep(0, 0.35, facing);

                heat = saturate(facing * 0.9 + (noise - 0.5) * 1.6 - _Progress * 1.05 + 0.18);
                float ember = 1 - saturate(left / 0.09);        // les bords des trous rougeoient
                white = smoothstep(0.42, 0.85, heat);
                heat = 0.25 + heat * 1.1 + ember * 0.9;
            }

            // Onde de choc : retrouve la position du décor sous le pixel, et éclaire à la bonne distance du centre.
            void Wave(float4 positionCS, out float mask, out float white)
            {
                float2 screenUV = GetNormalizedScreenSpaceUV(positionCS);
                float3 surface = ComputeWorldSpacePosition(screenUV, SampleSceneDepth(screenUV), UNITY_MATRIX_I_VP);
                float radius = ObjectScale() / WAVE_MARGIN;
                float3 outward = surface - ObjectCenter();
                float reach = length(outward) / radius;         // 1 = bord exact de la zone

                float3 direction = outward / max(length(outward), 1e-4);
                float ripple = SphereNoise(direction, 0.9, float3(0.3, 0.1, 0.7) + ObjectCenter() * 0.137) - 0.5;

                float front = _Progress;
                float behind = front - reach;                   // positif : l'onde est déjà passée par là
                float width = max(0.012, 0.16 / radius);        // ligne d'environ 16 cm, visible aussi sur les petites ondes
                float wake = pow(saturate(1 - behind / (0.42 + ripple * 0.3)), 3) * step(0, behind);
                float edge = 1 - smoothstep(width * 0.35, width, abs(behind - width * 0.5));

                white = edge;
                mask = max(edge, wake * (0.42 + ripple * 0.7)) * step(reach, 1.02);
            }

            half4 GlowFragment(Varyings input) : SV_Target
            {
                // Les dérivées se calculent avant tout branchement.
                float2 slope = float2(length(float2(ddx(input.uv.x), ddy(input.uv.x))),
                                      length(float2(ddx(input.uv.y), ddy(input.uv.y))));

                int shape = (int)(_Shape + 0.5);
                bool brush = input.uv.z > 0.5;

                float3 tint = input.light.rgb;
                float occlusion = brush ? input.style.y : _Occlusion;
                float softDistance = brush ? input.style.z : _SoftDistance;
                float nearFade = brush ? input.style.w : _NearFade;

                float mask = 1;         // présence de la lumière
                float white = 0;        // part de blanc
                float power = 1;        // force de la lumière

                if (shape == SHAPE_AUTO)
                {
                    float2 p = input.uv.xy / max(input.uv.w, 1e-5);
                    float d = brush ? length(p) : CapsuleDistance(input.uv.xy, slope);
                    float core = brush ? input.style.x : _CoreSize;

                    // Flammes et fumée : le bruit ronge les bords. Tout s'éteint avant le bord du carré, qui ne se devine jamais.
                    float inside = 1;
                    bool grainy = brush && input.noise.x > 0;
                    if (grainy)
                    {
                        inside = smoothstep(1, 0.55, d);
                        float2 drift = float2(input.noise.y * 7.31, input.noise.y * 3.77 - _Time.y * 0.35);
                        float grain = Noise(p * 0.21 + drift) * 0.65 + Noise(p * 0.47 - drift.yx) * 0.35;
                        d += (0.55 - grain) * 2 * input.noise.x;
                    }

                    mask = grainy ? smoothstep(0, 0.8, 1 - d) * inside : pow(saturate(1 - d), _HaloPower);
                    white = core > 0 && d >= 0 ? 1 - smoothstep(core * 0.45, core, d) : 0;
                    power = 1 + white;
                    mask = max(mask, white);
                }
                else if (shape == SHAPE_SHELL)
                {
                    float3 viewWS = GetWorldSpaceNormalizeViewDir(input.position.xyz);
                    float facing = abs(dot(normalize(input.normalWS + float3(0, 1e-5, 0)), viewWS));
                    float rim = pow(saturate(1 - facing), _RimPower);
                    mask = lerp(_RimFill, 1, rim);
                    white = rim * rim * rim * 0.6;
                }
                else if (shape == SHAPE_BALL)
                {
                    Ball(input.position.xyz, input.normalWS, GetWorldSpaceNormalizeViewDir(input.position.xyz), mask, white, power);
                }
                else if (shape == SHAPE_WAVE)
                {
                    Wave(input.positionCS, mask, white);
                    power = 1 + white * 1.5;
                }

                float fade = input.light.a;
                if (softDistance > 0 && shape != SHAPE_WAVE)
                {
                    float scene = LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(input.positionCS)), _ZBufferParams);
                    fade *= saturate((scene - input.position.w) / softDistance);
                }
                if (nearFade > 0)
                    fade *= saturate((input.position.w - _ProjectionParams.y) / nearFade);

                float3 light = lerp(tint, Peak(tint).xxx, white * _CoreWhite) * power;
                return half4(light * (mask * fade), saturate(occlusion * mask * fade));
            }
            ENDHLSL
        }
    }

    Fallback Off
}
