#ifndef PULP_LIT_INCLUDED
#define PULP_LIT_INCLUDED

// Ce que PulpBlock et PulpFloor ont en commun : lire les sommets, éclairer, projeter une ombre.
// Chaque shader n'écrit que ses couleurs (UnityPerMaterial) et sa fonction PulpSurface.
//
// Les meshes du jeu (voir MeshBuilder.cs) donnent à chaque sommet sa place sur sa face et les deux côtés
// de cette face. On en déduit la distance aux arêtes en mètres, même si l'objet est étiré : les néons
// gardent donc toujours la même épaisseur. Un cube Unity tout simple marche aussi.

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

// 1 sur le beat, puis retombe à 0 (envoyé par RhythmManager à chaque image).
float _BeatPulse;

#define PULP_FAR 1000.0
#define PULP_BAKED 7.0      // repère écrit par MeshBuilder

struct Attributes
{
    float4 positionOS : POSITION;
    float3 normalOS   : NORMAL;
    float4 matter     : COLOR;      // r : néon, g : clarté (0,5 = normale), b : métal, a : laque
    float4 face       : TEXCOORD0;  // xy : place sur la face (0 à 1), z : réaction au beat, w : motif
    float4 faceU      : TEXCOORD1;  // xyz : premier côté de la face, w : repère PULP_BAKED
    float4 faceV      : TEXCOORD2;  // xyz : second côté, w : arêtes allumées (voir EdgeDistances)
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Varyings
{
    float4 positionCS : SV_POSITION;
    float3 positionWS : TEXCOORD0;
    float3 normalWS   : TEXCOORD1;
    float4 edges      : TEXCOORD2;  // distance à chacune des arêtes allumées, en mètres
    float4 face       : TEXCOORD3;  // xy : place sur la face en mètres depuis son milieu, z : beat, w : motif
    half4  matter     : TEXCOORD4;
    float2 faceSize   : TEXCOORD5;  // taille de la face, en mètres
#ifdef _ADDITIONAL_LIGHTS_VERTEX
    half3  vertexLight : TEXCOORD6;
#endif
#if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
    float4 shadowCoord : TEXCOORD7;
#endif
    DECLARE_LIGHTMAP_OR_SH(staticLightmapUV, vertexSH, 8);
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

/// Ce qu'un shader décide pour un point de la surface.
struct PulpPoint
{
    half3 albedo;
    half  metallic;
    half  smoothness;
    half3 emission;
    half  occlusion;
};

// ---------- Outils ----------

// Trait lumineux d'épaisseur constante (en mètres) : net de près, jamais plus fin qu'un pixel de loin.
half NeonLine(float distance, float width)
{
    float pixel = max(fwidth(distance), 1e-5);
    float w = max(width, pixel);
    return saturate((w - distance) / pixel + 0.5) * (width / w);
}

// Distance à la ligne la plus proche d'un quadrillage.
float2 GridDistance(float2 position, float cell)
{
    return abs(frac(position / cell - 0.5) - 0.5) * cell;
}

half GridLines(float2 position, float cell, float width)
{
    float2 d = GridDistance(position, cell);
    float2 pixel = max(fwidth(position), 1e-5);
    float2 w = max(width, pixel);
    float2 lines = saturate((w - d) / pixel + 0.5) * (width / w);
    // Au loin, les lignes se touchent : on s'efface avant que ça ne scintille.
    lines *= saturate(2.0 - pixel * 6.0 / cell);
    return max(lines.x, lines.y);
}

float Hash(float2 p)
{
    float3 q = frac(float3(p.xyx) * 0.1031);
    q += dot(q, q.yzx + 33.33);
    return frac((q.x + q.y) * q.z);
}

// ---------- Faces et arêtes ----------

// Un cube Unity n'a pas nos données : on les retrouve à partir de la position et de la normale.
void FaceOfCube(float3 positionOS, float3 normalOS, out float2 uv, out float3 u, out float3 v)
{
    float3 n = abs(normalOS);
    if (n.x > n.y && n.x > n.z)
    {
        u = float3(0, 0, 1); v = float3(0, 1, 0); uv = positionOS.zy + 0.5;
    }
    else if (n.y > n.z)
    {
        u = float3(1, 0, 0); v = float3(0, 0, 1); uv = positionOS.xz + 0.5;
    }
    else
    {
        u = float3(1, 0, 0); v = float3(0, 1, 0); uv = positionOS.xy + 0.5;
    }
}

// Bits : 1 = bord u=0, 2 = bord u=1, 4 = bord v=0, 8 = bord v=1, 16 = grand côté d'un triangle (u+v=1).
float4 EdgeDistances(float2 uv, float3 u, float3 v, int lit)
{
    float uu = max(dot(u, u), 1e-10);
    float vv = max(dot(v, v), 1e-10);
    float uv2 = dot(u, v);
    float area2 = max(uu * vv - uv2 * uv2, 0.0);
    float3 diagonal = v - u;

    float perU = sqrt(area2 / vv);
    float perV = sqrt(area2 / uu);
    float perD = sqrt(area2 / max(dot(diagonal, diagonal), 1e-10));

    float4 d = PULP_FAR;
    if ((lit & 1) != 0)  d.x = uv.x * perU;
    if ((lit & 2) != 0)  d.y = (1.0 - uv.x) * perU;
    if ((lit & 16) != 0) d.y = (1.0 - uv.x - uv.y) * perD;
    if ((lit & 4) != 0)  d.z = uv.y * perV;
    if ((lit & 8) != 0)  d.w = (1.0 - uv.y) * perV;
    return d;
}

// ---------- Passe éclairée ----------

Varyings PulpVertex(Attributes input)
{
    Varyings output = (Varyings)0;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

    float2 uv = input.face.xy;
    float3 u = input.faceU.xyz;
    float3 v = input.faceV.xyz;
    int lit = (int)(input.faceV.w + 0.5);
    output.face.zw = input.face.zw;
    output.matter = input.matter;

    if (abs(input.faceU.w - PULP_BAKED) > 0.5)
    {
        FaceOfCube(input.positionOS.xyz, input.normalOS, uv, u, v);
        lit = 15;
        output.face.zw = float2(1, 1);
        output.matter = half4(0, 0.5, 0, 0);
    }

    u = mul((float3x3)UNITY_MATRIX_M, u);
    v = mul((float3x3)UNITY_MATRIX_M, v);
    output.edges = EdgeDistances(uv, u, v, lit);
    output.faceSize = float2(length(u), length(v));
    output.face.xy = (uv - 0.5) * output.faceSize;

    VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
    output.positionCS = position.positionCS;
    output.positionWS = position.positionWS;
    output.normalWS = TransformObjectToWorldNormal(input.normalOS);

    OUTPUT_SH4(position.positionWS, output.normalWS, GetWorldSpaceNormalizeViewDir(position.positionWS), output.vertexSH, unused);
#ifdef _ADDITIONAL_LIGHTS_VERTEX
    output.vertexLight = VertexLighting(position.positionWS, output.normalWS);
#endif
#if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
    output.shadowCoord = GetShadowCoord(position);
#endif
    return output;
}

// À écrire dans chaque shader.
PulpPoint PulpSurface(Varyings input, half3 normalWS, half3 viewWS);

void PulpFragment(
    Varyings input
    , out half4 outColor : SV_Target0
#ifdef _WRITE_RENDERING_LAYERS
    , out uint outRenderingLayers : SV_Target1
#endif
)
{
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

    InputData data = (InputData)0;
    data.positionWS = input.positionWS;
    data.normalWS = NormalizeNormalPerPixel(input.normalWS);
    data.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
    data.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
    data.fogCoord = InitializeInputDataFog(float4(input.positionWS, 1.0), 0);

#if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
    data.shadowCoord = input.shadowCoord;
#elif defined(MAIN_LIGHT_CALCULATE_SHADOWS)
    data.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
#endif
#ifdef _ADDITIONAL_LIGHTS_VERTEX
    data.vertexLighting = input.vertexLight;
#endif

#if defined(_SCREEN_SPACE_IRRADIANCE)
    data.bakedGI = SAMPLE_GI(_ScreenSpaceIrradiance, input.positionCS.xy);
#else
    data.bakedGI = SAMPLE_GI(input.staticLightmapUV, input.vertexSH, data.normalWS);
#endif
    data.shadowMask = half4(1, 1, 1, 1);

    PulpPoint p = PulpSurface(input, data.normalWS, data.viewDirectionWS);

    SurfaceData surface = (SurfaceData)0;
    surface.albedo = p.albedo;
    surface.metallic = p.metallic;
    surface.smoothness = p.smoothness;
    surface.emission = p.emission;
    surface.occlusion = p.occlusion;
    surface.normalTS = half3(0, 0, 1);
    surface.alpha = 1;

    half4 color = UniversalFragmentPBR(data, surface);
    color.rgb = MixFog(color.rgb, data.fogCoord);
    outColor = half4(color.rgb, 1);

#ifdef _WRITE_RENDERING_LAYERS
    outRenderingLayers = EncodeMeshRenderingLayer();
#endif
}

// ---------- Passes techniques : ombre, profondeur, normales ----------

struct SimpleAttributes
{
    float4 positionOS : POSITION;
    float3 normalOS   : NORMAL;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct SimpleVaryings
{
    float4 positionCS : SV_POSITION;
    float3 normalWS   : TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

// Remplies par l'URP pendant le rendu des ombres.
float3 _LightDirection;
float3 _LightPosition;

SimpleVaryings PulpShadowVertex(SimpleAttributes input)
{
    SimpleVaryings output = (SimpleVaryings)0;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);

    float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
    float3 normalWS = TransformObjectToWorldNormal(input.normalOS);

#if _CASTING_PUNCTUAL_LIGHT_SHADOW
    float3 lightDirectionWS = normalize(_LightPosition - positionWS);
#else
    float3 lightDirectionWS = _LightDirection;
#endif

    output.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS)));
    return output;
}

half4 PulpShadowFragment(SimpleVaryings input) : SV_TARGET
{
    return 0;
}

SimpleVaryings PulpDepthVertex(SimpleAttributes input)
{
    SimpleVaryings output = (SimpleVaryings)0;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

    output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
    output.normalWS = TransformObjectToWorldNormal(input.normalOS);
    return output;
}

half PulpDepthFragment(SimpleVaryings input) : SV_TARGET
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    return input.positionCS.z;
}

// Normales de la scène : l'occlusion ambiante de l'URP s'en sert.
void PulpNormalsFragment(
    SimpleVaryings input
    , out half4 outNormalWS : SV_Target0
#ifdef _WRITE_RENDERING_LAYERS
    , out uint outRenderingLayers : SV_Target1
#endif
)
{
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

#if defined(_GBUFFER_NORMALS_OCT)
    float2 packed = saturate(PackNormalOctQuadEncode(normalize(input.normalWS)) * 0.5 + 0.5);
    outNormalWS = half4(PackFloat2To888(packed), 0.0);
#else
    outNormalWS = half4(NormalizeNormalPerPixel(input.normalWS), 0.0);
#endif

#ifdef _WRITE_RENDERING_LAYERS
    outRenderingLayers = EncodeMeshRenderingLayer();
#endif
}

#endif
