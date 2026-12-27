Shader "DongHwa/Moon Double"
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
                half4 tint : COLOR;
            };
            Varying vert(float3 positionOS : POSITION, float2 uv : TEXCOORD0, half4 tint : COLOR)
            {
                SetUpSpriteInstanceProperties();
                Varying result;
                result.pos = TransformObjectToHClip(UnityFlipSprite(positionOS, unity_SpriteProps.xy));
                result.uv = uv;
                result.tint = tint * unity_SpriteColor;
                return result;
            }

            half4 frag(Varying input) : SV_Target
            {
                half4 sampleColor = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                // Remap the red hood to a pale moonlit value. Keep the hair and
                // blade distinct even at half opacity and at native sprite scale.
                half light = saturate(dot(sampleColor.rgb, half3(.48, .4, .12)) * 2.45h);
                half3 moon = lerp(half3(.012, .13, .23), half3(.59, 1, .94), sqrt(light));
                return half4(moon * input.tint.rgb, sampleColor.a * input.tint.a);
            }
            ENDHLSL
        }
    }
}
