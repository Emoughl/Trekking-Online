Shader "Trekking/Alpine Sky"
{
    Properties
    {
        _MainTex ("Panorama", 2D) = "gray" {}
        _Exposure ("Exposure", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float _Exposure;
            struct Varyings { float4 clip : SV_POSITION; float3 ray : TEXCOORD0; };
            Varyings Vert(float3 p : POSITION)
            {
                Varyings o;
                o.clip = TransformObjectToHClip(p);
                o.ray = p;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.ray);
                float2 uv = float2(.506 - atan2(d.x, d.z) / (2 * PI), .54 + asin(d.y) / PI);
                half3 c = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, uv, 0).rgb * _Exposure;
                c = c / (1 + c);
                float haze = 1 - smoothstep(.04,.46,d.y);
                return half4(lerp(c, half3(.50,.61,.67), .14 + haze * .57), 1);
            }
            ENDHLSL
        }
    }
}
