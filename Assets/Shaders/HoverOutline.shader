Shader "NightShift/HoverOutline"
{
    Properties { [PerRendererData] _MainTex ("Sprite", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float4 _MainTex_TexelSize;
            struct Input { COMMON_2D_INPUTS };
            struct Varyings { COMMON_2D_OUTPUTS };

            Varyings Vert(Input v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                SetUpSpriteInstanceProperties();
                Varyings o = (Varyings)0;
                o.positionCS = TransformObjectToHClip(UnityFlipSprite(v.positionOS, unity_SpriteProps.xy));
                o.uv = v.uv;
                return o;
            }

            half Alpha(float2 uv) { return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).a; }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 step = _MainTex_TexelSize.xy;
                half edge = max(max(Alpha(i.uv + float2(step.x, 0)), Alpha(i.uv - float2(step.x, 0))),
                                max(Alpha(i.uv + float2(0, step.y)), Alpha(i.uv - float2(0, step.y))));
                return half4(1.35h, 0.48h, 0.065h, saturate(edge - Alpha(i.uv)));
            }
            ENDHLSL
        }
    }
}
