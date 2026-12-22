// The dust storm: one quad in front of the orthographic camera (Raid/Harvest/DustStorm). Every pixel looks along its ray
// through the layer between the ground and _Shape.x meters up and asks how much of it lies behind the rolling front, so
// the bank has a face, a top and billows without a single wall in the scene. Around the player the haze stays thin.
Shader "Dustline/HarvestDust"
{
    Properties
    {
        _Noise("Noise", 2D) = "gray" {}
        _Light("Lit dust", Color) = (0.86, 0.66, 0.4, 1)
        _Dark("Dust in the shade", Color) = (0.42, 0.28, 0.16, 1)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+200" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Dust"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite Off
            ZTest Always
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Noise_ST;
                float4 _Light;
                float4 _Dark;
                float4 _Shape;      // x = height of the bank, y = front along the wind, z = density 0..1, w = drift
                float4 _Wind;       // xy = direction
                float4 _View;       // xyz = direction the camera looks
                float4 _Hero;       // xy = player, z = clear radius, w = where the haze is full
            CBUFFER_END

            TEXTURE2D(_Noise);
            SAMPLER(sampler_Noise);

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 low : TEXCOORD0;     // where the ray meets the ground
                float2 high : TEXCOORD1;    // and the top of the bank
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                float3 p = TransformObjectToWorld(input.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(p);
                float2 slope = _View.xz / min(_View.y, -0.05);
                o.low = p.xz - slope * p.y;
                o.high = p.xz - slope * (p.y - _Shape.x);
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 drift = _Wind.xy * _Shape.w;
                float big = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, (input.high - drift) * 0.028).r;
                float small = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, (input.low - drift * 1.6) * 0.085).r;
                float billow = big * 0.65 + small * 0.35 - 0.5;

                float a = _Shape.y - dot(input.low, _Wind.xy) + billow * 10.0;
                float b = _Shape.y - dot(input.high, _Wind.xy) + billow * 10.0;
                float inside = (max(a, 0.0) + max(b, 0.0)) / (abs(a) + abs(b) + 0.001);

                // thick right behind the front, then only the haze
                float bank = 1.0 - smoothstep(4.0, 28.0, max(a, b));
                float haze = smoothstep(_Hero.z, _Hero.w, distance(input.low, _Hero.xy) + billow * 4.0);
                float alpha = lerp(lerp(0.2, 0.88, haze), lerp(0.62, 0.97, haze), bank);
                alpha *= smoothstep(0.0, 0.45, inside) * _Shape.z;

                half3 color = lerp(_Dark.rgb, _Light.rgb, saturate(0.55 + billow * 1.5 - bank * (1.0 - inside) * 0.5));
                return half4(color, saturate(alpha));
            }
            ENDHLSL
        }
    }
}
