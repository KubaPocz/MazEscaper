// Ciemny, płynący dym nad nieznanymi strefami labiryntu, złożony z warstw na różnej wysokości, więc ma głębię. Mapę stref podaje LabyrinthFog.cs.
Shader "MazEscaper/LabyrinthFog"
{
    Properties
    {
        _Ink ("Kolor", Color) = (0.07, 0.09, 0.13, 1)
        _Smoke ("Kłęby", Color) = (0.24, 0.29, 0.35, 1)
        _Clue ("Kłęby nad strefą pasującą do wskazówek", Color) = (0.62, 0.37, 0.14, 1)
        _Darkness ("Krycie", Range(0, 1)) = 0.8
        _Scale ("Gęstość kłębów", Float) = 0.017
        _Speed ("Szybkość", Float) = 0.09
        _Fill ("Gęstość: ile dymu jest nawet między kłębami", Range(0, 1)) = 0.45
        _Height ("Wysokość kłębów w metrach", Float) = 30
        _Groove ("Głębokość bruzd na granicach stref", Range(0, 1)) = 0.9
        [NoScaleOffset] _Zones ("Strefy", 2D) = "black" {}
        [NoScaleOffset] _OldZones ("Strefy przed zmianą", 2D) = "black" {}
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+900" "RenderType" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite Off
            ZTest Always
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex InkVertex
            #pragma fragment Fragment
            #include "Ink.hlsl"

            half4 _Ink, _Smoke, _Clue;
            float _Darkness, _Scale, _Speed, _Height, _Fill, _Groove;
            float _Strength;
            // Połowa boku mapy stref w metrach.
            float _HalfSize;
            // Wyżej wiszą oznaczenia: cel, droga i zamykane przejścia. Mgła ich nie zakrywa.
            float _Top;
            float _Blend;
            TEXTURE2D(_Zones);
            TEXTURE2D(_OldZones);
            SAMPLER(sampler_Zones);

            #define LAYERS 12
            // Najniższa warstwa leży tuż nad dachami nieznanych stref.
            #define BOTTOM 0.75

            // r: strefa nieznana, g: do tego pasuje do wskazówek, b: granica stref.
            float3 ZoneAt(float2 place)
            {
                float2 uv = place / _HalfSize * 0.5 + 0.5;
                return lerp(SAMPLE_TEXTURE2D_LOD(_OldZones, sampler_Zones, uv, 0).rgb,
                    SAMPLE_TEXTURE2D_LOD(_Zones, sampler_Zones, uv, 0).rgb, _Blend);
            }

            // Jak wysoko (0..1) sięga dym w tym miejscu; bend przesuwa kłęby, żeby się przelewały.
            float SmokeTop(float2 place, float2 bend, float3 zone)
            {
                float2 p = place * _Scale * 1.9 + bend;
                float2 drift = float2(_Time.y, -_Time.y * 0.7) * _Speed;
                float shape = InkNoise(p + drift) * 0.58 + InkNoise(p * 2.1 - drift * 1.6 + 4.7) * 0.28 + InkNoise(p * 4.4 + drift * 2.3 + 9.2) * 0.14;
                return lerp(_Fill, 1, smoothstep(0.18, 0.8, shape)) * smoothstep(0.15, 0.85, zone.r) * (1 - zone.b * _Groove);
            }

            half4 Fragment(float4 pixel : SV_POSITION) : SV_Target
            {
                float3 world = InkWorldPoint(pixel);
                // Oznaczenia celu i drogi są nad dymem.
                clip(_Top - world.y);
                float3 view = -GetWorldSpaceNormalizeViewDir(world);
                float2 slide = view.xz / view.y;
                float floorY = _Top * BOTTOM;
                float2 middle = world.xz + slide * (floorY - world.y);
                clip(ZoneAt(middle).r + ZoneAt(middle + slide * _Height).r - 0.004);

                float2 bend = float2(InkClouds(middle * _Scale + _Time.y * _Speed * 0.5), InkClouds(middle * _Scale + 7.3 - _Time.y * _Speed * 0.4)) * 1.5;
                half3 color = 0;
                float seen = 1;
                // Od góry do dołu: warstwa bliższa kamery zasłania dalsze.
                for (int i = LAYERS - 1; i >= 0; i--)
                {
                    float level = (i + 0.5) / LAYERS;
                    float y = floorY + level * _Height;
                    if (y < world.y)
                        break;
                    float2 place = world.xz + slide * (y - world.y);
                    float3 zone = ZoneAt(place);
                    if (zone.r < 0.01)
                        continue;
                    float top = SmokeTop(place, bend, zone);
                    float cover = smoothstep(0, 0.22, top - level) * 0.62;
                    if (cover <= 0)
                        continue;
                    // Kłąb od strony światła jest jaśniejszy, a za wyższym kłębem leży cień.
                    float toLight = SmokeTop(place + float2(0.17, 0.12) / _Scale, bend, zone);
                    float light = saturate(0.5 + (top - toLight) * 2.2) * lerp(0.25, 1, level);
                    float clue = saturate(zone.g / max(zone.r, 0.01));
                    half3 lit = lerp(_Smoke.rgb * 1.9, _Clue.rgb * 0.95, clue);
                    color += seen * cover * (lerp(_Ink.rgb, _Clue.rgb * 0.12, clue) + lit * light);
                    seen *= 1 - cover;
                }

                // Pod dymem leży czerń, w której giną dachy.
                float3 under = ZoneAt(middle);
                float base = smoothstep(0.25, 0.75, under.r) * _Darkness;
                float underClue = saturate(under.g / max(under.r, 0.01));
                color += seen * base * lerp(_Ink.rgb, _Clue.rgb * 0.2, underClue);
                seen *= 1 - base;
                float alpha = 1 - seen;
                return half4(color / max(alpha, 0.001), alpha * _Strength);
            }
            ENDHLSL
        }
    }
}
