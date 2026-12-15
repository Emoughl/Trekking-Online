Shader "Trekking/Conifer"
{
    Properties
    {
        _Needles ("Needles", 2D) = "white" {}
        _Mask ("Silhouette", 2D) = "white" {}
        _Bark ("Bark", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_Needles); SAMPLER(sampler_Needles);
        TEXTURE2D(_Mask); SAMPLER(sampler_Mask);
        TEXTURE2D(_Bark); SAMPLER(sampler_Bark);
        struct Attributes { float4 p : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct Varyings { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; half2 light : TEXCOORD2; };
        Varyings Vert(Attributes i)
        {
            UNITY_SETUP_INSTANCE_ID(i);
            Varyings o;
            o.world = TransformObjectToWorld(i.p.xyz);
            float reach = length(i.p.xz);
            o.world.x += .028 * reach * sin(o.world.z + o.world.x * 1.7 + _Time.y * 2);
            o.uv = i.uv;
            o.clip = TransformWorldToHClip(o.world);
            o.light = half2(.45 + .54 * saturate(reach + .09 * i.p.y), ComputeFogFactor(o.clip.z));
            return o;
        }
        void Cut(float2 uv)
        {
            if (uv.x < 1.5) clip(SAMPLE_TEXTURE2D(_Mask, sampler_Mask, uv).r - .14);
        }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            half4 Frag(Varyings i) : SV_Target
            {
                Cut(i.uv);
                half3 color = i.uv.x > 1.5 ? SAMPLE_TEXTURE2D(_Bark, sampler_Bark, i.uv).rgb :
                    SAMPLE_TEXTURE2D(_Needles, sampler_Needles, i.uv).rgb * half3(.46,.84,1.07);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                color *= i.light.x * (.62 + .5 * sun.color * sun.shadowAttenuation);
                return half4(MixFog(color, i.light.y), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragDepth
            #pragma multi_compile_instancing
            half4 FragDepth(Varyings i) : SV_Target { Cut(i.uv); return 0; }
            ENDHLSL
        }
    }
}
