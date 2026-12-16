Shader "Driftlight/Caldera"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Varyings { float4 positionCS : SV_POSITION; float2 xz : TEXCOORD0; half fog : TEXCOORD1; };
            Varyings Vert(float4 positionOS : POSITION)
            {
                Varyings o;
                o.xz = TransformObjectToWorld(positionOS.xyz).xz;
                o.positionCS = TransformObjectToHClip(positionOS.xyz);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }
            float hash(float2 p)
            {
                float3 a = frac(p.xyx * float3(.1031,.1030,.0973));
                a += dot(a, a.yzx + 33.33);
                return frac((a.x + a.y) * a.z);
            }
            float noise(float2 p)
            {
                float2 a = floor(p), t = smoothstep(0., 1., frac(p));
                return lerp(lerp(hash(a), hash(a+float2(1,0)), t.x),
                    lerp(hash(a+float2(0,1)), hash(a+1.), t.x), t.y);
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.xz * .31;
                float time = _Time.y * .1;
                float n = noise(p + noise(p * 1.7 - time) * .65 + time);
                float fissure = 1. - smoothstep(.01, .19, abs(n-.48));
                float heat = fissure * (.5 + noise(p*4.+time)) + .16 * noise(p*.5);
                half3 lava = half3(.13,.013,.015) + half3(2.7,.34,.018) * heat * heat;
                return half4(MixFog(lava, i.fog), 1);
            }
            ENDHLSL
        }
    }
}
