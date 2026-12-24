// Sol des arènes : grande dalle sombre et satinée, grille néon en coordonnées monde.
// Sur le beat, une onde part du centre et rallume la grille sur son passage.
Shader "Pulp/Floor"
{
    Properties
    {
        [Header(Couleurs)]
        _BaseColor ("Surface", Color) = (0.071, 0.055, 0.118, 1)
        _NeonColor ("Néon", Color) = (1, 0.176, 0.51, 1)

        [Header(Grille)]
        _CellSize ("Petits carreaux (m)", Range(0.5, 10)) = 2
        _MajorSize ("Grandes lignes (m)", Range(2, 50)) = 10
        _MinorWidth ("Épaisseur des petites lignes (m)", Range(0.002, 0.2)) = 0.015
        _MajorWidth ("Épaisseur des grandes lignes (m)", Range(0.002, 0.3)) = 0.035
        _MinorStrength ("Force des petites lignes", Range(0, 2)) = 0.10
        _MajorStrength ("Force des grandes lignes", Range(0, 4)) = 0.75
        _GridGlow ("Lueur des grandes lignes", Range(0, 0.5)) = 0.05
        _FadeDistance ("Distance où la grille s'efface (m)", Range(20, 400)) = 110

        [Header(Bord du vide)]
        _NeonIntensity ("Force du liseré", Range(0, 8)) = 2.4
        _EdgeWidth ("Épaisseur du liseré (m)", Range(0, 0.5)) = 0.12

        [Header(Beat)]
        _BeatStrength ("Éclat ajouté sur le beat", Range(0, 4)) = 0.45
        _WaveStrength ("Force de l'onde", Range(0, 4)) = 0.9
        _WaveReach ("Portée de l'onde (m)", Range(5, 200)) = 70
        _WaveWidth ("Largeur de l'onde (m)", Range(1, 30)) = 9

        [Header(Surface)]
        _Smoothness ("Brillance", Range(0, 1)) = 0.62
        _Wear ("Irrégularités", Range(0, 1)) = 0.5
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
            float _CellSize;
            float _MajorSize;
            float _MinorWidth;
            float _MajorWidth;
            half _MinorStrength;
            half _MajorStrength;
            half _GridGlow;
            float _FadeDistance;
            half _NeonIntensity;
            float _EdgeWidth;
            half _BeatStrength;
            half _WaveStrength;
            float _WaveReach;
            float _WaveWidth;
            half _Smoothness;
            half _Wear;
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

            // Bruit doux, pour des reflets irréguliers comme sur un sol de concert.
            float SmoothNoise(float2 p)
            {
                float2 cell = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float low = lerp(Hash(cell), Hash(cell + float2(1, 0)), f.x);
                float high = lerp(Hash(cell + float2(0, 1)), Hash(cell + float2(1, 1)), f.x);
                return lerp(low, high, f.y);
            }

            PulpPoint PulpSurface(Varyings input, half3 normalWS, half3 viewWS)
            {
                float2 ground = input.positionWS.xz;
                float far = distance(input.positionWS, _WorldSpaceCameraPos);
                half near = exp(-(far * far) / (_FadeDistance * _FadeDistance));

                // ---- Dalles ----
                float tile = Hash(floor(ground / _CellSize) + 19.0);
                float wear = SmoothNoise(ground * 0.35) * 0.65 + SmoothNoise(ground * 1.7) * 0.35;
                half3 albedo = _BaseColor.rgb * (1.0 + (tile - 0.5) * 0.16 * near);
                half smoothness = _Smoothness * (1.0 - _Wear * 0.55 * wear) - tile * 0.05 * near;

                // ---- Grille ----
                half minor = GridLines(ground, _CellSize, _MinorWidth);
                half major = GridLines(ground, _MajorSize, _MajorWidth);
                float2 toMajor = GridDistance(ground, _MajorSize);
                half glow = exp(-min(toMajor.x, toMajor.y) / 0.45) * _GridGlow;
                // Petite croix plus vive aux croisements : on y mesure sa vitesse du coin de l'œil.
                half cross = major * saturate(1.0 - max(toMajor.x, toMajor.y) / 0.9);

                // ---- Beat : éclat général et onde qui part du centre ----
                float wave = length(ground) - (1.0 - _BeatPulse) * _WaveReach;
                half ring = exp(-(wave * wave) / (_WaveWidth * _WaveWidth)) * _BeatPulse * _WaveStrength;
                half boost = 1.0 + _BeatPulse * _BeatStrength + ring * 2.0;

                half grid = (minor * _MinorStrength + major * _MajorStrength + cross * 0.8) * near + glow;
                half3 emission = _NeonColor.rgb * (grid * boost + ring * 0.035);
                // Le trait le plus vif tire vers le blanc, comme un vrai néon.
                emission += (major * 0.10 + cross * 0.25) * near * boost * _MajorStrength;

                // ---- Liseré au bord du vide : on voit toujours où le sol s'arrête ----
                float d = min(min(input.edges.x, input.edges.y), min(input.edges.z, input.edges.w));
                half core = NeonLine(d, _EdgeWidth);
                half halo = exp(-max(d, 0.0) / 0.9) * 0.10 * step(d, PULP_FAR * 0.5);
                half beat = 1.0 + _BeatPulse * _BeatStrength;
                emission += (_NeonColor.rgb * (core + halo) + 0.25 * core) * _NeonIntensity * beat;

                PulpPoint p;
                p.albedo = albedo;
                p.metallic = 0;
                p.smoothness = saturate(smoothness);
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
