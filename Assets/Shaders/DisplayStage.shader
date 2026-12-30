Shader "HSR/DisplayStage"
{
    Properties
    {
        _Gold ("Champagne", Color) = (0.95,0.72,0.43,1)
        _Ice ("Halo", Color) = (0.34,0.78,1,1)
        _Power ("Halo Intensity", Range(0,3)) = 1.15
        _Sky ("Backdrop", Color) = (0.13,0.22,0.38,1)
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
                float4 _Gold, _Ice, _Sky;
                float _Power;
            CBUFFER_END
            struct Data { float4 pos:SV_POSITION; float3 p:TEXCOORD0; float2 uv:TEXCOORD1; };
            Data vert(float3 p:POSITION,float2 uv:TEXCOORD0)
            {
                Data o;
                o.pos=TransformObjectToHClip(p);
                o.p=p;
                o.uv=uv;
                return o;
            }
            float stroke(float d,float w)
            {
                float aa=max(fwidth(d),0.0001);
                return saturate(0.5+(w-abs(d))/aa);
            }
            float hash(float2 p)
            {
                float3 v=frac(p.xyx*float3(0.1031,0.1030,0.0973));
                v+=dot(v,v.yzx+33.33);
                return frac((v.x+v.y)*v.z);
            }
            float stars(float2 p)
            {
                float2 id=floor(p);
                float h=hash(id);
                float2 q=frac(p)-0.2-0.6*float2(hash(id+17),hash(id+3));
                return smoothstep(0.77,1,h)*exp2(-dot(q,q)*440)*(0.6+0.25*sin(60*h+_Time.y));
            }
            half4 frag(Data i):SV_Target
            {
                float3 gold=_Gold.rgb, ice=_Ice.rgb*_Power, sky=_Sky.rgb;
                float2 p=i.p.xz;
                float r=length(p);
                float a=atan2(p.x,-p.y);
                float v=i.uv.y;
                float id=i.uv.x;
                float3 c=0;
                if(id>5.5)
                {
                    float2 q=i.p.xy-float2(0,2.63);
                    float d=length(q);
                    c=sky*(0.13+0.9*exp2(-0.24*d*d)+0.21*exp2(-4*abs(d-2.04)));
                    c+=gold*(0.22*stroke(d-2.04,0.005)+0.1*stroke(d-2.10,0.003));
                    c+=(stars(q*3.3)*gold+stars(q*6.3)*ice*0.57)*smoothstep(0.8,1.6,d);
                    c=lerp(sky*0.15,c,smoothstep(0,1.6,i.p.y));
                }
                else if(id>4.5)
                {
                    float falloff=exp2(-3.8*max(0,r-0.79));
                    c=sky*(0.15+0.36*exp2(-r*r*0.56));
                    c+=ice*falloff*(0.17+0.18*exp2(-9*abs(p.x)));
                    c+=gold*0.078*exp2(-9*abs(r-0.87));
                }
                else
                {
                    float spec=pow(saturate(cos(a+0.52)),36)+0.68*pow(saturate(cos(a-0.88)),55);
                    float3 metal=gold*(0.31+0.13*cos(5*a)+spec)+0.24*spec;
                    float3 enamel=sky*(0.42+0.43*spec+0.08*cos(5*a));
                    if(id<0.5)
                    {
                        float tick=abs(frac(a*15.27887+0.5)-0.5);
                        float major=abs(frac(a*1.909859+0.5)-0.5);
                        float dial=stroke(tick,0.065)*stroke(r-0.672,0.017);
                        float diamond=stroke(major*0.36+abs(r-0.659)*0.45,0.014);
                        c=enamel+ice*(0.34*exp2(-r*r*8)+0.14*exp2(-45*abs(r-0.588)));
                        c+=gold*(dial*0.72+diamond+stroke(r-0.716,0.003)+stroke(r-0.621,0.002));
                        c+=ice*(stroke(r-0.584,0.006)+stroke(r-0.564,0.0018)*0.53);
                        c+=ice*0.24*exp2(-28*abs(r-0.37));
                        c*=0.52+0.48*smoothstep(0.05,0.46,r);
                    }
                    else if(id<1.5) c=metal*(0.7+0.55*(1-v));
                    else if(id<2.5) c=enamel*(1-0.52*v);
                    else if(id<3.5) c=ice*(0.67+0.56*sin(3.14159*v));
                    else
                    {
                        float x=abs(frac(a*3.81972+0.5)-0.5);
                        float ornament=abs(v-0.5)+x*1.75;
                        c=enamel*(0.9-0.55*v)+metal*(stroke(ornament-0.32,0.041)+stroke(v-0.8,0.023));
                        c+=ice*stroke(ornament,0.106);
                    }
                }
                return half4(c,1);
            }
            ENDHLSL
        }
    }
}
