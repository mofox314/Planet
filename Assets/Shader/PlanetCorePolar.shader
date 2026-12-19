Shader "Custom/PlanetCorePolar"
{
    Properties
    {
        [PerRendererData] _MainTex ("Flat Core Colors", 2D) = "white" {}
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
        }

        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Tags { "LightMode" = "Universal2D" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 offset = input.uv * 2.0 - 1.0;
                float radiusSquared = dot(offset, offset);
                clip(1.0 - radiusSquared);

                float angle = radiusSquared > 1e-10 ? atan2(offset.y, offset.x) : 0.0;
                float2 polarUV = float2(frac(angle * 0.159154943), sqrt(radiusSquared));
                return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, polarUV) * input.color;
            }
            ENDHLSL
        }
    }
}
