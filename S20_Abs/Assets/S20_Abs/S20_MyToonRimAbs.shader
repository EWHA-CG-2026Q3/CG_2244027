Shader "CG/S20_MyToonRimAbs"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.24, 0.42, 0.88, 1)
        _Ambient ("Ambient", Range(0, 1)) = 0.18
        _SpecularColor ("Specular Color", Color) = (1, 0.92, 0.74, 1)
        _Shininess ("Shininess", Range(1, 256)) = 24
        _RimColor ("Rim Color", Color) = (0.35, 1, 0.9, 1)
        _RimThreshold ("Rim Threshold", Range(0, 1)) = 0.28
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            float4 _BaseColor;
            float _Ambient;
            float4 _SpecularColor;
            float _Shininess;
            float4 _RimColor;
            float _RimThreshold;

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            float4 frag(Varyings input) : SV_Target
            {
                float3 N = normalize(input.normalWS);
                float3 V = normalize(GetCameraPositionWS() - input.positionWS);
                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                float3 L = mainLight.direction;
                float3 R = reflect(-L, N);

                // Phong diffuse becomes three discrete bands: 0, 0.45, and 1.
                float diffuse = max(0, dot(N, L));
                float toonDiffuse = 0.45 * step(0.25, diffuse) + 0.55 * step(0.65, diffuse);

                // Keep Phong's specular direction, but cut it into a hard-edged spot.
                float specular = pow(max(0, dot(R, V)), _Shininess);
                float toonSpecular = step(0.5, specular);

                // Rim depends on the view angle, not on the light direction.
                float rim = pow(1 - saturate(dot(N, V)), 2);
                float toonRim = step(_RimThreshold, rim);

                float shadow = mainLight.shadowAttenuation;
                float3 color = _BaseColor.rgb * (_Ambient + toonDiffuse * mainLight.color * shadow)
                             + _SpecularColor.rgb * toonSpecular * mainLight.color * shadow
                             + _RimColor.rgb * toonRim;
                return float4(color, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }
    }
}
