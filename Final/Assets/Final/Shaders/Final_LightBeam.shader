// Visible club light beam: an open cone drawn additively. Brightest near the lamp, fading along the length (uv.y)
// and toward the cone's silhouette, so it reads as a shaft of light in the foggy cave.
Shader "Final/LightBeam"
{
    Properties
    {
        _BeamColor ("Beam Color", Color) = (0.4, 0.8, 1, 1)
        _Intensity ("Intensity", Range(0, 4)) = 1
        _EdgeSoftness ("Edge Softness", Range(0.5, 6)) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Blend One One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BeamColor; float _Intensity; float _EdgeSoftness;
            CBUFFER_END
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct V { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 normalWS : TEXCOORD1; float3 positionWS : TEXCOORD2; };
            V vert(A i)
            {
                V o; o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS); o.uv = i.uv; return o;
            }
            half4 frag(V i) : SV_Target
            {
                float3 viewDir = normalize(GetWorldSpaceViewDir(i.positionWS));
                float facing = pow(abs(dot(normalize(i.normalWS), viewDir)), _EdgeSoftness);   // soft at the silhouette
                float along = saturate(1 - i.uv.y);                                           // fade with distance
                float a = facing * along * along * _Intensity * 0.35;
                return half4(_BeamColor.rgb * a, 1);
            }
            ENDHLSL
        }
    }
}
