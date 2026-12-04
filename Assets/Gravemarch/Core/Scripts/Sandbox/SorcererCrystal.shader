Shader "Gravemarch/Sandbox/Sorcerer Crystal"
{
    Properties
    {
        _Body ("Body", Color) = (.54,.16,.25,1)
        _Shadow ("Shadow", Color) = (.29,.06,.13,1)
        _Glint ("Cut edge", Color) = (.94,.85,.87,1)
        _Glow ("Internal glow", Range(0,1)) = .14
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Body, _Shadow, _Glint;
                float _Glow;
            CBUFFER_END
            struct Vertex { float4 position:POSITION; };
            struct Fragment { float4 position:SV_POSITION; float3 world:TEXCOORD0; float height:TEXCOORD1; };
            Fragment vert(Vertex v)
            {
                Fragment o;
                o.world = TransformObjectToWorld(v.position.xyz);
                o.position = TransformWorldToHClip(o.world);
                o.height = v.position.y;
                return o;
            }
            half4 frag(Fragment i):SV_Target
            {
                float3 view = GetWorldSpaceNormalizeViewDir(i.world);
                float3 face = normalize(cross(ddx(i.world),ddy(i.world)));
                face = faceforward(face,-view,face);
                float3 light = normalize(_MainLightPosition.xyz + float3(0,.0001,0));
                float diffuse = saturate(dot(face,light));
                float rim = pow(1-saturate(dot(face,view)),3);
                float3 colour = lerp(_Shadow.rgb,_Body.rgb,diffuse);
                colour *= .75 + .25 * saturate(_MainLightColor.rgb);
                colour += _Body.rgb * _Glow * (.4 + 1.8*rim);
                // Only a narrow cut at the tip catches the pale specular colour.
                float glint = pow(saturate(dot(face,SafeNormalize(light+view))),36)
                    * smoothstep(.34,.50,i.height);
                // Reserve the pale reflection for the narrow tip. The broad faces
                // keep the wine pigment even under an oblique key light.
                float3 lit = min(colour, _Body.rgb * (1 + _Glow));
                return half4(lerp(lit,_Glint.rgb,glint*glint*.065),1);
            }
            ENDHLSL
        }
    }
}
