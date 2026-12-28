// The sea around the station: moving waves, clear near walls and deep further out, with foam where it touches something
Shader "WhoBrokeIt/Sea"
{
    Properties
    {
        _Shallow ("Shallow colour", Color) = (0.13, 0.62, 0.66, 1)
        _Deep ("Deep colour", Color) = (0.02, 0.27, 0.38, 1)
        _Sky ("Reflected sky", Color) = (0.62, 0.82, 0.92, 1)
        _WaveHeight ("Wave height", Range(0, 1)) = 0.16
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-50" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Shallow, _Deep, _Sky;
                float _WaveHeight;
            CBUFFER_END

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
                float fog : TEXCOORD1;
            };

            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
            }

            float Ripples(float2 p)
            {
                float t = _Time.y;
                return Noise(p * 0.55 + t * float2(0.35, 0.22)) * 0.55 + Noise(p * 1.3 - t * float2(0.3, 0.45)) * 0.28 + Noise(p * 3.1 + t * float2(0.7, -0.5)) * 0.12;
            }

            float Swell(float2 p)
            {
                float t = _Time.y;
                return sin(dot(p, float2(0.21, 0.13)) + t * 0.9) * 0.6 + sin(dot(p, float2(-0.16, 0.29)) + t * 1.2) * 0.4;
            }

            Varyings Vert(float4 vertex : POSITION)
            {
                Varyings o;
                o.world = TransformObjectToWorld(vertex.xyz);
                o.world.y += Swell(o.world.xz) * _WaveHeight;
                o.position = TransformWorldToHClip(o.world);
                o.fog = ComputeFogFactor(o.position.z);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 toEye = GetWorldSpaceViewDir(i.world);
                float distance = length(toEye);
                toEye /= distance;

                // Ripples fade with distance, where they would only flicker
                const float Step = 0.12;
                float2 p = i.world.xz;
                float here = Ripples(p);
                float strength = 0.75 / (1 + distance * 0.025);
                float2 slope = float2(Ripples(p + float2(Step, 0)) - here, Ripples(p + float2(0, Step)) - here) / Step;
                float3 normal = normalize(float3(-slope.x * strength, 1, -slope.y * strength));

                float2 screen = GetNormalizedScreenSpaceUV(i.position);
                float behind = LinearEyeDepth(SampleSceneDepth(screen), _ZBufferParams);
                float water = max(0, behind - LinearEyeDepth(i.position.z, _ZBufferParams));

                half3 color = lerp(_Shallow.rgb, _Deep.rgb, saturate(1 - exp(-water * 0.11)));
                color += (here - 0.45) * 0.10;
                float fresnel = 0.03 + 0.75 * pow(1 - saturate(dot(normal, toEye)), 5);
                color = lerp(color, _Sky.rgb, fresnel);

                Light sun = GetMainLight();
                float sparkle = pow(saturate(dot(normal, normalize(sun.direction + toEye))), 260);
                color += sun.color * sparkle * 1.4;

                float foam = saturate(1 - water / 0.55) * step(0.42, here + saturate(1 - water / 0.55) * 0.35);
                color = lerp(color, half3(0.95, 0.99, 1), foam * 0.8);

                half alpha = saturate(0.62 + water * 0.12 + foam);
                return half4(MixFog(color, i.fog), alpha);
            }
            ENDHLSL
        }
    }
}
