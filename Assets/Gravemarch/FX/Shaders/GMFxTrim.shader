// Gravemarch FX: emissive weapon-edge trim for specials (round 18, brief D: "emissive trim = eyes and weapon edge only").
// An OVERLAY material: appended as an extra material slot on a weapon renderer (as FrostSkin is on frozen bodies), it
// draws the mesh a second time, additive, lighting only the edges seen side-on (fresnel) in the rank colour, with a slow
// pulse running up the weapon. The weapon's own material and texture are untouched (weapons are never tinted).
Shader "Gravemarch/FX/Trim"
{
    Properties
    {
        [HDR] _Color ("Trim colour", Color) = (1,0.9,0.7,1)
        _Power ("Edge tightness", Range(0.5,8)) = 3
        _Intensity ("Intensity", Range(0,4)) = 1
        _Pulse ("Pulse depth", Range(0,1)) = 0.35
        _PulseSpeed ("Pulse speed", Float) = 1.6
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Blend One One
            ZWrite Off ZTest LEqual Cull Back
            Offset -1, -1
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Color; float _Power, _Intensity, _Pulse, _PulseSpeed;
            CBUFFER_END
            struct A { float4 pos : POSITION; float3 n : NORMAL; };
            struct V { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float3 ws : TEXCOORD1; };
            V vert(A i)
            {
                V o; o.ws = TransformObjectToWorld(i.pos.xyz); o.pos = TransformWorldToHClip(o.ws);
                o.n = TransformObjectToWorldNormal(i.n); return o;
            }
            half4 frag(V i) : SV_Target
            {
                float3 n = normalize(i.n), v = normalize(GetWorldSpaceViewDir(i.ws));
                float f = pow(1.0 - saturate(abs(dot(n, v))), _Power);
                float pulse = 1.0 - _Pulse + _Pulse * (0.5 + 0.5 * sin(_Time.y * _PulseSpeed * 6.2831853 - i.ws.y * 5.0));
                return half4(_Color.rgb * f * pulse * _Intensity, 0);
            }
            ENDHLSL
        }
    }
}
