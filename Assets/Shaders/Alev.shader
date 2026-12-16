// Gerçek simülasyondan alınmış alev karelerini çizer: kareler arası yumuşak geçiş, HDR parlaklık,
// önçarpımlı saydamlık (açık renk duvar önünde de alev görünür) ve yumuşak kesişme.
Shader "ARTCI/Alev"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Alev kareleri", 2D) = "black" {}
        _Guc ("Parlaklık", Float) = 3
        _Ortme ("Arkayı örtme", Range(0, 1)) = 0.75
        _Renk ("Renk", Color) = (1, 0.86, 0.72, 1)
        _Yumusak ("Kesişme yumuşaklığı (m)", Float) = 0.12
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+20" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Kose
            #pragma fragment Piksel
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float _Guc, _Ortme, _Yumusak;
                half4 _Renk;
            CBUFFER_END

            struct G
            {
                float4 k : POSITION;
                half4 renk : COLOR;
                float4 uv : TEXCOORD0;      // xy: bu kare, zw: sonraki kare
                float gecis : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct C
            {
                float4 k : SV_POSITION;
                half4 renk : COLOR;
                float4 uv : TEXCOORD0;
                float gecis : TEXCOORD1;
                float derinlik : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            C Kose(G g)
            {
                C c;
                UNITY_SETUP_INSTANCE_ID(g);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(c);
                VertexPositionInputs p = GetVertexPositionInputs(g.k.xyz);
                c.k = p.positionCS;
                c.derinlik = -p.positionVS.z;
                c.renk = g.renk;
                c.uv = g.uv;
                c.gecis = g.gecis;
                return c;
            }

            half4 Piksel(C c) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(c);
                half4 a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, c.uv.xy);
                half4 b = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, c.uv.zw);
                a.rgb *= a.a; b.rgb *= b.a;
                half4 t = lerp(a, b, c.gecis);

                float2 ekran = GetNormalizedScreenSpaceUV(c.k);
                float arka = LinearEyeDepth(SampleSceneDepth(ekran), _ZBufferParams);
                half yumusak = saturate((arka - c.derinlik) / max(0.001, _Yumusak));
                half yakin = saturate((c.derinlik - 0.15) / 0.35);
                half g = c.renk.a * yumusak * yakin;

                // Sıcak çekirdek çok daha parlaktır; kenarlar koyu turuncu kalır.
                half parlak = max(t.r, max(t.g, t.b));
                half3 renk = t.rgb * _Renk.rgb * c.renk.rgb * (_Guc * (0.35 + parlak * parlak));
                return half4(renk * g, saturate(t.a * _Ortme * g));
            }
            ENDHLSL
        }
    }
}
