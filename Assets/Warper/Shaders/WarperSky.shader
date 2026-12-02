// Gradient sky: zenith -> horizon (matched to the fog colour, so distance blends seamlessly) -> ground,
// with a sun disc and glow from the main light. Cheap enough for Quest and fully art-directable per era.
Shader "Warper/Sky"
{
    Properties
    {
        _Zenith ("Zenith", Color) = (0.3,0.5,0.8,1)
        _Horizon ("Horizon", Color) = (0.75,0.8,0.85,1)
        _Ground ("Ground", Color) = (0.35,0.33,0.3,1)
        _SunColor ("Sun", Color) = (1,0.95,0.85,1)
        _SunSize ("Sun Size", Float) = 0.04
        _Exposure ("Exposure", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Zenith, _Horizon, _Ground, _SunColor;
                float _SunSize, _Exposure;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.dir = v.positionOS.xyz;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 d = normalize(i.dir);
                float h = d.y;
                float3 col = h >= 0 ? lerp(_Horizon.rgb, _Zenith.rgb, pow(saturate(h), 0.45)) : lerp(_Horizon.rgb, _Ground.rgb, saturate(-h * 5));
                float3 sunDir = normalize(_MainLightPosition.xyz);
                float s = saturate(dot(d, sunDir));
                float disc = smoothstep(1 - _SunSize * 0.02, 1 - _SunSize * 0.015, s);
                float glow = pow(s, 12) * 0.35 + pow(s, 400) * 0.6;
                col += _SunColor.rgb * (disc * 4 + glow) * saturate(h * 8 + 0.2);
                return half4(col * _Exposure, 1);
            }
            ENDHLSL
        }
    }
}
