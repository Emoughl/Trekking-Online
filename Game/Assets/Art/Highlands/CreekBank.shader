Shader "Trekking/Creek Bank"
{
    Properties
    {
        _Stone ("Rock", 2D) = "gray" {}
        _Gravel ("Gravel", 2D) = "gray" {}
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
            TEXTURE2D(_Stone); SAMPLER(sampler_Stone);
            TEXTURE2D(_Gravel); SAMPLER(sampler_Gravel);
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
            half4 Frag(Varyings i) : SV_Target
            {
                half3 n = normalize(i.normal);
                float3 p = i.world;
                half3 w = n * n;
                half3 a = SAMPLE_TEXTURE2D(_Stone,sampler_Stone,p.zy * .49).rgb;
                half3 b = SAMPLE_TEXTURE2D(_Stone,sampler_Stone,p.xz * .49).rgb;
                half3 c = SAMPLE_TEXTURE2D(_Stone,sampler_Stone,p.xy * .49).rgb;
                half3 stone = a*w.x + b*w.y + c*w.z;
                half3 gravel = SAMPLE_TEXTURE2D(_Gravel,sampler_Gravel,p.xz * .68).rgb;
                half3 albedo = lerp(gravel, stone, i.tint.a) * i.tint.rgb;
                half h = p.y - (2.1 + .025 * (p.z + 40));
                half wet = 1 - smoothstep(.02, .26, h + .17 * (stone.g - .25));
                half moss = smoothstep(.15, .6, h) * saturate(n.y) * smoothstep(.08,.35,gravel.g);
                albedo *= lerp(half3(1,1,1),half3(.66,.92,.39),moss) * (1 - .53 * wet);
                Light sun = GetMainLight(TransformWorldToShadowCoord(p));
                half3 view = GetWorldSpaceNormalizeViewDir(p);
                half spec = wet * .13 * pow(saturate(dot(n, normalize(sun.direction + view))), 30);
                half3 diffuse = albedo * (.36 + .17 * n.y + sun.color * sun.shadowAttenuation * saturate(dot(n,sun.direction)));
                return half4(MixFog(diffuse + spec * sun.shadowAttenuation, i.fog),1);
            }
            ENDHLSL
        }
    }
}
