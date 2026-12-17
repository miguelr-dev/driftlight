Shader "Driftlight/Orbit"
{
    Properties { _World ("World", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float _World;
            struct Output { float4 pos:SV_POSITION; float3 obj:TEXCOORD0; float3 normal:TEXCOORD1; float3 view:TEXCOORD2; };
            Output Vert(float4 position:POSITION, float3 normal:NORMAL)
            {
                Output o;
                o.pos=TransformObjectToHClip(position.xyz);
                o.obj=position.xyz;
                o.normal=TransformObjectToWorldNormal(normal);
                o.view=GetWorldSpaceViewDir(TransformObjectToWorld(position.xyz));
                return o;
            }
            float h(float3 p)
            {
                p=frac(p*.1031);
                p+=dot(p,p.yzx+33.33);
                return frac((p.x+p.y)*p.z);
            }
            float noise(float3 p)
            {
                float3 i=floor(p), f=frac(p);
                f=f*f*(3-2*f);
                float3 e=float3(1,0,0);
                return lerp(lerp(lerp(h(i),h(i+e),f.x),lerp(h(i+e.yxz),h(i+e.xxy),f.x),f.y),
                            lerp(lerp(h(i+e.yyx),h(i+e.xyx),f.x),lerp(h(i+e.yxx),h(i+1),f.x),f.y),f.z);
            }
            float terrain(float3 p)
            {
                float m=0, a=.52;
                [unroll] for(int i=0;i<5;i++){ m+=a*noise(p); p=p.yzx*2.13+7.1; a*=.51; }
                return m;
            }
            half4 Frag(Output i):SV_Target
            {
                if(_World>3.5)
                {
                    float r=length(i.obj.xy)*2;
                    clip(min(r-.52,1-r));
                    clip(abs(r-.76)-.024);
                    clip(abs(r-.9)-.006);
                    float dust=.25+.35*noise(float3(r*40,0,0))+.14*sin(r*510)+.1*cos(r*350);
                    return half4(float3(.33,.56,.85)*dust*(1-smoothstep(.91,1,r)),1);
                }
                float3 dir=normalize(i.obj);
                float3 n=normalize(i.normal);
                float day=smoothstep(-.35,.95,dot(n,normalize(float3(-.9,.53,-.28))));
                float edge=pow(saturate(1-dot(n,normalize(i.view))),2.6);
                float t=terrain(dir*5.5);
                float cloud=terrain(dir*11+t*2);
                float3 surface,air,glow=0;
                if(_World<.5)
                {
                    surface=lerp(float3(.008,.07,.19),float3(.08,.34,.18),smoothstep(.48,.52,t));
                    surface=lerp(surface,float3(.68,.86,.97),smoothstep(.51,.7,cloud));
                    air=float3(.13,.75,1.4);
                }
                else if(_World<1.5)
                {
                    float ice=smoothstep(.3,.7,abs(dir.y)+t*.6);
                    surface=lerp(float3(.016,.16,.33),float3(.49,.86,.99),ice)*(.4+cloud);
                    glow=float3(.07,.48,.86)*pow(saturate(1-abs(cloud-.51)*20),3);
                    air=float3(.32,1,1.35);
                }
                else if(_World<2.5)
                {
                    surface=float3(.26,.064,.035)*(.25+cloud);
                    float fissure=1-smoothstep(.004,.042,abs(t-.48));
                    glow=float3(2.6,.34,.017)*(fissure+.08)*smoothstep(.3,.68,cloud);
                    air=float3(1.8,.27,.025);
                }
                else
                {
                    float y=dir.y+.085*(cloud-.5)+.028*sin(dir.x*9+_Time.y*.15);
                    float bands=sin(y*46+sin(y*13)*3)*.5+.5;
                    surface=lerp(float3(.09,.026,.21),float3(.72,.34,.84),bands)*(.15+t);
                    glow=float3(.22,.09,.66)*smoothstep(.45,.82,cloud);
                    air=float3(1.04,.35,1.74);
                }
                return half4(surface*(.045+day)+glow+edge*air*(.18+day),1);
            }
            ENDHLSL
        }
    }
}
