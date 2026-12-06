Shader "SchoolTheTeach/SpriteDissolve2D"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}

        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)

        _DissolveProgress ("Dissolve Progress", Range(0, 1)) = 0
        _SpriteUvBounds ("Sprite UV Bounds (minU, maxU, minV, maxV)", Vector) = (0, 1, 0, 1)
        _PixelGrid ("Pixel Grid", Vector) = (32, 64, 0, 0)
        _NoiseStrength ("Noise Strength", Range(0, 0.5)) = 0.22
        _EdgeWidth ("Edge Width", Range(0, 0.25)) = 0.09
        _EdgeColor ("Edge Color", Color) = (1, 0.94, 0.78, 1)

        _FlashAmount ("Hit Flash", Range(0, 1)) = 0
        _FlashColor ("Hit Flash Color", Color) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags {"Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

        struct Attributes
        {
            float3 positionOS   : POSITION;
            float4 color        : COLOR;
            float2 uv           : TEXCOORD0;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        struct Varyings
        {
            float4  positionCS  : SV_POSITION;
            half4   color       : COLOR;
            float2  uv          : TEXCOORD0;
            UNITY_VERTEX_OUTPUT_STEREO
        };

        TEXTURE2D(_MainTex);
        SAMPLER(sampler_MainTex);
        half4 _MainTex_ST;
        float4 _Color;
        half4 _RendererColor;

        float _DissolveProgress;
        float4 _SpriteUvBounds;
        float4 _PixelGrid;
        float _NoiseStrength;
        float _EdgeWidth;
        float4 _EdgeColor;
        float _FlashAmount;
        float4 _FlashColor;

        Varyings UnlitVertex(Attributes v)
        {
            Varyings o = (Varyings)0;
            UNITY_SETUP_INSTANCE_ID(v);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

#ifdef UNITY_INSTANCING_ENABLED
            v.positionOS = UnityFlipSprite(v.positionOS, unity_SpriteFlip);
#endif
            o.positionCS = TransformObjectToHClip(v.positionOS);
            o.uv = TRANSFORM_TEX(v.uv, _MainTex);
            o.color = v.color * _Color * _RendererColor;
#ifdef UNITY_INSTANCING_ENABLED
            o.color *= unity_SpriteColor;
#endif
            return o;
        }

        half4 UnlitFragment(Varyings i) : SV_Target
        {
            half4 mainTex = i.color * SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
            if (_DissolveProgress > 0.0001)
            {
                float2 uvMin = _SpriteUvBounds.xz;
                float2 uvSpan = max(float2(0.0001, 0.0001), _SpriteUvBounds.yw - uvMin);
                float2 localUV = saturate((i.uv - uvMin) / uvSpan);

                float2 cell = floor(localUV * max(_PixelGrid.xy, float2(1.0, 1.0)));
                float n = frac(sin(dot(cell, float2(127.1, 311.7))) * 43758.5453);

                float metric = localUV.y + (n - 0.5) * _NoiseStrength;
                float threshold = lerp(-_NoiseStrength * 0.5 - _EdgeWidth, 1.0 + _NoiseStrength * 0.5 + _EdgeWidth, _DissolveProgress);
                if (metric < threshold) discard;

                float edgeMask = 1.0 - smoothstep(threshold, threshold + max(_EdgeWidth, 0.001), metric);
                mainTex.rgb = lerp(mainTex.rgb, (half3)_EdgeColor.rgb, (half)(edgeMask * 0.85));
            }

            mainTex.rgb = lerp(mainTex.rgb, (half3)_FlashColor.rgb, (half)saturate(_FlashAmount));
            return mainTex;
        }
        ENDHLSL

        Pass
        {
            Tags { "LightMode" = "Universal2D" }

            HLSLPROGRAM
            #pragma vertex UnlitVertex
            #pragma fragment UnlitFragment
            #pragma multi_compile_instancing
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" "Queue" = "Transparent" "RenderType" = "Transparent" }

            HLSLPROGRAM
            #pragma vertex UnlitVertex
            #pragma fragment UnlitFragment
            #pragma multi_compile_instancing
            ENDHLSL
        }
    }

    Fallback "Sprites/Default"
}
