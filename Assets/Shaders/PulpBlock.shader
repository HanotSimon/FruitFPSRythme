// Murs, plateformes et objets du décor : surface sombre, arêtes néon toujours de la même épaisseur.
// Les néons brillent plus fort sur le beat.
Shader "Pulp/Block"
{
    Properties
    {
        [Header(Couleurs)]
        _BaseColor ("Surface", Color) = (0.094, 0.071, 0.157, 1)
        _NeonColor ("Néon", Color) = (1, 0.176, 0.51, 1)

        [Header(Neons)]
        _NeonIntensity ("Force des néons", Range(0, 8)) = 2.2
        _BeatStrength ("Force ajoutée sur le beat", Range(0, 4)) = 1.1
        _EdgeWidth ("Épaisseur des arêtes (m)", Range(0, 0.5)) = 0.06
        _GlowWidth ("Lueur autour des arêtes (m)", Range(0.01, 3)) = 0.55
        _GlowStrength ("Force de cette lueur", Range(0, 1)) = 0.10

        [Header(Surface)]
        _GridSize ("Quadrillage (m)", Range(0.25, 10)) = 2
        _GridStrength ("Force du quadrillage", Range(0, 1)) = 0.35
        _Smoothness ("Brillance", Range(0, 1)) = 0.45
        _Rim ("Contour éclairci", Range(0, 1)) = 0.25

        [Header(Motifs animes)]
        _ScrollSpeed ("Défilement des chevrons (m par s)", Range(0, 40)) = 6
        _Equalizer ("Égaliseur sur les murs", Range(0, 1)) = 0.35
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "UniversalMaterialType" = "Lit"
            "IgnoreProjector" = "True"
        }
        LOD 300

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        // Identique dans toutes les passes : condition du SRP Batcher.
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half4 _NeonColor;
            half _NeonIntensity;
            half _BeatStrength;
            float _EdgeWidth;
            float _GlowWidth;
            half _GlowStrength;
            float _GridSize;
            half _GridStrength;
            half _Smoothness;
            half _Rim;
            float _ScrollSpeed;
            half _Equalizer;
        CBUFFER_END

        #include "PulpLit.hlsl"
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex PulpVertex
            #pragma fragment PulpFragment

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _SCREEN_SPACE_IRRADIANCE
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #pragma multi_compile_instancing
            #pragma instancing_options renderinglayer

            // Motifs (numéros de Pattern dans MeshBuilder.cs)
            #define PATTERN_PANELS    1
            #define PATTERN_GRILLE    2
            #define PATTERN_CHEVRONS  3
            #define PATTERN_EQUALIZER 4
            #define PATTERN_GROOVES   5

            PulpPoint PulpSurface(Varyings input, half3 normalWS, half3 viewWS)
            {
                half neonPart = input.matter.r;
                half shade = input.matter.g * 2.0;
                half metal = input.matter.b;
                half paint = input.matter.a;
                half reaction = input.face.z;
                int pattern = (int)(input.face.w + 0.5);

                half beat = 1.0 + _BeatPulse * _BeatStrength * reaction;
                half3 neon = _NeonColor.rgb * _NeonIntensity;
                half facing = saturate(dot(normalWS, viewWS));

                // Surface : la couleur du matériau, ou une laque de la couleur du néon.
                half3 albedo = lerp(_BaseColor.rgb, _NeonColor.rgb * 0.42 + 0.02, paint) * shade;
                half smoothness = lerp(_Smoothness, 0.82, paint);
                half3 emission = 0;

                // ---- Motifs ----
                UNITY_BRANCH
                if (pattern == PATTERN_PANELS)
                {
                    half lines = GridLines(input.face.xy, _GridSize, 0.018);
                    albedo *= 1.0 + 0.10 * (Hash(floor(input.face.xy / _GridSize + 0.5) + 7.0) - 0.5);
                    emission += _NeonColor.rgb * lines * _GridStrength * 0.14 * beat;
                }
                else if (pattern == PATTERN_GRILLE)
                {
                    // Tissu de façade d'ampli : trame fine en diagonale.
                    float2 weave = float2(input.face.x + input.face.y, input.face.x - input.face.y);
                    albedo *= 0.55 + 0.9 * GridLines(weave, 0.16, 0.035);
                    smoothness = 0.15;
                }
                else if (pattern == PATTERN_CHEVRONS)
                {
                    // Flèches lumineuses qui filent dans le sens de la poussée.
                    float x = abs(input.face.x);
                    float along = input.face.y - _Time.y * _ScrollSpeed;
                    float wave = frac((along + x) / 2.4);
                    float edge = fwidth(along) + fwidth(x);
                    half band = smoothstep(0.52 - edge, 0.52 + edge, wave) * (1.0 - smoothstep(0.94 - edge, 0.94 + edge, wave));
                    band *= saturate((input.faceSize.x * 0.5 - 0.28 - x) / max(fwidth(x), 1e-4));
                    emission += neon * band * (0.35 + 0.65 * wave) * beat * 0.8;
                    albedo *= 0.6;
                }
                else if (pattern == PATTERN_EQUALIZER)
                {
                    // Le mur joue la musique : des barres qui montent sur le beat.
                    float column = floor(input.face.x);
                    float height = input.face.y + input.faceSize.y * 0.5;
                    half level = Hash(float2(column, floor(_Time.y * 6.0)));
                    level = input.faceSize.y * (0.06 + 0.50 * level * (0.25 + 0.75 * _BeatPulse));
                    float2 cell = float2(abs(frac(input.face.x) - 0.5), abs(frac(height * 2.0) - 0.5));
                    half bar = step(cell.x, 0.36) * step(cell.y, 0.34) * step(height, level);
                    half lines = GridLines(input.face.xy, _GridSize * 2.0, 0.02);
                    half faint = saturate(1.0 - fwidth(input.face.x) * 1.5);
                    emission += _NeonColor.rgb * (bar * _Equalizer * faint * (0.25 + 0.75 * _BeatPulse) + lines * _GridStrength * 0.12 * beat);
                }
                else if (pattern == PATTERN_GROOVES)
                {
                    // Sillons d'une cymbale ou d'un disque.
                    half groove = GridLines(input.face.yy, 0.09, 0.02);
                    albedo *= 1.0 - 0.35 * groove;
                    smoothness -= 0.25 * groove;
                }

                // ---- Arêtes néon ----
                float d = min(min(input.edges.x, input.edges.y), min(input.edges.z, input.edges.w));
                half core = NeonLine(d, _EdgeWidth);
                half halo = exp(-max(d, 0.0) / _GlowWidth) * _GlowStrength * step(d, PULP_FAR * 0.5);
                half3 edgeColor = neon + half3(0.35, 0.35, 0.35) * _NeonIntensity * core * 0.6;
                emission += edgeColor * core * beat + neon * halo * beat;

                // ---- Pièces entièrement en néon : cœur presque blanc, bords colorés ----
                half3 tube = lerp(neon, neon * 0.45 + _NeonIntensity * 0.75, facing * facing * 0.55);
                emission += tube * neonPart * beat;

                // Contour éclairci : la silhouette se détache du fond sombre.
                emission += _NeonColor.rgb * pow(1.0 - facing, 4.0) * _Rim * 0.35 * (1.0 - neonPart);

                PulpPoint p;
                p.albedo = lerp(albedo, albedo * 0.25 + 0.46 * shade, metal) * (1.0 - neonPart);
                p.metallic = metal;
                p.smoothness = saturate(lerp(smoothness, smoothness * 0.3 + 0.58, metal));
                p.emission = emission;
                p.occlusion = 1;
                return p;
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex PulpShadowVertex
            #pragma fragment PulpShadowFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex PulpDepthVertex
            #pragma fragment PulpDepthFragment
            #pragma multi_compile_instancing
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex PulpDepthVertex
            #pragma fragment PulpNormalsFragment
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile_instancing
            ENDHLSL
        }
    }

    Fallback "Hidden/Universal Render Pipeline/FallbackError"
}
