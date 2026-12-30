Shader "HSR/Card"
{
    Properties
    {
        _CardTex ("Card Art", 2D) = "white" {}
        _Aspect ("Width / Height", Float) = 0.666667
        _LightPosWS ("Virtual Light (World XYZ)", Vector) = (-1.35, 1.65, -2.3, 1)
        _Gloss ("Glass Reflection", Range(0,1)) = 0.17
        [Header(Recessed Art)]
        _Parallax ("Inset Depth", Range(0,0.08)) = 0.028
        _YawRatio ("Inner Yaw Ratio", Range(0,1)) = 0.5
        _Fit ("Art Fit At Tilt", Range(0,1)) = 0.65
        _Shadow ("Inset Shadow", Range(0,1)) = 0.72
        [Header(Diagonal Reflection)]
        _BandAngle ("Angle From Vertical", Range(-80,80)) = 32
        _BandWidth ("Width", Range(0.005,0.18)) = 0.055
        _BandStrength ("Strength", Range(0,1)) = 0.19
        _BandTravel ("Travel", Range(0,2)) = 0.82
        _BandOffset ("Offset", Range(-0.7,0.7)) = -0.13
        [Header(Frame)]
        _BorderColor ("Accent", Color) = (0.95,0.35,0.2,1)
        _BorderGlow ("Edge Glow", Color) = (1.52,0.56,0.32,1)
        _InnerLineColor ("Inlay", Color) = (1,0.685,0.52,1)
        _ShineColor ("Reflection Tint", Color) = (1,0.62,0.44,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_CardTex);
            SAMPLER(sampler_CardTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _LightPosWS, _BorderColor, _BorderGlow, _InnerLineColor, _ShineColor;
                float _Aspect, _Gloss, _Parallax, _YawRatio, _Shadow, _Fit;
                float _BandAngle, _BandWidth, _BandStrength, _BandTravel, _BandOffset;
            CBUFFER_END

            struct Varyings
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normalOS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float depth : TEXCOORD3;
            };

            Varyings vert(float3 pos : POSITION, float3 normal : NORMAL, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.world = TransformObjectToWorld(pos);
                o.pos = TransformWorldToHClip(o.world);
                o.normalOS = normal;
                o.uv = uv;
                o.depth = pos.z;
                return o;
            }

            float stroke(float d, float width)
            {
                float aa = max(fwidth(d), 0.0001);
                return 1 - smoothstep(width - aa * 0.5, width + aa * 0.5, abs(d));
            }

            float jewel(float2 p, float size)
            {
                p = abs(p) / size;
                return stroke(max(0, sqrt(p.x) + sqrt(p.y * 0.64) - 1), 0.035);
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 V = GetWorldSpaceNormalizeViewDir(i.world);
                float3 L = SafeNormalize(_LightPosWS.xyz - i.world);
                float3 H = SafeNormalize(V + L);
                float3 N = TransformObjectToWorldNormal(i.normalOS);
                float lit = saturate(dot(N,L));
                float3 gold = lerp(float3(1,0.72,0.36), _InnerLineColor.rgb, 0.32);
                float3 metal = gold * (0.24 + lit * 0.85 + 2 * pow(saturate(dot(N,H)), 36));
                if (abs(i.normalOS.z) < 0.5)
                {
                    float rail = smoothstep(0.007,0.012,abs(i.depth));
                    return half4(metal * (0.22 + rail) + _BorderGlow.rgb * stroke(i.depth,0.0015),1);
                }

                float2 p = (i.uv - 0.5) * float2(_Aspect,1);
                float2 q = abs(p) - float2(_Aspect,1) * 0.5 + 0.026;
                float edge = 0.026 - length(max(q,0)) - min(max(q.x,q.y),0);
                bool back = i.normalOS.z > 0;
                // Camera axis in card space. Undo pitch before counter-rotating around camera up.
                float3 eye = TransformWorldToObjectDir(GetWorldToViewMatrix()[2].xyz);
                float pitch = atan2(-eye.y, max(0.0001,-eye.z));
                float yaw = asin(clamp(eye.x,-1,1));
                float delta = back ? 0 : yaw * (_YawRatio - 1);
                float3 axis = float3(0,cos(pitch),-sin(pitch));
                float3 zAxis = float3(0,sin(pitch),cos(pitch));
                float3 right = float3(cos(delta),0,0) - zAxis * sin(delta);
                float3 normal = float3(sin(delta),0,0) + zAxis * cos(delta);
                float3 up = axis * cos(pitch) + normal * sin(pitch);
                normal = normal * cos(pitch) - axis * sin(pitch);

                // Intersect the camera ray through the frame with the virtual print behind it.
                float3 ray = -TransformWorldToObjectDir(V);
                float3 origin = float3(p,-_Parallax);
                float3 hit = origin - ray * (dot(origin,normal) / max(0.08,dot(ray,normal)));
                float2 inner = float2(dot(hit,right),dot(hit,up));
                float fit = cos(yaw * _YawRatio) / max(0.17,cos(yaw));
                float2 printPos = inner * 1.12 * lerp(1.0,fit,_Fit);
                float excess = max(abs(printPos.x) - 0.38, 0);
                printPos.x = sign(printPos.x) * (min(abs(printPos.x),0.38) + excess / (1 + 9 * excess));
                // Ease the empty top and bottom margins into the square texture.
                float margin = max(abs(printPos.y) - 0.36, 0);
                printPos.y = sign(printPos.y) * (min(abs(printPos.y),0.36) + margin / (1 + 7.5 * margin));
                float2 artUV = 0.5 + printPos;
                float3 art = SAMPLE_TEXTURE2D(_CardTex,sampler_CardTex,artUV).rgb;
                float3 ink = float3(0.008,0.014,0.036) + _BorderColor.rgb * 0.019;
                float3 col = back ? ink : art * (0.68 + 0.25 * lit);
                col = lerp(col, ink, smoothstep(0.275,0.49,length(p)) * 0.84);
                col *= 0.45 + 0.55 * smoothstep(0.012,0.075,edge);

                // Recessed orbital engraving and raised four-point inlays.
                float2 orbit = back ? p : inner;
                float r = length(orbit);
                float rings = stroke(r-0.381,0.00075) + stroke(r-0.392,0.00045);
                float2 arc = float2(orbit.x, abs(orbit.y)-0.633);
                rings += stroke(length(arc)-0.259,0.0007);
                float2 gem = float2(p.x,abs(p.y)-0.383);
                float decor = jewel(gem,0.025) + jewel(float2(abs(gem.x)-0.059,gem.y),0.006);
                decor += stroke(dot(abs(gem),float2(1,0.78))-0.036,0.001);
                if (back)
                {
                    rings += stroke(r-0.205,0.0015) + stroke(r-0.18,0.0007);
                    decor += jewel(p,0.145) + stroke(dot(abs(p),float2(1,0.78))-0.164,0.0015);
                }
                col += gold * (rings * 0.37 + decor * 1.28);
                if (!back)
                {
                    // The lip occludes the print. Its shadow widens opposite the fixed key light.
                    float2 lightXY = TransformWorldToObjectDir(L).xy;
                    float2 wall = float2(_Aspect,1)*0.5 - abs(p) - 0.014;
                    float2 shade = wall - max(0,sign(p)*lightXY) * _Parallax;
                    col *= 1 - _Shadow * (1 - smoothstep(0,0.045,min(shade.x,shade.y)));

                    // Glass stays on the outer frame. Tilt moves a broad band and a thin glint.
                    float a = radians(_BandAngle);
                    float2 dir = float2(cos(a),-sin(a));
                    float u = (dot(p - eye.xy * _BandTravel,dir) - _BandOffset) / _BandWidth;
                    float band = exp2(-u*u*1.6) + 0.42 * exp2(-65*(u-1.37)*(u-1.37));
                    col += lerp(float3(1,1,1),_ShineColor.rgb,0.22) * band * _BandStrength * (1 - 0.55 * saturate(col)) * smoothstep(0.014,0.025,edge);
                }
                float3 h = TransformWorldToObjectDir(H);
                float fresnel = pow(1-saturate(dot(N,V)),3);
                float stripe = dot(h.xy,float2(0.86,0.51));
                float gloss = exp2(-95 * stripe * stripe) * 0.37 + pow(saturate(dot(N,H)),64);
                float3 foil = 0.56 + 0.44*cos(14*stripe + 8*p.y + float3(0,2,4));
                col += _Gloss * (gloss * lerp(_ShineColor.rgb,foil,0.42) + fresnel * foil * 0.46);

                // Dark enamel channel between a chamfer and a fine gold wire.
                float2 outward = sign(p) * SafeNormalize(float3(max(q,0),0.00001)).xy;
                float3 bevel = TransformObjectToWorldNormal(float3(outward * 0.55,i.normalOS.z));
                float glint = pow(saturate(dot(bevel,H)),28);
                float3 frame = ink + metal * 0.055;
                frame += (metal + _BorderGlow.rgb * glint) * (1-smoothstep(0.004,0.006,edge));
                frame += gold * stroke(edge-0.011,0.001) * (0.8 + 1.7*glint);
                col = lerp(frame,col,smoothstep(0.013,0.015,edge));
                col += gold * stroke(edge-0.024,0.0007) * 0.68;
                float2 corner = abs(p) - float2(_Aspect*0.5-0.047,0.453);
                col += gold * (jewel(corner,0.013) + stroke(dot(corner,float2(1,1))+0.024,0.001)
                       * (1-smoothstep(0.052,0.061,length(corner))));
                return half4(col,1);
            }
            ENDHLSL
        }
    }
}


