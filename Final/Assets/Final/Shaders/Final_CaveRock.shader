// [기말] ⑤ 조명 1: 동굴 바위 — 따뜻한 빛/차가운 빛 두 색 조명
// Based on the class Lambert/Blinn-Phong shaders, with the lighting changed:
//  - the main light's N·L is mapped onto a cool -> warm colour ramp (shadow side cool, lit side warm),
//  - every additional (club) light adds its own colour with a wrapped diffuse, so moving spots tint the rock,
//  - a small Blinn-Phong glint on wet rock, scaled by an occlusion-like cavity term from the normal map's height.
Shader "Final/CaveRock"
{
    Properties
    {
        _BaseMap ("Base Map", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (0.55, 0.5, 0.48, 1)
        _BumpMap ("Normal Map", 2D) = "bump" {}
        _BumpScale ("Normal Strength", Range(0, 2)) = 1
        _CoolColor ("Shadow (cool) tint", Color) = (0.16, 0.2, 0.34, 1)
        _WarmColor ("Lit (warm) tint", Color) = (1.0, 0.82, 0.62, 1)
        _Wrap ("Club light wrap", Range(0, 1)) = 0.35
        _Gloss ("Wet glint", Range(1, 128)) = 48
        _GlintStrength ("Glint strength", Range(0, 1)) = 0.25
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _FORWARD_PLUS _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; float4 _BaseColor; float _BumpScale;
                float4 _CoolColor; float4 _WarmColor; float _Wrap; float _Gloss; float _GlintStrength;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; float2 uv : TEXCOORD0; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2; float4 tangentWS : TEXCOORD3; float fog : TEXCOORD4;
            };

            Varyings vert(Attributes i)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(i.positionOS.xyz);
                VertexNormalInputs n = GetVertexNormalInputs(i.normalOS, i.tangentOS);
                o.positionCS = p.positionCS; o.positionWS = p.positionWS;
                o.normalWS = n.normalWS; o.tangentWS = float4(n.tangentWS, i.tangentOS.w * GetOddNegativeScale());
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                o.fog = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb;
                half3 nTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv), _BumpScale);
                float3 bit = cross(i.normalWS, i.tangentWS.xyz) * i.tangentWS.w;
                float3 N = normalize(mul(nTS, float3x3(i.tangentWS.xyz, bit, i.normalWS)));
                float3 V = normalize(GetWorldSpaceViewDir(i.positionWS));

                // main light: N.L chooses a colour between cool (shadow) and warm (lit)
                Light main = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                float ndl = dot(N, main.direction) * 0.5 + 0.5;                     // half-Lambert 0..1
                float lit = ndl * main.shadowAttenuation;
                half3 ramp = lerp(_CoolColor.rgb, _WarmColor.rgb, smoothstep(0.15, 0.85, lit));
                half3 color = albedo * ramp * main.color;

                // club lights: wrapped diffuse in each light's own colour + wet Blinn-Phong glint
                half3 club = 0;
                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                uint count = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    Light l = GetAdditionalLight(lightIndex, i.positionWS);
                    float wrapped = saturate((dot(N, l.direction) + _Wrap) / (1 + _Wrap));
                    float3 H = normalize(l.direction + V);
                    float glint = pow(saturate(dot(N, H)), _Gloss) * _GlintStrength;
                    club += (albedo * wrapped + glint) * l.color * l.distanceAttenuation * l.shadowAttenuation;
                LIGHT_LOOP_END
                color += club;
                color = MixFog(color, i.fog);
                return half4(color, 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
