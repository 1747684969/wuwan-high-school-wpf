Shader "Wuwan/September Toon"
{
    Properties
    {
        [MainColor] _BaseColor("Pigment", Color) = (1,1,1,1)
        [MainTexture] _BaseMap("Albedo", 2D) = "white" {}
        [HDR] _EmissionColor("Window or lamp light", Color) = (0,0,0,1)
        _ShadeEdge("Diffuse threshold", Range(-0.25,0.6)) = 0.12
        _Feather("Shade transition", Range(0.01,0.35)) = 0.13
        _Rim("Sunlit edges", Range(0,0.35)) = 0.09
        _Window("Glazing", Range(0,1)) = 0
        _Finish("Finish (SchoolSurfaces)", Float) = 0
        _TileMetres("Paving repeat in metres", Range(0.5,8)) = 2.4
        [NoScaleOffset] _DeskNormal("Desk tangent normal", 2D) = "bump" {}
        [NoScaleOffset] _DeskRoughness("Desk roughness", 2D) = "white" {}
        [NoScaleOffset] _DeskMetallic("Desk metal", 2D) = "black" {}
        [NoScaleOffset] _PavingColor("Concrete pigment", 2D) = "white" {}
        [NoScaleOffset] _PavingNormal("Concrete tangent normal", 2D) = "bump" {}
        [NoScaleOffset] _PavingRoughness("Concrete roughness", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor, _BaseMap_ST, _EmissionColor;
            float _ShadeEdge, _Feather, _Rim, _Window, _Finish, _TileMetres;
        CBUFFER_END
        struct Attributes
        {
            float3 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float4 tangentOS : TANGENT;
            float2 uv : TEXCOORD0;
        };
        ENDHLSL

        Pass
        {
            Name "Campus"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex CampusVertex
            #pragma fragment CampusFragment
            #pragma shader_feature_local_fragment _EMISSION
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_DeskNormal); SAMPLER(sampler_DeskNormal);
            TEXTURE2D(_DeskRoughness); SAMPLER(sampler_DeskRoughness);
            TEXTURE2D(_DeskMetallic); SAMPLER(sampler_DeskMetallic);
            TEXTURE2D(_PavingColor); SAMPLER(sampler_PavingColor);
            TEXTURE2D(_PavingNormal); SAMPLER(sampler_PavingNormal);
            TEXTURE2D(_PavingRoughness); SAMPLER(sampler_PavingRoughness);

            // Art-directed linear ambient values independent of how often probes are updated.
            float4 _WuwanSkyFill, _WuwanGroundFill;
            float _WuwanRain;
            TEXTURE2D(_WuwanContact); SAMPLER(sampler_WuwanContact);
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half4 tangentWS : TEXCOORD3;
            };
            Varyings CampusVertex(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.tangentWS = half4(TransformObjectToWorldDir(v.tangentOS.xyz,false),v.tangentOS.w*GetOddNegativeScale());
                return o;
            }

            half3 LampFill(float3 pos, float4 clipPosition, half3 n)
            {
                half3 fill = 0;
                #if defined(_ADDITIONAL_LIGHTS) || USE_FORWARD_PLUS
                    // URP's clustered iterator uses these exact fields. Only the sun is directional.
                    InputData inputData = (InputData)0;
                    inputData.positionWS = pos;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(clipPosition);
                    uint count = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(count)
                        Light lamp = GetAdditionalLight(lightIndex,pos);
                        half wrap = saturate(dot(n,lamp.direction) * 0.78h + 0.22h);
                        fill += lamp.color * lamp.distanceAttenuation * wrap;
                    LIGHT_LOOP_END
                #endif
                // Compress only the brightest cores of lamps, preserving wall and desk colours.
                return fill / (1.0h + 0.83h * fill);
            }
            // Keep the grain attached to the boards. Fade it before subpixel stripes alias.
            half Grain(float2 p)
            {
                float ripple = 0.48*sin(p.x*2.4+p.y*4.1)+0.18*sin(p.x*6.8-p.y*3.7);
                float phase = p.y*105+ripple*2.5+0.45*sin(p.y*15);
                float footprint = fwidth(phase);
                half annual = sin(phase)*(1-smoothstep(1.2,3.0,footprint));
                half fine = sin(phase*2.73+ripple)*(1-smoothstep(0.4,1.1,footprint));
                return 1.0h + 0.052h*annual + 0.035h*fine + 0.038h*ripple;
            }
            half4 CampusFragment(Varyings i) : SV_Target
            {
                float3 pos = i.positionWS;
                half3 n = NormalizeNormalPerPixel(i.normalWS);
                half3 view = GetWorldSpaceNormalizeViewDir(pos);
                half3 pigment = _BaseColor.rgb;
                half wet = 0, glint = 0;
                // One dominant-axis projection for the planar campus geometry. Wall faces
                // need their own UV axes or the paving collapses into vertical stripes.
                bool horizontal = abs(n.y)>0.7h;
                bool acrossX = abs(n.z)>abs(n.x);
                float2 plane = horizontal ? pos.xz : float2(acrossX ? pos.x : pos.z,pos.y);
                if (_Finish > 0.5 && _Finish < 3.5)
                {
                    bool plaster = _Finish == 2;
                    bool court = _Finish == 3;
                    float2 uv = plane / _TileMetres;
                    half3 slate = SAMPLE_TEXTURE2D(_PavingColor,sampler_PavingColor,uv).rgb;
                    half2 bump = SAMPLE_TEXTURE2D(_PavingNormal,sampler_PavingNormal,uv).xy * 2 - 1;
                    half rough = SAMPLE_TEXTURE2D(_PavingRoughness,sampler_PavingRoughness,uv).r;
                    half3 slope = horizontal ? half3(bump.x,0,bump.y) :
                        (acrossX ? half3(bump.x,bump.y,0) : half3(0,bump.y,bump.x));
                    half strength = plaster ? 0.48h : court ? 0.57h : 0.86h;
                    n = normalize(n + slope * strength * 0.56h);
                    wet = plaster ? 0 : _WuwanRain * saturate(1.26h - rough);
                    // Preserve the palette's mean value after sRGB decoding of Concrete049.
                    pigment *= (1.0h + strength*(slate-half3(0.226h,0.184h,0.144h))) * (1.0h - 0.23h*wet);
                    glint = (0.085h+wet*0.47h)*(1.0h-rough);
                }
                else if (_Finish == 4)
                {
                    pigment *= Grain(plane);
                    glint = 0.075h;
                }
                else if (_Finish == 5)
                {
                    half3 wood = SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
                    half3 detail = SAMPLE_TEXTURE2D(_DeskNormal,sampler_DeskNormal,i.uv).xyz * 2 - 1;
                    half rough = SAMPLE_TEXTURE2D(_DeskRoughness,sampler_DeskRoughness,i.uv).r;
                    half metal = SAMPLE_TEXTURE2D(_DeskMetallic,sampler_DeskMetallic,i.uv).r;
                    half3 t = SafeNormalize(i.tangentWS.xyz - n*dot(i.tangentWS.xyz,n));
                    half3 b = cross(n,t)*i.tangentWS.w;
                    n = normalize(n + 0.67h*(t*detail.x+b*detail.y));
                    pigment *= wood*half3(1.16h,1.14h,1.11h);
                    glint = saturate(1.0h-rough)*(0.11h+0.36h*metal);
                }
                else if (_Finish == 6)
                {
                    float2 q = plane*float2(9,6) + pos.y*0.67;
                    // A low-frequency brush pattern in world space, stable during motion.
                    pigment *= 0.97h+0.065h*sin(q.x+sin(q.y))*cos(q.y*1.23);
                }
                else if (_Finish == 7) glint=0.21h;
                else if (_Finish == 8) glint=0.32h;
                else if (_Finish == 10) glint=0.12h;
                Light sun = GetMainLight(TransformWorldToShadowCoord(pos), pos, half4(1,1,1,1));
                half incidence = dot(n,sun.direction);
                half band = smoothstep(_ShadeEdge-_Feather,_ShadeEdge+_Feather,incidence);
                half high = smoothstep(0.58h,0.86h,incidence);
                half3 key = sun.color * sun.distanceAttenuation * sun.shadowAttenuation;
                half3 baseLight = lerp(_WuwanGroundFill.rgb,_WuwanSkyFill.rgb,saturate(n.y*0.55h+0.58h));
                half3 illumination = baseLight + LampFill(pos,i.positionCS,n);
                illumination += key * (0.47h*band + 0.15h*high + 0.14h*saturate(incidence));
                half grazing = 1.0h - saturate(dot(n,view));
                half edge = smoothstep(0.52h,0.94h,grazing);
                if (_Finish == 6) // translucent leaf edges
                    illumination += sun.color*saturate(-incidence+0.12h)*half3(.18h,.135h,.035h);
                else if (_Finish == 9) // skin keeps a warm terminator
                    illumination += baseLight*half3(.26h,.145h,.108h);
                else if (_Finish == 11)
                    illumination *= .88h+.12h*smoothstep(.08h,.38h,n.y);
                half3 color = pigment * illumination;
                if (_Finish == 10)
                    color += half3(.030h,.022h,.037h)*smoothstep(.77h,.98h,1-abs(n.y-.31h)*1.9h)
                             * (_WuwanSkyFill.b+0.18h);
                if (pos.y<.16 && n.y>.60h && all(abs(pos.xz)<31))
                {
                    half ao = SAMPLE_TEXTURE2D_LOD(_WuwanContact,sampler_WuwanContact,pos.xz/64+.5,0).r;
                    color *= 1-half3(.53h,.48h,.40h)*ao*(1-smoothstep(.06,.16,pos.y));
                }
                if(glint>0)
                {
                    half shine = saturate(dot(n,SafeNormalize(view+sun.direction)));
                    color += glint*(key*pow(shine,32.0h) + _WuwanSkyFill.rgb*edge*0.39h);
                }
                color += key * (_Rim * edge * saturate(incidence + 0.28h));
                color = lerp(color, _WuwanSkyFill.rgb * half3(0.89,1.12,1.27), wet*(0.10h+0.47h*edge));
                #if defined(_EMISSION)
                    half outputScale = 1;
                    if (_Window > 0.5)
                    {
                        float axis = abs(n.z)>0.5h ? pos.x : pos.z;
                        // Keep reflections aligned to the glass, never to the viewport.
                        float streak = frac((axis + pos.y*0.62)*0.53);
                        half stripe = smoothstep(0.61,0.67,streak) * (1-smoothstep(0.78,0.83,streak));
                        half reflection = saturate(.5h+.40h*reflect(-view,n).y+.19h*sin(axis*1.3+pos.y*.48));
                        color += _WuwanSkyFill.rgb * (.21h*stripe+.21h*edge+.22h*reflection);
                        float2 pane = floor(float2(axis/1.9+0.5,pos.y/3.5+0.14));
                        outputScale = 0.18h + 0.82h * smoothstep(0.19,0.58,frac(dot(pane,float2(0.371,0.614))+0.7));
                    }
                    color += outputScale * _EmissionColor.rgb;
                #endif
                half3 bright = max(0,color-.78h);
                color = min(color,.78h)+bright*.22h/(bright+.22h);
                half fog = InitializeInputDataFog(float4(pos,1),0);
                return half4(MixFog(color,fog),1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex SunShadow
            #pragma fragment DepthFragment
            float3 _LightDirection;
            float4 SunShadow(Attributes v) : SV_POSITION
            {
                float3 p = TransformObjectToWorld(v.positionOS);
                float3 n = TransformObjectToWorldNormal(v.normalOS);
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(p,n,_LightDirection)));
            }
            half4 DepthFragment() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex DepthVertex
            #pragma fragment DepthFragment
            float4 DepthVertex(Attributes v) : SV_POSITION { return TransformObjectToHClip(v.positionOS); }
            half DepthFragment(float4 positionCS : SV_POSITION) : SV_Target { return positionCS.z; }
            ENDHLSL
        }
    }
    FallBack Off
}
