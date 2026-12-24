// The plain dark that fills a building the player looks into from outside (OcclusionFader.Shades), and a room he cannot
// see into. Drawn on a box as big as the inside, in two steps that need no depth texture:
// Mark finds the pixels whose surface lies in front of the back of the box, Fill paints those that also lie behind its
// front. So everything solid in the box turns dark, whatever mesh it belongs to, and whoever stands behind the house
// stays as he is.
Shader "Dustline/Shade"
{
    Properties
    {
        _Color("Color", Color) = (0.06, 0.065, 0.08, 1)
        _Fade("Opacity", Range(0, 1)) = 1
        // 1 = only in the round hole around the player, 0 = everywhere
        _Round("Round", Float) = 1
        // 1 = also hide what glows and shines in there: the front of the box goes into the depth
        [Enum(Off, 0, On, 1)] _Shut("Shut", Float) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" "RenderType" = "Opaque" "IgnoreProjector" = "True" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _Color;
            float _Fade;
            float _Round;
            float _Shut;
        CBUFFER_END

        // see Ghost.shader
        float4 _DustlineHole;

        float4 Vert(float4 positionOS : POSITION) : SV_POSITION
        {
            return TransformObjectToHClip(positionOS.xyz);
        }

        half Shown(float4 positionCS)
        {
            float2 away = GetNormalizedScreenSpaceUV(positionCS) - _DustlineHole.xy;
            away.x *= _ScreenParams.x / _ScreenParams.y;
            half hole = 1 - smoothstep(0.72, 1.0, length(away) / max(_DustlineHole.z, 0.001));
            return lerp(1, hole, _Round) * _Fade;
        }
        ENDHLSL

        Pass
        {
            Name "Mark"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            ZWrite Off
            ZTest GEqual
            ColorMask 0
            Stencil
            {
                Ref 2
                ReadMask 2
                WriteMask 2
                Comp Always
                Pass Replace
            }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragMark
            half4 FragMark(float4 positionCS : SV_POSITION) : SV_Target
            {
                clip(Shown(positionCS) - 0.02);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "Fill"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite [_Shut]
            ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha
            Stencil
            {
                Ref 2
                ReadMask 2
                WriteMask 2
                Comp Equal
                Pass Zero
                ZFail Zero
            }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragFill
            half4 FragFill(float4 positionCS : SV_POSITION) : SV_Target
            {
                return half4(_Color.rgb, Shown(positionCS));
            }
            ENDHLSL
        }
    }
}
