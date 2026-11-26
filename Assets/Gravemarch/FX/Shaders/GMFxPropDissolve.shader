// Gravemarch FX: a prop drawn as a mesh particle that can dissolve (round 21, the loot chest).
// The prop's own atlas texture, lit by the main light and ambient (no shadows), opaque with alpha-test.
// Particle colour R is DATA: 1 = whole, 0 = gone; in between the prop is eaten by world-space noise from the top down,
// with a thin burning edge in _ColorCore (the loot's rarity colour, set by GMFxLoot through a property block).
Shader "Gravemarch/FX/PropDissolve"
{
    Properties
    {
        _MainTex ("Atlas", 2D) = "white" {}
        _NoiseTex ("Dissolve noise", 2D) = "gray" {}
        _Tint ("Tint", Color) = (1,1,1,1)
        [HDR] _ColorCore ("Burn edge", Color) = (1,0.6,0.25,1)
        _EdgeW ("Burn edge width", Range(0.005,0.3)) = 0.025
        _TopDown ("Top-down bias", Range(0,1)) = 0.45
        [HDR] _ColorMid ("Rim colour (rarity)", Color) = (0.6,0.65,0.7,1)
        _Rim ("Rim strength", Range(0,3)) = 0
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" "RenderPipeline"="UniversalPipeline" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
        TEXTURE2D(_NoiseTex); SAMPLER(sampler_NoiseTex);
        CBUFFER_START(UnityPerMaterial)
        float4 _MainTex_ST; float4 _Tint, _ColorCore, _ColorMid; float _EdgeW, _TopDown, _Rim;
        CBUFFER_END
        struct A { float4 pos : POSITION; float3 n : NORMAL; float4 col : COLOR; float2 uv : TEXCOORD0; };
        struct V { float4 pos : SV_POSITION; float4 col : COLOR; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; float3 n : TEXCOORD2; float3 os : TEXCOORD3; };
        V vert(A i)
        {
            V o; o.ws = TransformObjectToWorld(i.pos.xyz); o.pos = TransformWorldToHClip(o.ws);
            o.n = TransformObjectToWorldNormal(i.n); o.col = i.col; o.uv = i.uv; o.os = i.pos.xyz; return o;
        }
        // > 0 where the prop still stands; the value near 0 is the burning edge
        float Dissolve(V i)
        {
            float d = saturate(i.col.r);
            if (d >= 0.999) return 1.0;
            float n = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, i.ws.xz * 1.9).r * 0.55 + SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, i.ws.xy * 1.9 + 0.37).r * 0.45;
            float h = saturate(i.os.y / 1.1);                      // 0 at the base, 1 at the top of the chest
            n = lerp(n, 1.0 - h, _TopDown);                         // the top goes first
            return n - (1.0 - d) * 1.08 + 0.04;
        }
        ENDHLSL
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" }
            ZWrite On Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            // lit like the scene's own props (main light, Forward+ point lights, ambient): the battle scenes are lit by torches
            half4 frag(V i) : SV_Target
            {
                float k = Dissolve(i); clip(k);
                half3 alb = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv * _MainTex_ST.xy + _MainTex_ST.zw).rgb * _Tint.rgb;
                float3 n = normalize(cross(ddy(i.ws), ddx(i.ws)));
                float3 v = SafeNormalize(GetWorldSpaceViewDir(i.ws));
                if (dot(n, v) < 0) n = -n;
                InputData d = (InputData)0;
                d.positionWS = i.ws; d.positionCS = i.pos; d.normalWS = n; d.viewDirectionWS = v;
                #if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE)
                d.shadowCoord = TransformWorldToShadowCoord(i.ws);
                #endif
                d.bakedGI = SampleSH(n); d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.pos); d.shadowMask = half4(1, 1, 1, 1);
                SurfaceData s = (SurfaceData)0;
                s.albedo = alb; s.smoothness = 0.15; s.occlusion = 1; s.alpha = 1; s.normalTS = half3(0, 0, 1);
                float edge = 1.0 - smoothstep(0.0, _EdgeW, k);
                s.emission = _ColorCore.rgb * edge * 0.55;   // a thin ember line, not a white blotch
                // round 21: a rim in the rarity colour so the chest pops off dark ground from the war-table camera
                s.emission += _ColorMid.rgb * pow(1.0 - saturate(dot(n, v)), 2.5) * _Rim;
                return half4(UniversalFragmentPBR(d, s).rgb, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment fragD
            half4 fragD(V i) : SV_Target { clip(Dissolve(i)); return 0; }
            ENDHLSL
        }
    }
}
