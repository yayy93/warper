// Stylised water: depth-free colour blend, animated ripples, fresnel and sun glint.
Shader "Warper/Water"
{
    Properties
    {
        _Shallow ("Shallow", Color) = (0.2,0.5,0.45,0.75)
        _Deep ("Deep", Color) = (0.03,0.15,0.22,0.92)
        _WaveScale ("Wave Scale", Float) = 1
        _WarpSide ("Warp Side", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-10" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Water"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Shallow;
                float4 _Deep;
                float _WaveScale;
                float _WarpSide;
            CBUFFER_END

            float4 _WarpCenter;
            float _WarpRadius;
            float4 _WarpEdgeColor;
            float4 _AmbientSky;

            struct Attributes { float4 positionOS : POSITION; float4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float fogFactor : TEXCOORD1;
                float4 color : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 p = TransformObjectToWorld(v.positionOS.xyz);
                p.y += (sin(p.x * 0.4 + _Time.y * 1.1) + sin(p.z * 0.33 + _Time.y * 0.8)) * 0.03 * _WaveScale;
                o.positionWS = p;
                o.positionCS = TransformWorldToHClip(p);
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                o.color = v.color;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float edge = 0;
                if (_WarpSide != 0)
                {
                    float d = distance(i.positionWS.xz, _WarpCenter.xz);
                    clip(_WarpSide * (_WarpRadius - d));
                    edge = saturate(1 - abs(_WarpRadius - d) / 1.5) * step(0, _WarpSide);
                }
                float t = _Time.y;
                float2 p = i.positionWS.xz;
                float3 n = normalize(float3(
                    (cos(p.x * 1.7 + t * 1.9) + cos(p.x * 0.6 + p.y * 0.8 + t)) * 0.06 * _WaveScale,
                    1,
                    (cos(p.y * 1.3 - t * 1.4) + cos(p.y * 0.7 - p.x * 0.5 + t * 0.7)) * 0.06 * _WaveScale));
                float3 viewDir = normalize(GetWorldSpaceViewDir(i.positionWS));
                float fres = pow(1 - saturate(dot(n, viewDir)), 4);
                Light light = GetMainLight();
                float3 h = normalize(light.direction + viewDir);
                float spec = pow(saturate(dot(n, h)), 180) * 2.5;
                // vertex colour red channel carries "depth" (0 = shore, 1 = deep)
                float depth = saturate(i.color.r);
                float4 c = lerp(_Shallow, _Deep, depth);
                c.rgb = lerp(c.rgb, _AmbientSky.rgb * 1.2 + 0.1, fres * 0.6);
                c.rgb += spec * light.color + edge * _WarpEdgeColor.rgb * 3;
                c.a = saturate(c.a + fres * 0.3);
                c.rgb = MixFog(c.rgb, i.fogFactor);
                return c;
            }
            ENDHLSL
        }
    }
}
