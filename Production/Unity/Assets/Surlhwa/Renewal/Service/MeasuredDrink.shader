Shader "Surlhwa/Measured Drink"
{
    Properties
    {
        [MainColor] _BaseColor ("Batch", Color) = (1,1,1,1)
        _LowerTone ("Disturbed lower contact", Color) = (0,0,0,0)
        _Surface ("Exposed surface", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "UniversalMaterialType"="Unlit" }
        Pass
        {
            Cull Off
            ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _LowerTone;
                half _Surface;
            CBUFFER_END
            struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(float3 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(positionOS);
                o.uv = uv;
                return o;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                // Mesh edges own volume. Keep the disturbance within its actual upper layer.
                float2 p = saturate(input.uv);
                float lip = min(.17, fwidth(p.y) * max(1, _ScreenParams.y / 740.0));
                float segment = floor(p.x * 11);
                float reach = .28 + .22 * frac(segment*.38) + .12 * frac(segment*.76);
                half blur = _LowerTone.a * (.12 + .67 * (1 - smoothstep(.02, reach, p.y)));
                half3 c = lerp(_BaseColor.rgb, _LowerTone.rgb, blur);
                c *= p.x < .09 || p.x > .90 ? .65 : p.x > .74 ? .84 : 1.0;
                if (p.y < .11) c *= .79;
                if (p.x > .14 && p.x < .23 && p.y > .24 && p.y < .84)
                    c = lerp(c, half3(.69,.83,.77), .09);
                if (p.y > 1 - lip && _Surface > .5)
                    c = lerp(c, half3(1,.86,.56), p.x < .43 ? .37 : .23);
                return half4(c,1);
            }
            ENDHLSL
        }
    }
}
