Shader "Trekking/Meadow"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct Varyings { float4 clip : SV_POSITION; half4 color : COLOR; float3 world : TEXCOORD0; };
            Varyings Vert(float3 p : POSITION, half4 color : COLOR)
            {
                Varyings o;
                float3 world = TransformObjectToWorld(p);
                world.x += .048 * color.a * sin(world.x * 1.7 + world.z + _Time.y * 2.4);
                o.world = world;
                o.clip = TransformWorldToHClip(world);
                o.color = half4(color.rgb, ComputeFogFactor(o.clip.z));
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                half3 lit = i.color.rgb * (.46 + .64 * sun.color * sun.shadowAttenuation);
                return half4(MixFog(lit, i.color.a), 1);
            }
            ENDHLSL
        }
    }
}
