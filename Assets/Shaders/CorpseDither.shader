Shader "NightShift/CorpseDither"
{
    Properties
    {
        [PerRendererData] _MainTex("Sprite", 2D) = "white" {}
        _MaskTex("Mask", 2D) = "white" {}
        _NormalMap("Normal", 2D) = "bump" {}
        _Emission("Emission", Float) = 0
        [PerRendererData] _DitherStep("Removed cells", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"
            struct Attributes { COMMON_2D_INPUTS };
            struct Varyings { COMMON_2D_LIT_OUTPUTS };
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Lit2DCommon.hlsl"
            float4 _MainTex_TexelSize;
            CBUFFER_START(UnityPerMaterial)
                float _DitherStep;
                float _Emission;
            CBUFFER_END

            Varyings Vert(Attributes v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                SetUpSpriteInstanceProperties();
                v.positionOS = UnityFlipSprite(v.positionOS, unity_SpriteProps.xy);
                return CommonLitVertex(v);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                const uint bayer[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
                uint2 pixel = (uint2)floor(i.uv * _MainTex_TexelSize.zw) & 3u;
                clip((float)bayer[pixel.y * 4u + pixel.x] - _DitherStep);
                if (_Emission > 0.5) return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                return CommonLitFragment(i, half4(1, 1, 1, 1));
            }
            ENDHLSL
        }
    }
}
