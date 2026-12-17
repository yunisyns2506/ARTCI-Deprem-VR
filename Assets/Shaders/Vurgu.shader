// Görev eşyasının camgöbeği vurgusu: ince dış çizgi (ters yüz kabuk) ve kenarlarda Fresnel parıltısı.
Shader "ARTCI/Vurgu"
{
    Properties
    {
        [HDR] _Renk ("Renk", Color) = (0.157, 0.843, 1, 1)
        _Kalinlik ("Çizgi kalınlığı (1 m uzakta, m)", Float) = 0.0032
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+10" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _Renk;
            float _Kalinlik;
        CBUFFER_END
        struct G { float4 k : POSITION; float3 n : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct C { float4 k : SV_POSITION; float3 n : TEXCOORD0; float3 w : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
        half Nabiz() { return 0.82h + 0.18h * sin(_Time.y * 3.2); }
        ENDHLSL
        Pass
        {
            Name "Cizgi"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Kose
            #pragma fragment Piksel
            #pragma multi_compile_instancing
            C Kose(G g)
            {
                C c;
                UNITY_SETUP_INSTANCE_ID(g);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(c);
                c.w = TransformObjectToWorld(g.k.xyz);
                c.n = TransformObjectToWorldNormal(g.n);
                float u = distance(c.w, GetCameraPositionWS());
                c.w += c.n * clamp(_Kalinlik * u, 0.0016, 0.016);
                c.k = TransformWorldToHClip(c.w);
                return c;
            }
            half4 Piksel(C c) : SV_Target { return half4(_Renk.rgb * Nabiz(), 1); }
            ENDHLSL
        }
        Pass
        {
            Name "Parilti"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite Off
            Offset -1, -1
            Blend One One
            HLSLPROGRAM
            #pragma vertex Kose
            #pragma fragment Piksel
            #pragma multi_compile_instancing
            C Kose(G g)
            {
                C c;
                UNITY_SETUP_INSTANCE_ID(g);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(c);
                c.w = TransformObjectToWorld(g.k.xyz);
                c.n = TransformObjectToWorldNormal(g.n);
                c.k = TransformWorldToHClip(c.w);
                return c;
            }
            half4 Piksel(C c) : SV_Target
            {
                half f = 1 - saturate(dot(normalize(c.n), normalize(GetCameraPositionWS() - c.w)));
                return half4(_Renk.rgb * (f * f * 0.75h + 0.05h) * Nabiz(), 1);
            }
            ENDHLSL
        }
    }
}
