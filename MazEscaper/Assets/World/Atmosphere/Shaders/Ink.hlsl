// Wspólny szum żywego cienia i mgły labiryntu oraz punkt świata pod pikselem.
#ifndef MAZESCAPER_INK_INCLUDED
#define MAZESCAPER_INK_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

// Siatka ma rogi od -1 do 1 i zakrywa cały ekran, gdziekolwiek stoi obiekt.
float4 InkVertex(float4 corner : POSITION) : SV_POSITION
{
    return float4(corner.xy, UNITY_NEAR_CLIP_VALUE, 1);
}

float3 InkWorldPoint(float4 pixel)
{
    float2 uv = pixel.xy / _ScaledScreenParams.xy;
    return ComputeWorldSpacePosition(uv, SampleSceneDepth(uv), UNITY_MATRIX_I_VP);
}

float InkHash(float2 p)
{
    p = frac(p * float2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return frac(p.x * p.y);
}

float InkNoise(float2 p)
{
    float2 cell = floor(p);
    float2 f = frac(p);
    f = f * f * (3 - 2 * f);
    return lerp(lerp(InkHash(cell), InkHash(cell + float2(1, 0)), f.x),
        lerp(InkHash(cell + float2(0, 1)), InkHash(cell + 1), f.x), f.y);
}

float InkClouds(float2 p)
{
    float size = 0.5;
    float sum = 0;
    for (int i = 0; i < 5; i++)
    {
        sum += size * InkNoise(p);
        p = mul(float2x2(1.6, 1.2, -1.2, 1.6), p);
        size *= 0.5;
    }
    return sum;
}

// Kłęby, które powoli się przelewają: szum przesunięty innym szumem.
float InkFlow(float2 p, float speed)
{
    float2 bend = float2(InkClouds(p + _Time.y * speed), InkClouds(p + 7.3 - _Time.y * speed * 0.8));
    return InkClouds(p * 1.4 + bend * 2.4);
}

#endif
