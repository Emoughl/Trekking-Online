Shader "Trekking/Creek"
{
    Properties
    {
        _Flow ("Ripple slopes and eddies", 2D) = "gray" {}
        _Sky ("Valley sky", 2D) = "black" {}
        _Speed ("Current (m/s)", Range(0, 2)) = 0.86
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            TEXTURE2D(_Flow); SAMPLER(sampler_Flow);
            TEXTURE2D(_Sky); SAMPLER(sampler_Sky);
            CBUFFER_START(UnityPerMaterial)
                float _Speed;
            CBUFFER_END
            struct Varyings
            {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
                float2 channel : TEXCOORD1;
                half fog : TEXCOORD2;
            };

            Varyings Vert(float3 p : POSITION)
            {
                Varyings o;
                o.world = TransformObjectToWorld(p);
                o.clip = TransformWorldToHClip(o.world);
                o.fog = ComputeFogFactor(o.clip.z);
                // Local transverse distance and longitudinal slope along CreekCenterX.
                float a = (o.world.z + 10) * .042;
                o.channel = float2(o.world.x - (48 + 5.5 * sin(a)), .231 * cos(a));
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 view = GetWorldSpaceNormalizeViewDir(i.world);
                float gap = LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(i.clip)), _ZBufferParams) + TransformWorldToView(i.world).z;
                float bank = smoothstep(1.55, 3.1, abs(i.channel.x));
                // The bed rises towards +Z. Two advected frequency bands travel towards -Z.
                float time = _Time.y * _Speed;
                float2 stream = float2(i.channel.x, i.world.z + time);
                half3 broad = SAMPLE_TEXTURE2D(_Flow, sampler_Flow, stream * float2(.163, .195)).rgb;
                float2 fineUV = (stream - float2(0, .32 * time)) * float2(.47,.63);
                half3 fine = SAMPLE_TEXTURE2D(_Flow, sampler_Flow, fineUV + .062 * broad.rg).rgb;
                half eddy = SAMPLE_TEXTURE2D(_Flow, sampler_Flow, float2(stream.x * .31 + broad.g * .049, stream.y * .067)).b;
                half2 slope = (broad.rg - .5) * .38 + (fine.rg - .5) * .22;
                half3 n = normalize(half3(slope.x, 1, slope.y - .025 - slope.x * i.channel.y));
                half3 r = reflect(-view, n);
                // Reuse the scene panorama for a subdued sky glint, without a reflection camera.
                float2 uv = float2(.506 - atan2(r.x, r.z) / (2 * PI), .54 + asin(clamp(r.y,-1,1)) / PI);
                half3 sky = SAMPLE_TEXTURE2D_LOD(_Sky, sampler_Sky, uv, 2).rgb * 3.2;
                sky = lerp(sky / (1 + sky), half3(.33,.46,.53), .25);
                half grazing = pow(1 - saturate(dot(view, n)), 4);
                half depth = saturate(gap * max(.14, view.y) * 1.04);
                half deep = smoothstep(.03, .91, depth) * (1 - .72 * bank);
                half3 water = lerp(half3(.072,.253,.199), half3(.008,.085,.108), deep);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                half sunlit = sun.shadowAttenuation * saturate(dot(n, sun.direction));
                water *= (.61 + .21 * eddy + sunlit * sun.color) * (1 - .29 * bank);
                water = lerp(water, sky, (.05 + grazing * .51) * (1 - .5 * bank));
                half glint = pow(saturate(dot(r, sun.direction)), 112);
                water += glint * sun.color * sun.shadowAttenuation * .74;

                // Break the current into short pale riffles where it touches submerged stones.
                half contact = 1 - smoothstep(.015, .33, max(0, gap));
                half riffle = smoothstep(.58, .84, broad.b * .55 + fine.b * .45);
                half threads = smoothstep(.68, .88, eddy + .23 * (fine.r - .5));
                half foam = saturate(contact * (.25 + riffle) + riffle * (.075 + bank * .31)
                    + threads * (.08 + .47 * fine.b));
                water = lerp(water, half3(.53,.62,.57) * (.53 + .58 * sunlit), foam);
                half opacity = saturate(.27 + deep * .51 + grazing * .28 + .55 * foam);
                return half4(MixFog(water, i.fog), opacity * smoothstep(0, .045, gap));
            }
            ENDHLSL
        }
    }
}
