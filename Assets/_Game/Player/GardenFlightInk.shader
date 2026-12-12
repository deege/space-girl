Shader "Space Girl/Garden Flight Ink"
{
    Properties
    {
        _InkColor ("Surface color", Color) = (1,1,1,1)
        _HitTint ("Hit tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "Universal2D" }
            Cull Back
            ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _InkColor;
                half4 _HitTint;
            CBUFFER_END
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half3 normalWS : TEXCOORD0;
            };

            Varyings Vert(float3 positionOS : POSITION, float3 normalOS : NORMAL)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(positionOS);
                o.normalWS = TransformObjectToWorldNormal(normalOS);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half3 n = normalize(i.normalWS);
                half key = dot(n, normalize(half3(-.3, .65, -.6)));
                half shade = .49 + .26 * smoothstep(.08, .15, key) + .25 * smoothstep(.55, .62, key);
                half3 fill = _InkColor.rgb * shade + half3(.025, .018, .048) * (1 - saturate(key));
                half edge = smoothstep(.16, .3, abs(n.z));
                half3 rim = lerp(half3(.026, .016, .045), half3(.16, .33, .38), smoothstep(.1,.8,n.y));
                return half4(lerp(rim, fill, edge) * _HitTint.rgb, 1);
            }
            ENDHLSL
        }
    }
}
