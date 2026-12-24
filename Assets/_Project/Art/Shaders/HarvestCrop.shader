// The living crop of Harvest Fields: wheat, corn, sunflowers and stubble, drawn with GPU instancing (Raid/Harvest/CropView).
// Vertex color: rgb = color (sRGB), a = how much the vertex bends (0 ground, 1 tip). Opaque, light per vertex, only the
// sun's shadow per pixel. Everything that starts with _Harvest is set by CropView for all crops at once.
Shader "Dustline/HarvestCrop"
{
    Properties
    {
        [MainColor] _BaseColor("Tint", Color) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" "RenderType" = "Opaque" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/PackNormalsTexture.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor;
        CBUFFER_END

        // r = height, g = embers, b = ash
        TEXTURE2D(_HarvestMask);
        SAMPLER(sampler_HarvestMask);

        float4 _HarvestMaskArea;    // x = 1 / size of the map, y = half of the map
        float4 _HarvestWind;        // xy = direction, z = strength, w = how much the waves shine
        float4 _HarvestPhase;       // x = how far the waves have run, y = flicker
        float4 _HarvestHero;        // xy = player, z = crop before him ducks, w = crop around him dims
        float4 _HarvestToCamera;    // xy = flat direction to the camera, z = height of the ducked crop
        float4 _HarvestBodies[8];   // xy = place, z = radius, w = push
        float4 _HarvestCounts;      // x = bodies
        float4 _HarvestSky;
        float4 _HarvestEquator;
        float4 _HarvestFill;        // the soft moonlight (NightFill)
        float4 _HarvestTorch;       // xyz = flashlight, w = 1 when it is on
        float4 _HarvestTorchDir;    // xyz = its direction, w = range

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float4 color : COLOR;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        struct Crop
        {
            float3 position;
            float3 normal;
            float3 mask;
            float gust;
            float dim;
        };

        // Where this vertex stands now: grown, burned down, ducked, blown and pushed aside.
        Crop Sway(Attributes input)
        {
            Crop crop;
            float weight = input.color.a;
            float3 root = TransformObjectToWorld(float3(0.0, 0.0, 0.0));
            float3 arm = TransformObjectToWorld(input.positionOS.xyz) - root;

            float2 uv = (root.xz + _HarvestMaskArea.y) * _HarvestMaskArea.x;
            crop.mask = SAMPLE_TEXTURE2D_LOD(_HarvestMask, sampler_HarvestMask, uv, 0.0).rgb;
            float height = crop.mask.r;

            // the crop between the player and the camera ducks, so he is never lost in it
            float2 fromHero = root.xz - _HarvestHero.xy;
            float before = 1.0 - smoothstep(1.2, 2.5, length(fromHero - _HarvestToCamera.xy * 1.1));
            height *= lerp(1.0, _HarvestToCamera.z, before * _HarvestHero.z);
            crop.dim = (1.0 - smoothstep(1.8, 4.6, length(fromHero))) * _HarvestHero.w;

            // long waves that roll with the wind, their fronts a little crooked, and a short tremble on top
            float2 wind = _HarvestWind.xy;
            float along = dot(root.xz, wind);
            float across = dot(root.xz, float2(-wind.y, wind.x));
            float wave = sin(along * 0.55 - _HarvestPhase.x + 1.3 * sin(across * 0.21));
            float tremble = sin(along * 1.7 + across * 0.6 - _HarvestPhase.x * 1.9);
            crop.gust = saturate(wave * 0.5 + 0.5);
            crop.gust *= crop.gust;
            float2 lean = wind * (0.08 + _HarvestWind.z * (0.9 * crop.gust + 0.12 * tremble));

            int count = (int)_HarvestCounts.x;
            for (int i = 0; i < count; i++)
            {
                float2 away = root.xz - _HarvestBodies[i].xy;
                float distance2 = dot(away, away) + 0.0001;
                float distance1 = sqrt(distance2);
                float push = saturate(1.0 - distance1 / max(_HarvestBodies[i].z, 0.01));
                lean += away / distance1 * (push * (2.0 - push) * _HarvestBodies[i].w);
            }

            // turn around the root instead of sliding, so nothing gets longer
            float size = length(lean) + 0.0001;
            float angle = min(size, 1.4) * weight;
            float y = arm.y * height;
            crop.position.xz = root.xz + arm.xz + lean / size * (sin(angle) * y);
            crop.position.y = root.y + cos(angle) * y;

            // blades light up like one soft surface
            crop.normal = normalize(TransformObjectToWorldNormal(input.normalOS) + float3(0.0, 1.3, 0.0));
            return crop;
        }
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling nolightprobe nolightmap
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half3 shade : TEXCOORD0;        // light without the sun
                half3 sun : TEXCOORD1;          // what the shadow takes away
                float3 positionWS : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                Crop crop = Sway(input);
                float weight = input.color.a;
                o.positionWS = crop.position;
                o.positionCS = TransformWorldToHClip(crop.position);

                float3 c = saturate(input.color.rgb);
                float3 albedo = c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878) * _BaseColor.rgb;
                // the back of a wave shines, that is what one sees of the wind from above
                albedo *= 1.0 + _HarvestWind.w * (crop.gust - 0.35) * weight;
                albedo = lerp(albedo, float3(0.035, 0.03, 0.028), crop.mask.b * 0.94);
                albedo *= 1.0 - 0.38 * crop.dim;

                // dark at the foot, so the field has depth without shadows of its own
                float depth = lerp(0.5, 1.0, weight);
                Light light = GetMainLight();
                o.sun = albedo * light.color * (saturate(dot(crop.normal, light.direction)) * depth);

                float3 ambient = lerp(_HarvestEquator.rgb, _HarvestSky.rgb, saturate(crop.normal.y));
                ambient += _HarvestFill.rgb * saturate(crop.normal.y);
                float3 toTorch = crop.position - _HarvestTorch.xyz;
                float reach2 = dot(toTorch, toTorch) + 0.01;
                float cone = smoothstep(0.8, 0.951, dot(toTorch, _HarvestTorchDir.xyz) / sqrt(reach2));
                float fade = saturate(1.0 - reach2 / (_HarvestTorchDir.w * _HarvestTorchDir.w + 0.01));
                ambient += float3(1.0, 0.9, 0.7) * (_HarvestTorch.w * cone * fade * fade * min(28.0 / reach2, 1.6));

                float flicker = 0.75 + 0.25 * sin(_HarvestPhase.y + crop.position.x * 3.1 + crop.position.z * 4.7);
                float3 embers = float3(2.4, 0.72, 0.1) * (crop.mask.g * flicker * (0.35 + 0.65 * weight));
                o.shade = albedo * ambient * depth + embers;
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS, false);
                half3 color = input.shade + input.sun * SampleMainLightRealtimeShadow(shadowCoord, false);
                return half4(BlendDistanceFog(color, input.positionCS), 1.0);
            }
            ENDHLSL
        }

        // no shadow pass on purpose: the field would be drawn twice

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex VertDepth
            #pragma fragment FragDepth
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling nolightprobe nolightmap

            float4 VertDepth(Attributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                return TransformWorldToHClip(Sway(input).position);
            }

            half4 FragDepth(float4 positionCS : SV_POSITION) : SV_Target
            {
                return positionCS.z;
            }
            ENDHLSL
        }

        // for the ambient occlusion on computers
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex VertNormals
            #pragma fragment FragNormals
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling nolightprobe nolightmap
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT

            struct NormalVaryings
            {
                float4 positionCS : SV_POSITION;
                half3 normalWS : TEXCOORD0;
            };

            NormalVaryings VertNormals(Attributes input)
            {
                NormalVaryings o = (NormalVaryings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                Crop crop = Sway(input);
                o.positionCS = TransformWorldToHClip(crop.position);
                o.normalWS = crop.normal;
                return o;
            }

            half4 FragNormals(NormalVaryings input) : SV_Target
            {
                return half4(PackNormalWSToTexture(normalize(input.normalWS)), 0.0);
            }
            ENDHLSL
        }
    }
}
