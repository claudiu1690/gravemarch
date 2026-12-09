// The march territory map's hide, composed once per map screen (MarchLand.Compose). Every input was baked by
// MarchLandBuilder from the approved round-5 painter; all colour maths is in the painter's sRGB values and the
// result is written to an sRGB target, so the hide looks as the baked still did.
//   pass 0: albedo, pass 1: emission
Shader "Hidden/Gravemarch/MarchLandCompose"
{
    Properties
    {
        _MainTex ("", 2D) = "black" {}
        _W0 ("", 2D) = "black" {}
        _W1 ("", 2D) = "black" {}
        _W2 ("", 2D) = "black" {}
        _W3 ("", 2D) = "black" {}
        _W4 ("", 2D) = "black" {}
        _W5 ("", 2D) = "black" {}
        _S0 ("", 2D) = "black" {}
        _S1 ("", 2D) = "black" {}
        _S2 ("", 2D) = "black" {}
        _S3 ("", 2D) = "black" {}
        _S4 ("", 2D) = "black" {}
        _S5 ("", 2D) = "black" {}
        _F1 ("", 2D) = "black" {}
        _F2 ("", 2D) = "black" {}
        _F3 ("", 2D) = "black" {}
        _F4 ("", 2D) = "black" {}
        _F5 ("", 2D) = "black" {}
        _F6 ("", 2D) = "black" {}
        _F7 ("", 2D) = "black" {}
        _F8 ("", 2D) = "black" {}
        _F9 ("", 2D) = "black" {}
        _F10 ("", 2D) = "black" {}
        _F11 ("", 2D) = "black" {}
        _F12 ("", 2D) = "black" {}
        _F13 ("", 2D) = "black" {}
        _F14 ("", 2D) = "black" {}
        _F15 ("", 2D) = "black" {}
        _F16 ("", 2D) = "black" {}
        _E4 ("", 2D) = "black" {}
        _E5 ("", 2D) = "black" {}
        _E11 ("", 2D) = "black" {}
        _E14 ("", 2D) = "black" {}
        _T1 ("", 2D) = "black" {}
        _T2 ("", 2D) = "black" {}
        _T3 ("", 2D) = "black" {}
        _T4 ("", 2D) = "black" {}
        _T6 ("", 2D) = "black" {}
        _D ("", 2D) = "black" {}
        _LinePx ("", Float) = 172.6
    }
    SubShader
    {
        ZTest Always Cull Off ZWrite Off
        CGINCLUDE
        #include "UnityCG.cginc"
        #pragma target 4.5
        UNITY_DECLARE_TEX2D(_W0);
        UNITY_DECLARE_TEX2D_NOSAMPLER(_W1); UNITY_DECLARE_TEX2D_NOSAMPLER(_W2); UNITY_DECLARE_TEX2D_NOSAMPLER(_W3);
        UNITY_DECLARE_TEX2D_NOSAMPLER(_W4); UNITY_DECLARE_TEX2D_NOSAMPLER(_W5);
        UNITY_DECLARE_TEX2D_NOSAMPLER(_S0); UNITY_DECLARE_TEX2D_NOSAMPLER(_S1); UNITY_DECLARE_TEX2D_NOSAMPLER(_S2);
        UNITY_DECLARE_TEX2D_NOSAMPLER(_S3); UNITY_DECLARE_TEX2D_NOSAMPLER(_S4); UNITY_DECLARE_TEX2D_NOSAMPLER(_S5);
        UNITY_DECLARE_TEX2D_NOSAMPLER(_F1); UNITY_DECLARE_TEX2D_NOSAMPLER(_F2); UNITY_DECLARE_TEX2D_NOSAMPLER(_F3);
        UNITY_DECLARE_TEX2D_NOSAMPLER(_F4); UNITY_DECLARE_TEX2D_NOSAMPLER(_F5); UNITY_DECLARE_TEX2D_NOSAMPLER(_F6);
        UNITY_DECLARE_TEX2D_NOSAMPLER(_F7); UNITY_DECLARE_TEX2D_NOSAMPLER(_F8); UNITY_DECLARE_TEX2D_NOSAMPLER(_F9);
        UNITY_DECLARE_TEX2D_NOSAMPLER(_F10); UNITY_DECLARE_TEX2D_NOSAMPLER(_F11); UNITY_DECLARE_TEX2D_NOSAMPLER(_F12);
        UNITY_DECLARE_TEX2D_NOSAMPLER(_F13); UNITY_DECLARE_TEX2D_NOSAMPLER(_F14); UNITY_DECLARE_TEX2D_NOSAMPLER(_F15);
        UNITY_DECLARE_TEX2D_NOSAMPLER(_F16);
        UNITY_DECLARE_TEX2D_NOSAMPLER(_E4); UNITY_DECLARE_TEX2D_NOSAMPLER(_E5); UNITY_DECLARE_TEX2D_NOSAMPLER(_E11);
        UNITY_DECLARE_TEX2D_NOSAMPLER(_E14);
        UNITY_DECLARE_TEX2D_NOSAMPLER(_T1); UNITY_DECLARE_TEX2D_NOSAMPLER(_T2); UNITY_DECLARE_TEX2D_NOSAMPLER(_T3);
        UNITY_DECLARE_TEX2D_NOSAMPLER(_T4); UNITY_DECLARE_TEX2D_NOSAMPLER(_T6); UNITY_DECLARE_TEX2D_NOSAMPLER(_D);
        float4 _M[102]; // MarchLand.FieldCount (17) x six RGBA territory masks
        float4 _BR[6];
        float4 _HZ[6];
        float _Top, _LinePx;

        #define TEX(t, uv) UNITY_SAMPLE_TEX2D_SAMPLER(t, _W0, uv)

        static float4 W[6];
        static float4 S[6];

        float WF(int f)
        {
            float s = 0;
            [unroll] for (int k = 0; k < 6; k++) s += dot(W[k], _M[f * 6 + k]);
            return s;
        }

        float3 Lin(float3 c) { return float3(GammaToLinearSpaceExact(c.r), GammaToLinearSpaceExact(c.g), GammaToLinearSpaceExact(c.b)); }

        void Paint(float2 uv, out float3 col, out float3 emis)
        {
            W[0] = TEX(_W0, uv); W[1] = TEX(_W1, uv); W[2] = TEX(_W2, uv); W[3] = TEX(_W3, uv); W[4] = TEX(_W4, uv); W[5] = TEX(_W5, uv);
            S[0] = TEX(_S0, uv); S[1] = TEX(_S1, uv); S[2] = TEX(_S2, uv); S[3] = TEX(_S3, uv); S[4] = TEX(_S4, uv); S[5] = TEX(_S5, uv);
            float3 c = WF(1) * TEX(_F1, uv).rgb + WF(2) * TEX(_F2, uv).rgb + WF(3) * TEX(_F3, uv).rgb + WF(4) * TEX(_F4, uv).rgb
                     + WF(5) * TEX(_F5, uv).rgb + WF(6) * TEX(_F6, uv).rgb + WF(7) * TEX(_F7, uv).rgb + WF(8) * TEX(_F8, uv).rgb
                     + WF(9) * TEX(_F9, uv).rgb + WF(10) * TEX(_F10, uv).rgb + WF(11) * TEX(_F11, uv).rgb + WF(12) * TEX(_F12, uv).rgb
                     + WF(13) * TEX(_F13, uv).rgb + WF(14) * TEX(_F14, uv).rgb + WF(15) * TEX(_F15, uv).rgb + WF(16) * TEX(_F16, uv).rgb;
            float3 e = WF(4) * TEX(_E4, uv).rgb + WF(5) * TEX(_E5, uv).rgb + WF(11) * TEX(_E11, uv).rgb + WF(14) * TEX(_E14, uv).rgb;
            float4 t1 = TEX(_T1, uv), t2 = TEX(_T2, uv), t3 = TEX(_T3, uv), t4 = TEX(_T4, uv), d = TEX(_D, uv);
            float aw = d.r, a = d.g, coast = d.b;
            bool land = coast > 0;
            // frontier, sparks and snow
            c = c * t1.a + t1.rgb;
            e += TEX(_T6, uv).rgb;
            // the state of each territory: the choices brighter, the lines ahead dim and hazed
            float br = 0, hz = 0;
            [unroll] for (int k = 0; k < 6; k++) { br += dot(S[k], _BR[k]); hz += dot(S[k], _HZ[k]); }
            br = 1 + (br - 1) * (1 - t2.a * 0.75);
            c *= br;
            if (br > 1) e += c * (br - 1) * 0.3;
            c = lerp(c, t2.rgb, hz * 0.42);
            e *= 1 - hz * 0.6;
            if (!land) e = 0;
            // coast, river, grain, hatching and the inked borders (off the land: the mountains and the sea)
            c = c * (t3.a * 2) + t3.rgb;
            // the gold border round the land you hold
            if (aw < _Top + 0.15 && a > -3)
            {
                float top = (_Top - aw) * _LinePx;
                float g = abs(land && top > 0 ? min(coast, top) : (!land ? coast : top));
                bool topEdge = abs(top) < abs(coast);
                if (!topEdge && aw > _Top) g = 99;
                float core = 1 - smoothstep(0.8, 2.0, g), halo = (1 - smoothstep(2, 10, g)) * (land && top > 0 ? 1 : 0.4);
                float power = topEdge ? 1.0 : 0.55;
                c = lerp(c, float3(0.949, 0.761, 0.353), core * 0.95);
                c = lerp(c, c * 1.25 + float3(0.227, 0.141, 0.031), halo * 0.35 * power);
                e += float3(1.0, 0.722, 0.29) * (core * 1.2 + halo * 0.18) * power;
            }
            // stains, creases and the hide's rim
            c = c * (t4.a * 2) + t4.rgb;
            col = saturate(c);
            emis = saturate(e);
        }

        float4 FragBase(v2f_img i) : SV_Target { float3 c, e; Paint(i.uv, c, e); return float4(Lin(c), 1); }
        float4 FragEmis(v2f_img i) : SV_Target { float3 c, e; Paint(i.uv, c, e); return float4(Lin(e), 1); }
        ENDCG
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment FragBase
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment FragEmis
            ENDCG }
    }
}
