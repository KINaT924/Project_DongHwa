Shader "DongHwa/Wound Flash"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            struct Varying
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };
            Varying vert(float3 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                SetUpSpriteInstanceProperties();
                Varying result;
                result.pos = TransformObjectToHClip(UnityFlipSprite(positionOS, unity_SpriteProps.xy));
                result.uv = uv;
                return result;
            }

            half4 frag(Varying input) : SV_Target
            {
                half4 sampleColor = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                // Keep the darkest outlines and fur highlights visible through the flash.
                half light = saturate(dot(sampleColor.rgb, half3(.27, .57, .16)) * 6.0h);
                sampleColor.rgb = lerp(sampleColor.rgb, half3(1, .82, .56), .25h + .56h * light);
                return sampleColor;
            }
            ENDHLSL
        }
    }
}
