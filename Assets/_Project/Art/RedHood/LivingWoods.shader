Shader "DongHwa/Living Woods"
{
    Properties
    {
        [PerRendererData] _MainTex ("Forest", 2D) = "white" {}
        _Banks ("Ridges", 2D) = "white" {}
        _Sight ("Visibility", 2D) = "black" {}
        _Mask ("Crown, trail, overgrowth, pond", 2D) = "black" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_Mask); SAMPLER(sampler_Mask);
            TEXTURE2D(_Banks); SAMPLER(sampler_Banks);
            TEXTURE2D(_Sight); SAMPLER(sampler_Sight);
            float4 _Cones[6];
            float _Heat[6], _Hunt;
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            V vert(float3 p:POSITION, float2 uv:TEXCOORD0)
            {
                V o;
                o.pos=TransformObjectToHClip(p);
                o.uv=uv;
                return o;
            }
            float grain(float2 p)
            {
                float3 q=frac(p.xyx * .1031);
                q+=dot(q,q.yzx+33.33);
                return frac((q.x+q.y)*q.z);
            }
            half4 frag(V i):SV_Target
            {
                float2 size=float2(2960,1665);
                float2 p=floor(i.uv*size);
                float2 uv=(p+.5)/size;
                float4 m=SAMPLE_TEXTURE2D(_Mask,sampler_Mask,uv);
                float t=floor(_Time.y*6)/6;
                float ripple=sin(p.y*.65+p.x*.067+t*1.2)+sin(p.y*.29-t);
                // Fixed trunks, soil and crowns. Only water shifts at the texel level.
                float2 wind=float2(m.a*ripple*.65,0);
                float3 col=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv+round(wind)/size).rgb;

                // Uneven leaf litter softens the worn track and breaks up the side trails.
                float fleck=grain(p)*.28+grain(floor(p/4))*.32+grain(floor(p/11))*.4;
                float3 moss=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv+float2(42,39)/size).rgb;
                float soil=smoothstep(.012,.06,col.b)*smoothstep(.08,.22,col.r);
                col=lerp(col,moss,smoothstep(.17,.62,m.b*fleck)*soil*.84);
                float field=smoothstep(.24,.44,col.g/max(col.r,.002))*(1-smoothstep(.006,.027,col.b));
                field*=1-smoothstep(.14,.36,col.r);
                float trail=smoothstep(.25,.88,m.g*(.15+fleck)) * field;
                trail*=.81+.19*sin(p.x*.044+p.y*.027+sin(p.x*.021));
                col=lerp(col,col*float3(1.36,.91,.82)+float3(.089,.022,.009),trail);
                float4 bank=SAMPLE_TEXTURE2D(_Banks,sampler_Banks,uv);
                float outside=1-smoothstep(.06,.46,bank.r);
                // Violet shadows, muted ember canopy and a pool of lamplight around the cabin.
                float2 world=(uv-.5)*float2(80,45);
                float lantern=1-smoothstep(.45,5,length(world-float2(25.4,10.4)));
                float sunset=saturate(.5+.5*sin(.009*p.x-.006*p.y));
                float3 dusk=col*float3(.48,.32,.43)+float3(.018,.013,.049);
                dusk+=col.r*float3(.027,.039,.068);
                dusk+=float3(.03,.009,.006)*sunset;
                dusk*=1+.03*m.r*sin(t*.84+p.x*.028+p.y*.009);
                dusk+=m.a*smoothstep(1.51,1.96,ripple)*float3(.16,.17,.24);
                float roof=1-smoothstep(4,6,length((world-float2(25.6,13.8))*float2(1,.84)));
                float3 grove=dusk*float3(.34,.41,.64);
                col=lerp(dusk,grove,outside*(1-roof));
                // Interpolate within one rock only. At atlas seams use the nearest UV.
                float4 texel=LOAD_TEXTURE2D(_Banks,int2(uv*float2(1184,666)));
                if(abs(bank.g-texel.g)>.005 || any(abs(bank.ba-texel.ba)>.07)) bank=texel;
                float2 local=bank.ba*2-1;
                float2 basePixel=bank.g<.43 ? float2(1060,845)+local*float2(63,37)
                    : bank.g<.75 ? float2(2119,1257)+local*float2(48,44)
                    : float2(744,1322)+local*float2(43,35);
                float3 stone=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,float2(basePixel.x,1665-basePixel.y)/size).rgb;
                float cover=1-smoothstep(.19,.59,m.r);
                float solid=step(.18,bank.g)*(1-smoothstep(.77,1.05,dot(local,local)+.15*(fleck-.5)));
                col*=1-.48*cover*step(.04,bank.g)*(1-solid);
                col=lerp(col,stone*float3(.45,.35,.5)+float3(.008,.009,.029),solid*cover);
                col=lerp(col,dusk*1.46+float3(.18,.055,.008),lantern);
                if(_Hunt<.5)
                {
                    [unroll] for(int k=0;k<6;k++)
                    {
                        float2 d=world-_Cones[k].xy;
                        float r=length(d);
                        float y=d.y/max(.001,r);
                        float v=saturate(.5+y/(2*.61566));
                        float reach=SAMPLE_TEXTURE2D_LOD(_Sight,sampler_Sight,float2((v*52+.5)/53,(k+.5)/6),0).r*_Cones[k].w;
                        if(d.x*_Cones[k].z>0 && abs(y)<.61566 && r<reach)
                        {
                            float heat=_Heat[k];
                            float3 tint=lerp(float3(.98,.49,.12),float3(1,.04,.016),saturate(heat*1.6));
                            float border=step(min(reach-r,(.61566-abs(y))*r),.039);
                            col+=tint*(.085+.09*(1-r/5.4)+border*.28+heat*.09);
                        }
                    }
                }
                return half4(col,1);
            }
            ENDHLSL
        }
    }
}
