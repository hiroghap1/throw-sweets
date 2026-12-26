// 背景とテーブルクロス。絵をそのままの明るさで描き、_Blend で次の絵へゆっくり変わる（昼 → 夕方 → 夜）
Shader "Poitto/Scenery"
{
    Properties
    {
        _MainTex ("いまの絵", 2D) = "white" {}
        [NoScaleOffset] _NextTex ("次の絵", 2D) = "white" {}
        _Blend ("次の絵の割合", Range(0, 1)) = 0
        _Color ("色", Color) = (1, 1, 1, 1)
        [HideInInspector] _SrcBlend ("Src", Float) = 1
        [HideInInspector] _DstBlend ("Dst", Float) = 0
        [HideInInspector] _ZWrite ("ZWrite", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_NextTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _Color;
                half _Blend;
                float _SrcBlend, _DstBlend, _ZWrite;
            CBUFFER_END
            struct Input { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct Varying { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            Varying vert(Input v)
            {
                Varying o;
                o.pos = TransformObjectToHClip(v.vertex.xyz);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }
            half4 frag(Varying i) : SV_Target
            {
                half4 a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                half4 b = SAMPLE_TEXTURE2D(_NextTex, sampler_MainTex, i.uv);
                return lerp(a, b, _Blend) * _Color;
            }
            ENDHLSL
        }
    }
}
