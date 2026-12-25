// Somebody the player has a clear line to, but whom a house hides from the camera (OcclusionFader.People): what of him
// lies behind the walls is drawn as a flat figure over them. A second material on his body, so one more draw call.
// It needs no depth texture: only what is behind the depth drawn so far passes. The figure is tested a little nearer to
// the camera than it is, or an arm behind the own chest would count as hidden.
Shader "Dustline/Behind"
{
    Properties
    {
        _Tint("Tint", Color) = (1, 0.42, 0.26, 1)
        _Shown("Shown", Range(0, 1)) = 1
        _Nearer("Nearer to the camera (m)", Float) = 0.7
    }

    SubShader
    {
        // after the walls that are see-through around the player, they write depth as well
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+50" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Behind"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite Off
            ZTest Greater
            Blend SrcAlpha OneMinusSrcAlpha
            // every pixel once, the parts of the body do not add up (Shade.shader uses the bit 2)
            Stencil
            {
                Ref 4
                ReadMask 4
                WriteMask 4
                Comp NotEqual
                Pass Replace
            }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                float _Shown;
                float _Nearer;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half rim : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                float3 at = TransformObjectToWorld(input.positionOS.xyz);
                float3 toCamera = normalize(UNITY_MATRIX_V[2].xyz);
                o.positionCS = TransformWorldToHClip(at);
                float4 nearer = TransformWorldToHClip(at + toCamera * _Nearer);
                o.positionCS.z = nearer.z / nearer.w * o.positionCS.w;
                o.rim = 1 - saturate(dot(TransformObjectToWorldNormal(input.normalOS), toCamera));
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                return half4(_Tint.rgb, _Tint.a * _Shown * lerp(0.5, 0.9, input.rim));
            }
            ENDHLSL
        }
    }
}
