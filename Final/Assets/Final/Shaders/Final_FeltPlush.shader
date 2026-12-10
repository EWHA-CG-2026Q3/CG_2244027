// [기말] ⑤ 조명 2: 펠트 인형 — Half Lambert + 림 + 털 끝 산란
// Based on the class Phong / rim shaders, with the lighting changed for soft felt:
//  - Half Lambert (N·L * 0.5 + 0.5)^2 so the dark side never goes black,
//  - a rim term (1 - N·V)^p lit by the club lights' colour, so the fuzzy outline catches the stage light,
//  - additional (club) lights add the same soft diffuse in their own colour.
// Also the URP replacement for the Mid project's Built-in felt surface shader and its fur shader
// (vertex-coloured fur strands drawn double-sided: _UseVertexColor = 1, _Cull = Off).
Shader "Final/FeltPlush"
{
    Properties
    {
        _BaseMap ("Base Map", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
        _Color ("Color (Mid compatibility)", Color) = (1, 1, 1, 1)
        _MainTex ("Texture (Mid compatibility)", 2D) = "white" {}
        _RimColor ("Rim Color", Color) = (1, 0.9, 0.8, 1)
        _RimPower ("Rim Power", Range(0.5, 8)) = 3
        _RimStrength ("Rim Strength", Range(0, 2)) = 0.6
        _Ambient ("Ambient", Range(0, 1)) = 0.25
        [Toggle] _UseVertexColor ("Use Vertex Color (fur)", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]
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
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; float4 _BaseColor; float4 _Color; float4 _MainTex_ST;
                float4 _RimColor; float _RimPower; float _RimStrength; float _Ambient; float _UseVertexColor; float _Cull;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 normalWS : TEXCOORD2; float fog : TEXCOORD3; half3 color : TEXCOORD4; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(i.positionOS.xyz);
                o.positionCS = p.positionCS; o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                o.fog = ComputeFogFactor(p.positionCS.z);
                o.color = lerp(half3(1, 1, 1), i.color.rgb, _UseVertexColor);
                return o;
            }

            half4 frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).rgb
                             * _BaseColor.rgb * _Color.rgb * i.color;
                float3 N = normalize(i.normalWS) * (front ? 1 : -1);   // double-sided fur: light the back face too
                float3 V = normalize(GetWorldSpaceViewDir(i.positionWS));
                float rim = pow(1 - saturate(dot(N, V)), _RimPower) * _RimStrength;

                Light main = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                float hl = dot(N, main.direction) * 0.5 + 0.5;
                hl *= hl;                                             // Half Lambert, squared for contrast
                half3 color = albedo * (_Ambient + hl * main.color * main.shadowAttenuation);
                color += rim * _RimColor.rgb * main.color * 0.3;

                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                uint count = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    Light l = GetAdditionalLight(lightIndex, i.positionWS);
                    float h = dot(N, l.direction) * 0.5 + 0.5; h *= h;
                    half3 lc = l.color * l.distanceAttenuation * l.shadowAttenuation;
                    color += albedo * h * lc + rim * lc * _RimColor.rgb;   // club light also lights the fuzzy rim
                LIGHT_LOOP_END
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
