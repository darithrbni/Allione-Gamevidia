Shader "SchoolTheTeach/SpriteSunbeam2D"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)

        _Beam1 ("Beam 1 (cx, width, amp, slant)", Vector) = (0.245, 0.085, 0.85, 0.26)
        _Beam2 ("Beam 2 (cx, width, amp, slant)", Vector) = (0.365, 0.095, 1.00, 0.26)
        _FadeY ("Fade Y (topStart, topEnd, botStart, botEnd)", Vector) = (0.14, 0.29, 0.48, 0.96)
    }

    SubShader
    {
        Tags {"Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Blend SrcAlpha One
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
        float4 _Color;
        half4 _RendererColor;
        float4 _Beam1;
        float4 _Beam2;
        float4 _FadeY;

        Varyings UnlitVertex(Attributes v)
        {
            Varyings o = (Varyings)0;
            UNITY_SETUP_INSTANCE_ID(v);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

#ifdef UNITY_INSTANCING_ENABLED
            v.positionOS = UnityFlipSprite(v.positionOS, unity_SpriteFlip);
#endif
            o.positionCS = TransformObjectToHClip(v.positionOS);
            o.uv = v.uv;
            o.color = v.color * _Color * _RendererColor;
#ifdef UNITY_INSTANCING_ENABLED
            o.color *= unity_SpriteColor;
#endif
            return o;
        }

        half4 UnlitFragment(Varyings i) : SV_Target
        {
            float x = i.uv.x;
            float yTop = 1.0 - i.uv.y;

            float u1 = (x - _Beam1.x) - _Beam1.w * (yTop - 0.18);
            float b1 = exp(-0.5 * pow(u1 / max(_Beam1.y, 0.001), 2.0)) * _Beam1.z;

            float u2 = (x - _Beam2.x) - _Beam2.w * (yTop - 0.18);
            float b2 = exp(-0.5 * pow(u2 / max(_Beam2.y, 0.001), 2.0)) * _Beam2.z;

            float shaft = 1.0 - (1.0 - b1) * (1.0 - b2);
            float fadeTop = smoothstep(_FadeY.x, _FadeY.y, yTop);
            float fadeBot = 1.0 - smoothstep(_FadeY.z, _FadeY.w, yTop);

            half alpha = (half)saturate(shaft * fadeTop * fadeBot) * i.color.a;
            return half4(i.color.rgb, alpha);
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
