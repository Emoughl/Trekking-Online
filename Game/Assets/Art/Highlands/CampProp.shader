Shader "Trekking/Camp Prop"
{
    // Vertex-coloured campsite props. Colour alpha selects the surface:
    // 0 = plain fabric, metal or cut wood; 0.5 = bark; 1 = stone.
    Properties
    {
        _Bark ("Bark", 2D) = "gray" {}
        _Stone ("Stone", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_Bark); SAMPLER(sampler_Bark);
            TEXTURE2D(_Stone); SAMPLER(sampler_Stone);
            struct Varyings
            {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half4 tint : COLOR;
                half fog : TEXCOORD2;
            };
            Varyings Vert(float3 p : POSITION, half3 normal : NORMAL, half4 color : COLOR)
            {
                Varyings o;
                o.world = TransformObjectToWorld(p);
                o.clip = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(normal);
                o.tint = color;
                o.fog = ComputeFogFactor(o.clip.z);
                return o;
            }
            half3 Triplanar(TEXTURE2D_PARAM(tex, samp), float3 p, half3 w, float scale)
            {
                return SAMPLE_TEXTURE2D(tex, samp, p.zy * scale).rgb * w.x
                     + SAMPLE_TEXTURE2D(tex, samp, p.xz * scale).rgb * w.y
                     + SAMPLE_TEXTURE2D(tex, samp, p.xy * scale).rgb * w.z;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half3 n = normalize(i.normal);
                float3 p = i.world;
                half3 w = n * n;
                half3 bark = Triplanar(TEXTURE2D_ARGS(_Bark, sampler_Bark), p, w, 1.6) * 2.2;
                half3 stone = Triplanar(TEXTURE2D_ARGS(_Stone, sampler_Stone), p, w, .7) * 1.9;
                // Plain surfaces get a faint large-scale mottling so fabric does not read as flat plastic.
                half grain = SAMPLE_TEXTURE2D(_Stone, sampler_Stone, p.xz * .23 + p.y * .31).g;
                half3 plain = lerp(.9, 1.08, grain).xxx;
                half3 surface = i.tint.a < .25 ? plain : (i.tint.a < .75 ? bark : stone);
                half3 albedo = i.tint.rgb * surface;
                Light sun = GetMainLight(TransformWorldToShadowCoord(p));
                half3 diffuse = albedo * (.36 + .17 * n.y + sun.color * sun.shadowAttenuation * saturate(dot(n, sun.direction)));
                return half4(MixFog(diffuse, i.fog), 1);
            }
            ENDHLSL
        }
    }
}
