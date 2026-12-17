Shader "Space Girl/Garden Motion"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [HideInInspector] _Moon ("Moon", Float) = 0
        [HideInInspector] _GardenSeconds ("Stage clock", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "Universal2D" }
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
            };

            struct Varyings
            {
                COMMON_2D_OUTPUTS
                half4 color : COLOR;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _GardenSeconds;
                float _Moon;
            CBUFFER_END

            Varyings Vert(Attributes input)
            {
                Varyings o = CommonUnlitVertex(input);
                o.color = input.color * unity_SpriteColor;
                return o;
            }

            // GardenSky.svg uses a 96 px disk at (893,178). Keep the rim and orbit lines still.
            float2 MoonBands(float2 uv, float time)
            {
                float2 size = float2(1280, 720);
                float2 p = uv * size - float2(893, 720 - 178);
                float radius2 = dot(p, p);
                if (radius2 >= 96 * 96) return uv;
                float interior = 1 - smoothstep(58 * 58, 95 * 95, radius2);
                float stream = sin(time * .64 + p.y * .042);
                float curl = sin(p.x * .045 - time * .95 + stream);
                return uv + float2(20 * stream, 5 * curl) * interior / size;
            }

            // Bend from the roots, pin both panel edges and stagger neighboring flower heads.
            float2 Sway(float2 uv, float time)
            {
                uint width, height;
                _MainTex.GetDimensions(width, height);
                float bend = smoothstep(.03, .43, uv.y);
                float edge = smoothstep(0, 112, min(uv.x, 1 - uv.x) * width);
                float phase = time * 1.56 - uv.x * width * .005 - uv.y * .8;
                float wind = sin(phase) + .19 * sin(phase * 1.73 + .8);
                float sway = min(26.0, height * .076) * wind * bend * edge;
                uv.x += sway / width;
                uv.y += (.006 * sway * sway) / height;
                return uv;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                if (_Moon > .5) input.uv = MoonBands(input.uv, _GardenSeconds);
                else input.uv = Sway(input.uv, _GardenSeconds);
                return CommonUnlitFragment(input, input.color);
            }
            ENDHLSL
        }
    }
}
