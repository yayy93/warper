// Additive hologram shader: fresnel rim, scanlines, vertex colour. Also used for particles
// (set _Soft > 0 for round soft sprites without a texture) and star fields.
Shader "Warper/Holo"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (0.3,0.9,1,1)
        _Fresnel ("Fresnel", Float) = 1
        _Scan ("Scanlines", Float) = 0.25
        _Soft ("Soft Particle Falloff", Float) = 0
        _Flicker ("Flicker / Uncertainty", Float) = 0
        _WarpSide ("Warp Side", Float) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src Blend", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst Blend", Float) = 1
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 0
        _ZWrite ("ZWrite", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Name "Holo"
            Tags { "LightMode"="UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _Fresnel;
                float _Scan;
                float _Soft;
                float _Flicker;
                float _WarpSide;
                float _SrcBlend;
                float _DstBlend;
                float _Cull;
                float _ZWrite;
            CBUFFER_END

            float4 _WarpCenter;
            float _WarpRadius;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float fogFactor : TEXCOORD3;
                float4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            float hash(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                if (_WarpSide != 0)
                {
                    float d = distance(i.positionWS.xz, _WarpCenter.xz);
                    clip(_WarpSide * (_WarpRadius - d));
                }
                float3 viewDir = normalize(GetWorldSpaceViewDir(i.positionWS));
                float3 n = normalize(i.normalWS);
                float rim = pow(1 - saturate(abs(dot(n, viewDir))), 2.0);
                float intensity = lerp(1, 0.35 + rim * 1.6, saturate(_Fresnel));
                float scan = 1 + _Scan * (sin(i.positionWS.y * 220 - _Time.y * 6) * 0.5 - 0.25);
                float flicker = 1 - _Flicker * hash(floor(i.positionWS.xz * 40) + floor(_Time.y * 12)) * 0.6;
                float soft = 1;
                if (_Soft > 0)
                {
                    float r = length(i.uv * 2 - 1);
                    soft = pow(saturate(1 - r), _Soft);
                }
                float4 c = i.color * _Color;
                c.rgb *= intensity * scan * flicker * soft;
                c.a *= soft * saturate(intensity);
                // fog pulls additive colour towards black (i.e. fades it out)
                c.rgb = MixFogColor(c.rgb, half3(0, 0, 0), i.fogFactor);
                return c;
            }
            ENDHLSL
        }
    }
}
