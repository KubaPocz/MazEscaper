// Cień muru labiryntu, który wpełza do osady i omija światło. Dane co klatkę podaje LivingShadow.cs.
Shader "MazEscaper/LivingShadow"
{
    Properties
    {
        _Ink ("Kolor", Color) = (0.07, 0.09, 0.13, 1)
        _Darkness ("Krycie", Range(0, 1)) = 0.86
        _HighDarkness ("Krycie na wysokich rzeczach", Range(0, 1)) = 0.54
        _Scale ("Gęstość kłębów", Float) = 0.16
        _Reach ("Poszarpanie brzegu w metrach", Float) = 17
        _Speed ("Szybkość", Float) = 0.05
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

            #define MAX_LIGHTS 16

            half4 _Ink;
            float _Darkness, _HighDarkness, _Scale, _Reach, _Speed;
            float _Strength;
            // xy: skąd idzie cień, z: jak daleko od środka osady ma brzeg.
            float4 _Front;
            // xy: miejsce na ziemi, z: promień, do którego cień nie wchodzi.
            float4 _Lights[MAX_LIGHTS];
            int _LightCount;

            half4 Fragment(float4 pixel : SV_POSITION) : SV_Target
            {
                float3 world = InkWorldPoint(pixel);
                float flow = InkFlow(world.xz * _Scale, _Speed) - 0.5;
                float depth = dot(world.xz, _Front.xy) - _Front.z + flow * _Reach;
                for (int i = 0; i < _LightCount; i++)
                    depth = min(depth, distance(world.xz, _Lights[i].xy) - _Lights[i].z + flow * _Reach * 0.5);

                float ink = smoothstep(0, 1.1, depth);
                // Przed brzegiem idzie lżejszy półcień.
                float veil = smoothstep(-3.2, 0, depth) * 0.38;
                float dark = lerp(_Darkness, _HighDarkness, saturate((world.y - 1) / 9));
                return half4(_Ink.rgb, max(ink * dark, veil) * _Strength);
            }
            ENDHLSL
        }
    }
}
