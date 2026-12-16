Shader "Trekking/Wet Rock Sheen"
{
    // Localized visual-only wet sheen for the authored Direct_041 ValleyRock strip (GDD §04 p6).
    // Premultiplied alpha (One, OneMinusSrcAlpha): SrcAlpha gently darkens damp stone pores while
    // SrcRGB adds non-emissive sun specular and Fresnel sky sheen aligned to the terrain layer UVs.
    Properties
    {
        _RockAlbedo ("Rock Albedo", 2D) = "gray" {}
        _BumpMap ("Rock Normal", 2D) = "bump" {}
        _TileScaleOffset ("Tile Scale Offset", Vector) = (0.1470588, 0.1470588, 0, 0)
        _NormalScale ("Normal Scale", Range(0, 2)) = 0.85
        _Wetness ("Wetness", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-50" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Back
            ZWrite Off
            ZTest LEqual
            Offset -1, -1
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_RockAlbedo); SAMPLER(sampler_RockAlbedo);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _TileScaleOffset;
                float _NormalScale;
                float _Wetness;
            CBUFFER_END

            struct Varyings
            {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half mask : TEXCOORD2;
                half fog : TEXCOORD3;
            };

            Varyings Vert(float3 p : POSITION, half3 normal : NORMAL, half4 color : COLOR)
            {
                Varyings o;
                o.world = TransformObjectToWorld(p);
                o.clip = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(normal);
                o.mask = color.a;
                o.fog = ComputeFogFactor(o.clip.z);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half wet = saturate((half)_Wetness) * saturate(i.mask);
                if (wet <= half(0.001)) return half4(0, 0, 0, 0);

                float2 rockUV = i.world.xz * _TileScaleOffset.xy + _TileScaleOffset.zw;
                half3 rockTex = SAMPLE_TEXTURE2D(_RockAlbedo, sampler_RockAlbedo, rockUV).rgb;
                half rockLuma = dot(rockTex, half3(0.299, 0.587, 0.114));
                half film = saturate(half(0.70) + half(0.45) * (rockLuma - half(0.5)));

                half3 N = SafeNormalize(i.normal);
                half3 T = SafeNormalize(cross(N, half3(0, 0, 1)));
                half3 B = SafeNormalize(cross(T, N));
                half3 ts = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, rockUV), (half)_NormalScale);
                half3 n = SafeNormalize(T * ts.x + B * ts.y + N * ts.z);

                half3 view = GetWorldSpaceNormalizeViewDir(i.world);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                half ndl = saturate(dot(n, sun.direction));
                half3 halfDir = SafeNormalize(sun.direction + view);
                half ndh = max(saturate(dot(n, halfDir)), half(0.0001));
                half tightSpec = pow(ndh, half(52.0)) * half(0.28);
                half broadSpec = pow(ndh, half(14.0)) * half(0.10);
                half3 sunSheen = (tightSpec + broadSpec) * sun.color * sun.shadowAttenuation * smoothstep(half(0.0), half(0.15), ndl);

                half ndv = saturate(dot(n, view));
                half omv = half(1.0) - ndv;
                half omv2 = omv * omv;
                half fresnel = half(0.04) + half(0.96) * (omv2 * omv2);
                half3 refl = reflect(-view, n);
                half skyMask = smoothstep(half(-0.08), half(0.45), refl.y);
                half3 skyLight = max(half3(0, 0, 0), SampleSH(refl));
                half3 skySheen = skyLight * (half(0.07) + half(0.30) * fresnel) * skyMask * (half(0.65) + half(0.35) * sun.shadowAttenuation);

                half3 sheen = (sunSheen + skySheen) * film;
                sheen = sheen / (half(1.0) + sheen * half(0.65));

                half fogVis = MixFogColor(half3(1, 1, 1), half3(0, 0, 0), i.fog).r;
                half darken = wet * (half(0.20) + half(0.08) * (half(1.0) - rockLuma)) * fogVis;
                return half4(sheen * wet * fogVis, darken);
            }
            ENDHLSL
        }
    }
}
