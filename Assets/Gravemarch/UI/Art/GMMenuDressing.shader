Shader "Gravemarch/UI/Menu Dressing"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite or preview", 2D) = "white" {}
        [HideInInspector] _Finish ("Finish", Float) = 0
        [HideInInspector] _FoilAt ("Foil band position", Float) = 0
        [HideInInspector] _FoilWindow ("Leather UV window", Vector) = (0,0,1,1)
        [HideInInspector] _DstBlend ("Destination blend", Float) = 10
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "CanUseSpriteAtlas" = "True" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One [_DstBlend]
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize, _ClipRect;
            float _Finish, _FoilAt;
            float4 _FoilWindow;

            struct Attributes { float4 position : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings
            {
                float4 position : SV_POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 local : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(input.position);
                output.color = input.color;
                output.uv = input.uv;
                output.local = input.position.xy;
                return output;
            }

            float3 DisplaySpace(float3 rgb)
            {
                #ifndef UNITY_COLORSPACE_GAMMA
                rgb = LinearToGammaSpace(rgb);
                #endif
                return rgb;
            }

            float3 WorkingSpace(float3 rgb)
            {
                #ifndef UNITY_COLORSPACE_GAMMA
                rgb = GammaToLinearSpace(rgb);
                #endif
                return rgb;
            }

            float3 ReserveRed(float3 rgb)
            {
                // Ember reaches 76/174 along the red-to-yellow portion of the hue wheel.
                // Leave blue/violet family accents alone and move red highlights toward orange.
                if (rgb.r > rgb.g && rgb.r > rgb.b && rgb.b < rgb.g + .22 * (rgb.r - rgb.g))
                {
                    float chroma = rgb.r - min(rgb.g, rgb.b);
                    if (chroma > 12.0 / 255.0) rgb.g = max(rgb.g, rgb.b + .46 * (rgb.r - rgb.b));
                }
                return rgb;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                if (_Finish == 8)
                {
                    float2 field = (uv * float2(400,540) - 24) / float2(352,492);
                    float leather = DisplaySpace(tex2D(_MainTex, _FoilWindow.xy + saturate(field) * _FoilWindow.zw).rgb).r;
                    float band = 1 - smoothstep(.015, .11, abs(uv.x + .21 * (uv.y - .5) - _FoilAt));
                    float edge = smoothstep(0, .04, min(min(uv.x, 1 - uv.x), min(uv.y, 1 - uv.y)));
                    return float4(input.color.rgb * input.color.a * band * leather * edge, 0);
                }
                float4 texel = tex2D(_MainTex, uv);
                float alpha = texel.a * input.color.a;
                float3 tint;
                if (_Finish > 3.5 && _Finish < 5.5) // lit previews
                {
                    float3 rgb = DisplaySpace(texel.rgb);
                    if (_Finish < 4.5)
                    {
                        float light = dot(rgb, float3(.2126, .7152, .0722));
                        float upper = tex2D(_MainTex, input.uv + float2(0, 3 * _MainTex_TexelSize.y)).a;
                        float lower = tex2D(_MainTex, input.uv - float2(0, 5 * _MainTex_TexelSize.y)).a;
                        float steel = .29 + .31 * sqrt(saturate(light));
                        steel *= lerp(1, .81, smoothstep(.26, .98, uv.x));
                        steel = lerp(steel, steel * .82, (1 - lower) * upper);
                        steel = lerp(steel, steel + .10, (1 - upper) * texel.a);
                        float3 warmSteel = steel * float3(.97, .99, 1);
                        // Retain the animated Domain bands through the grade.
                        float hue = max(rgb.r, rgb.b) - rgb.g;
                        float glow = smoothstep(.075, .32, hue);
                        rgb = lerp(warmSteel, saturate(.12 + .94 * rgb), glow * .78);
                    }
                    else
                    {
                        // Sample both sides of the alpha edge to keep the hood and blade readable.
                        float2 d = abs(_MainTex_TexelSize.xy) * 3;
                        float4 neighbours = float4(
                            tex2D(_MainTex, uv - float2(d.x, 0)).a,
                            tex2D(_MainTex, uv + float2(d.x, 0)).a,
                            tex2D(_MainTex, uv - float2(0, d.y)).a,
                            tex2D(_MainTex, uv + float2(0, d.y)).a);
                        float inner = min(min(neighbours.x, neighbours.y), min(neighbours.z, neighbours.w));
                        float outer = max(max(neighbours.x, neighbours.y), max(neighbours.z, neighbours.w));
                        float rim = max(0, texel.a - inner);
                        float halo = max(0, outer - texel.a) * .65;
                        float3 edgeInk = float3(.68, .76, .86);
                        rgb = lerp(rgb, max(rgb, edgeInk), rim * .65);
                        rgb = (rgb * texel.a + edgeInk * halo) / max(texel.a + halo, .0001);
                        alpha = (texel.a + halo) * input.color.a;
                    }
                    tint = WorkingSpace(ReserveRed(rgb)) * input.color.rgb;
                }
                else if (_Finish > 1.5 && _Finish < 3.5) // alpha-only sword layers
                {
                    tint = input.color.rgb;
                    if (_Finish > 2.5) alpha *= .75;
                }
                else
                {
                    // Project-authored additive masks supply brightness and opacity.
                    float shade = dot(DisplaySpace(texel.rgb), float3(.2126, .7152, .0722));
                    tint = WorkingSpace(DisplaySpace(input.color.rgb) * shade);
                }

                #ifdef UNITY_UI_CLIP_RECT
                alpha *= UnityGet2DClipping(input.local, _ClipRect);
                #endif
                if (_Finish == 1 || _Finish == 3)
                    // Express the visible glow strength in display units before adding light.
                    return float4(WorkingSpace(DisplaySpace(tint) * alpha * .65), alpha);
                return float4(tint * alpha, alpha);
            }
            ENDCG
        }
    }
}
