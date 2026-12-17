// Yerdeki güvenli alan halkası ve el halkaları: ışıktan etkilenmez, köşe alfasıyla söner.
Shader "ARTCI/Halka"
{
    Properties { [HDR] _Renk ("Renk", Color) = (0.2, 1, 0.45, 1) }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+5" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            Offset -1, -1
            HLSLPROGRAM
            #pragma vertex Kose
            #pragma fragment Piksel
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Renk;
            CBUFFER_END
            struct G { float4 k : POSITION; half4 renk : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct C { float4 k : SV_POSITION; half a : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            C Kose(G g)
            {
                C c;
                UNITY_SETUP_INSTANCE_ID(g);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(c);
                c.k = TransformObjectToHClip(g.k.xyz);
                c.a = g.renk.a;
                return c;
            }
            half4 Piksel(C c) : SV_Target { return half4(_Renk.rgb, _Renk.a * c.a); }
            ENDHLSL
        }
    }
}
