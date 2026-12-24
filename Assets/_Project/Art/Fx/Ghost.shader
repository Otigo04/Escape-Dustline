// Faded look for walls and roofs between the camera and the player: the piece stays recognisable, the player shows
// through. A depth-only pass first, so the inner faces of one mesh do not add up to a muddy mess.
Shader "Dustline/Ghost"
{
    Properties
    {
        [MainColor] _BaseColor("Color", Color) = (1, 1, 1, 1)
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        _Fade("Opacity", Range(0, 1)) = 0.22
        // Buildings are not faded as a whole, they get a hole around the player (OcclusionFader.Houses):
        // 0 = no hole, 1 = the shell, seen faintly in the hole, 2 = what is inside, gone in the hole. _Fade is then how far
        // the hole is open.
        _Hole("Hole", Float) = 0
        _Glow("Glow", Color) = (0, 0, 0, 0)
        _Unlit("Unlit", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor;
            float4 _BaseMap_ST;
            float4 _Glow;
            float _Fade;
            float _Hole;
            float _Unlit;
        CBUFFER_END

        // middle of the hole on the screen (0..1), its radius as a part of the screen height
        float4 _DustlineHole;

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float2 uv : TEXCOORD0;
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 normalWS : TEXCOORD0;
            float2 uv : TEXCOORD1;
            float3 positionWS : TEXCOORD2;
        };

        // 1 in the hole, 0 outside, with a soft rim
        half HoleAt(float4 positionCS)
        {
            float2 away = GetNormalizedScreenSpaceUV(positionCS) - _DustlineHole.xy;
            away.x *= _ScreenParams.x / _ScreenParams.y;
            return (1 - smoothstep(0.72, 1.0, length(away) / max(_DustlineHole.z, 0.001))) * _Fade;
        }

        Varyings Vert(Attributes input)
        {
            Varyings o;
            o.positionWS = TransformObjectToWorld(input.positionOS.xyz);
            o.positionCS = TransformWorldToHClip(o.positionWS);
            o.normalWS = TransformObjectToWorldNormal(input.normalOS);
            o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
            return o;
        }
        ENDHLSL

        Pass
        {
            Name "Depth"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            ZWrite On
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragDepth
            half4 FragDepth(Varyings input) : SV_Target
            {
                if (_Hole > 1.5)
                    clip(0.5 - HoleAt(input.positionCS));
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "Color"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite Off
            ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            half4 Frag(Varyings input) : SV_Target
            {
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _BaseColor.rgb;
                half3 normal = normalize(input.normalWS);
                if (_Hole > 0.5)
                {
                    // outside the hole it has to look like the solid piece, so it is lit like one
                    half hole = HoleAt(input.positionCS);
                    InputData place = (InputData)0;
                    place.positionWS = input.positionWS;
                    place.normalWS = normal;
                    place.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                    place.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                    place.bakedGI = SampleSH(normal);
                    place.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                    place.shadowMask = half4(1, 1, 1, 1);
                    SurfaceData surface = (SurfaceData)0;
                    surface.albedo = albedo;
                    surface.smoothness = 0.1;
                    surface.occlusion = 1;
                    surface.alpha = 1;
                    surface.emission = _Glow.rgb;
                    half3 color = _Unlit > 0.5 ? albedo : UniversalFragmentPBR(place, surface).rgb;
                    return half4(color, _Hole > 1.5 ? 1 - hole : lerp(1, 0.2, hole));
                }
                Light light = GetMainLight();
                half3 lit = albedo * (light.color * saturate(dot(normal, light.direction)) + SampleSH(normal));
                // a little brighter than the solid piece, so the outline reads against the ground
                return half4(lit * 1.25 + 0.04, _Fade);
            }
            ENDHLSL
        }
    }
}
