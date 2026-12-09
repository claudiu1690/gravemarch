// Gravemarch FX: solid old bone (and dark earth) for mesh particles: Grave Spikes, their chips and clods.
// Opaque and lit by the scene like the Synty props: main light with shadows, additional lights (Forward+ loop),
// ambient, fog. Faces are flat-shaded (normals rebuilt per pixel from screen derivatives), so baked lathe meshes and
// Synty meshes both read as low-poly facets.
// Mesh UV0.y = height along the piece (0 root, 1 tip): root stain -> body -> tip. UV0.x = a per-piece tone (0..1).
// Particle colour is DATA: R = warm emission (the eruption flash), G = brightness. B and A unused.
Shader "Gravemarch/FX/Knight Textured Bone"
{
    Properties
    {
        _BoneGrain ("Bone grain", 2D) = "white" {}
        _ColorTip ("Tip", Color) = (0.902, 0.843, 0.659, 1)
        _ColorBody ("Body", Color) = (0.761, 0.678, 0.471, 1)
        _ColorRoot ("Root stain", Color) = (0.353, 0.271, 0.149, 1)
        _RootTop ("Stain ends at (UV y)", Range(0, 1)) = 0.3
        _TipFrom ("Tip begins at (UV y)", Range(0, 1)) = 0.62
        _Variation ("Tone variation per piece", Range(0, 0.5)) = 0.12
        _Grain ("Grain per facet", Range(0, 0.5)) = 0.08
        [HDR] _Emission ("Flash emission colour", Color) = (0.84, 0.72, 0.4, 1)
        _EmissionStrength ("Flash strength", Float) = 0.3
        _Smoothness ("Smoothness", Range(0, 1)) = 0.28
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_BoneGrain);
        SAMPLER(sampler_BoneGrain);
        CBUFFER_START(UnityPerMaterial)
        half4 _ColorTip, _ColorBody, _ColorRoot, _Emission;
        half _RootTop, _TipFrom, _Variation, _Grain, _EmissionStrength, _Smoothness;
        CBUFFER_END
        float Hash3(float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17.0; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
        // the flat face normal, turned toward the viewer (Cull Off, so baked meshes need no particular winding)
        float3 FlatNormal(float3 ws)
        {
            float3 n = normalize(cross(ddy(ws), ddx(ws)));
            if (dot(n, _WorldSpaceCameraPos - ws) < 0) n = -n;
            return n;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            ZWrite On Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct A { float4 pos : POSITION; float4 col : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 pos : SV_POSITION; half4 col : COLOR; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; half fog : TEXCOORD2; };
            V vert(A i)
            {
                V o; o.ws = TransformObjectToWorld(i.pos.xyz); o.pos = TransformWorldToHClip(o.ws);
                o.col = i.col; o.uv = i.uv; o.fog = ComputeFogFactor(o.pos.z);
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                float3 n = FlatNormal(i.ws);
                float h = saturate(i.uv.y);
                half3 albedo = lerp(_ColorRoot.rgb, _ColorBody.rgb, smoothstep(0.0, _RootTop, h));
                albedo = lerp(albedo, _ColorTip.rgb, smoothstep(_TipFrom, 1.0, h));
                albedo *= 1.0 + (i.uv.x - 0.5) * 2.0 * _Variation;
                albedo *= 1.0 + (Hash3(floor(i.ws * 9.0 + n * 3.0)) - 0.5) * 2.0 * _Grain;
                float3 weights = abs(n);
                weights /= max(dot(weights, float3(1, 1, 1)), 0.001);
                float3 grainUV = i.ws * 2.8;
                half grain = SAMPLE_TEXTURE2D(_BoneGrain, sampler_BoneGrain, frac(grainUV.yz)).r * weights.x
                    + SAMPLE_TEXTURE2D(_BoneGrain, sampler_BoneGrain, frac(grainUV.xz)).r * weights.y
                    + SAMPLE_TEXTURE2D(_BoneGrain, sampler_BoneGrain, frac(grainUV.xy)).r * weights.z;
                albedo *= lerp(0.52, 1.24, grain) * i.col.g;

                InputData d = (InputData)0;
                d.positionWS = i.ws; d.positionCS = i.pos; d.normalWS = n;
                d.viewDirectionWS = SafeNormalize(GetWorldSpaceViewDir(i.ws));
                #if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE)
                d.shadowCoord = TransformWorldToShadowCoord(i.ws);
                #endif
                d.fogCoord = i.fog; d.bakedGI = SampleSH(n);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.pos);
                d.shadowMask = half4(1, 1, 1, 1);

                SurfaceData s = (SurfaceData)0;
                s.albedo = albedo; s.metallic = 0; s.specular = 0; s.smoothness = _Smoothness; s.occlusion = 1; s.alpha = 1;
                s.normalTS = half3(0, 0, 1);
                s.emission = _Emission.rgb * (_EmissionStrength * i.col.r);
                half4 c = UniversalFragmentPBR(d, s);
                c.rgb = MixFog(c.rgb, i.fog);
                return half4(c.rgb, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0 Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection; float3 _LightPosition;
            struct A { float4 pos : POSITION; float3 n : NORMAL; };
            float4 vert(A i) : SV_POSITION
            {
                float3 ws = TransformObjectToWorld(i.pos.xyz), nws = TransformObjectToWorldNormal(i.n);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 L = normalize(_LightPosition - ws);
                #else
                float3 L = _LightDirection;
                #endif
                float4 cs = TransformWorldToHClip(ApplyShadowBias(ws, nws, L));
                #if UNITY_REVERSED_Z
                cs.z = min(cs.z, UNITY_NEAR_CLIP_VALUE);
                #else
                cs.z = max(cs.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return cs;
            }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 vert(float4 pos : POSITION) : SV_POSITION { return TransformObjectToHClip(pos.xyz); }
            half frag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            ZWrite On Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            struct V { float4 pos : SV_POSITION; float3 ws : TEXCOORD0; };
            V vert(float4 pos : POSITION) { V o; o.ws = TransformObjectToWorld(pos.xyz); o.pos = TransformWorldToHClip(o.ws); return o; }
            half4 frag(V i) : SV_Target
            {
                float3 n = FlatNormal(i.ws);
                #if defined(_GBUFFER_NORMALS_OCT)
                float2 oct = PackNormalOctQuadEncode(n);
                return half4(PackFloat2To888(saturate(oct * 0.5 + 0.5)), 0);
                #else
                return half4(n, 0);
                #endif
            }
            ENDHLSL
        }
    }
}
