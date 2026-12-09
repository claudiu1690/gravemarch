// Gravemarch FX: ground sigil, projected. Same banded-mask look and particle-colour data as Gravemarch/FX/Sprite
// (R = erosion, G = brightness, B = radial wipe, A = opacity), but drawn as a shallow box (a cube mesh particle) that
// reads the camera depth texture and paints the mask onto whatever ground lies inside the box. So rings follow slopes and
// steps without any mesh fitting. Impact marks instead use a depth-tested sheet on the sampled floor plane.
// Needs: the URP depth texture (on in PC_RPAsset), and the particle renderer's vertex streams set to
// Position, Color, UV, Center (GMFxKit does this). The cube's UV holds its local XZ, from which the vertex shader
// recovers the box's size and yaw, so particle size, spin and hierarchy scale all just work.
Shader "Gravemarch/FX/Ground"
{
    Properties
    {
        _MainTex ("Mask", 2D) = "white" {}
        _NoiseTex ("Erosion noise", 2D) = "gray" {}
        _NoiseScale ("Noise scale", Float) = 1
        _NoiseAmt ("Noise amount", Range(0,1)) = 0
        [HDR] _ColorEdge ("Edge colour", Color) = (0.1,0.2,0.6,1)
        [HDR] _ColorMid ("Mid colour", Color) = (0.3,0.7,1,1)
        [HDR] _ColorCore ("Core colour", Color) = (0.8,0.95,1,1)
        _Cut ("Cut", Range(0,1)) = 0.05
        _Soft ("Edge softness", Range(0.001,1)) = 0.05
        _MidAt ("Mid band at", Range(0,1)) = 0.15
        _CoreAt ("Core band at", Range(0,1)) = 0.5
        _BandSoft ("Band softness", Range(0.001,1)) = 0.03
        _Opaque ("Opaque (0 add, 1 blend)", Range(0,1)) = 0
        _Alpha ("Alpha", Range(0,1)) = 1
        _Wipe ("Radial wipe", Float) = 0
        _Offset ("Unused (kept so materials share one layout)", Float) = 0
        [Enum(Volume,8,Contact,4)] _ReceiverTest ("Receiver depth test", Float) = 8
        _ContactPlane ("Floor plane (world normal, distance)", Vector) = (0,0,0,0)
        _KnightMaxRise ("Maximum receiver height", Float) = 0
        _KnightRingWidth ("Ring width in metres", Float) = 0
        _BodyClip ("Ground only, not bodies (round 33)", Range(0,1)) = 0
        // VFX redesign (2026-12-09): optional multiply stain. Defaults keep every existing material unchanged.
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src blend", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst blend", Float) = 10
        _Multiply ("Multiply stain (set Src DstColor, Dst Zero)", Range(0,1)) = 0
        [Enum(UnityEngine.Rendering.CompareFunction)] _BodyStencilComp ("Body stencil test (NotEqual = never on bodies)", Float) = 6
    }
    SubShader
    {
        Tags { "Queue"="Transparent-10" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Blend [_SrcBlend] [_DstBlend]
            ZWrite Off ZTest [_ReceiverTest] Cull Front
            // 2026-12-05 owner review ("that aura should be on the ground... when enemies fall down, that aura is over them"):
            // the renderer's "GM Body Mask" pass (PC_Renderer, Gravemarch/FX/BodyMask) marks every visible pixel of the hero
            // and the enemies (layers 8 and 9, standing or fallen) with stencil bit 8. The projected ground paint skips those
            // pixels, so a ring or zone lies on the floor under the bodies instead of being painted over them.
            Stencil { Ref 8 ReadMask 8 Comp [_BodyStencilComp] }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_NoiseTex); SAMPLER(sampler_NoiseTex);
            CBUFFER_START(UnityPerMaterial)
            float _ReceiverTest, _KnightMaxRise, _KnightRingWidth; float4 _ContactPlane;
            float4 _MainTex_ST; float4 _ColorEdge, _ColorMid, _ColorCore;
            float _NoiseScale, _NoiseAmt, _Cut, _Soft, _MidAt, _CoreAt, _BandSoft, _Opaque, _Alpha, _Wipe, _Offset, _BodyClip, _Multiply;
            CBUFFER_END
            struct A { float4 pos : POSITION; float4 col : COLOR; float4 uvc : TEXCOORD0; float cz : TEXCOORD1; };
            struct V { float4 pos : SV_POSITION; float4 col : COLOR; float3 centre : TEXCOORD0; float4 box : TEXCOORD1; float2 contactUV : TEXCOORD2; };
            V vert(A i)
            {
                V o; float3 ws = TransformObjectToWorld(i.pos.xyz);
                o.pos = TransformWorldToHClip(ws); o.col = i.col;
                float3 c = float3(i.uvc.zw, i.cz);
                float2 d = ws.xz - c.xz; float len = max(length(d), 1e-5);
                float2 a = normalize(i.uvc.xy), b = d / len;
                o.centre = c;
                o.box = float4(dot(a, b), a.x * b.y - a.y * b.x, len / 0.70710678, abs(ws.y - c.y));   // cos, sin, size, half height
                o.contactUV = i.uvc.xy + 0.5;
                if (_ReceiverTest < 5.0)
                {
                    // Collapse the decal box to the floor. Its vertical faces are degenerate,
                    // and front-face culling leaves a single sheet. Opaque actors occlude it.
                    float3 n = _ContactPlane.xyz;
                    ws.y = n.y > 0.1 ? -(dot(n.xz, ws.xz) + _ContactPlane.w) / max(n.y, 0.1) : c.y;
                    ws.y += 0.025;
                    o.pos = TransformWorldToHClip(ws);
                }
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                float2 uv0 = i.contactUV;
                if (_ReceiverTest > 5.0)
                {
                    float2 suv = GetNormalizedScreenSpaceUV(i.pos);
                    float depth = SampleSceneDepth(suv);
                    float3 s = ComputeWorldSpacePosition(suv, depth, UNITY_MATRIX_I_VP);
                    float3 rel = s - i.centre;
                    clip(i.box.w - abs(rel.y));
                    if (_KnightMaxRise > 0) clip(_KnightMaxRise - rel.y);
                    // round 33 (Core A, owner note 5: "the xp shrine has an odd glow on the characters while sitting inside it"):
                    // the box is tall enough for slopes, so the up-facing tops of bodies standing in it (heads, shoulders, arms)
                    // were painted with the ring's glow. Only ground near the ring's own height is painted now: 0.3 m at the
                    // centre, rising 0.1 m per metre out (a 5.7 degree slope either way), at most 1 m: under a body's shoulders.
                    if (_BodyClip > 0.5) clip(min(0.3 + 0.1 * length(rel.xz), 1.0) - abs(rel.y));   // on for the shrine and ground rings (their materials)
                    float2 l = float2(i.box.x * rel.x + i.box.y * rel.z, -i.box.y * rel.x + i.box.x * rel.z) / i.box.z;
                    clip(0.5 - abs(l));
                    float3 n = normalize(cross(ddy(s), ddx(s)));
                    clip(abs(n.y) - 0.2);   // loose on purpose: the rebuilt normal is noisy at grazing angles far from the camera
                    uv0 = l + 0.5;
                }
                if (_KnightRingWidth > 0)
                {
                    float2 radial = uv0 - 0.5;
                    float distance = length(radial);
                    float band = min(0.5, _KnightRingWidth / max(i.box.z, 0.001));
                    clip(distance - (0.5 - band));
                    uv0 = 0.5 + radial / max(distance, 0.001) * lerp(0.25, 0.5, saturate((distance - 0.5 + band) / band));
                }
                half4 t = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, uv0 * _MainTex_ST.xy + _MainTex_ST.zw, 1);   // fixed mip: screen derivatives jump at depth edges
                float v = t.r * t.a;
                float nz = SAMPLE_TEXTURE2D_LOD(_NoiseTex, sampler_NoiseTex, uv0 * _NoiseScale, 0).r;
                v *= lerp(1.0, nz * 1.7, _NoiseAmt);
                float thr = _Cut + (1.0 - i.col.r) * (1.0 - _Cut);
                float x = v - thr;
                float a = smoothstep(0.0, _Soft, x);
                if (_Wipe > 0.5)
                {
                    float2 dd = uv0 - 0.5;
                    float ang = atan2(dd.x, dd.y) / 6.2831853 + 0.5;
                    a *= smoothstep(0.0, 0.02, i.col.b * 1.02 - ang);
                }
                half3 c = lerp(_ColorEdge.rgb, _ColorMid.rgb, smoothstep(_MidAt, _MidAt + _BandSoft, x));
                c = lerp(c, _ColorCore.rgb, smoothstep(_CoreAt, _CoreAt + _BandSoft, x));
                a *= i.col.a * _Alpha;
                c *= i.col.g;
                if (_Multiply > 0.5) return half4(lerp(half3(1, 1, 1), c, saturate(a)), 1);
                return half4(c * a, a * _Opaque);
            }
            ENDHLSL
        }
    }
}
