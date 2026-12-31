Shader "Wuwan/September Sky"
{
    Properties
    {
        _Top("Zenith",Color)=(0.12,0.42,0.85,1)
        _Horizon("Horizon",Color)=(0.95,0.94,0.88,1)
        _SunDir("Sun direction",Vector)=(0,1,0,0)
        _Glow("Sun intensity",Float)=1
        _Weather("Day, clouds, sunset, time",Vector)=(1,0,0,0.32)
        _CloudScale("Clouds per horizon",Range(1,6))=2.35
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Top, _Horizon, _SunDir, _Weather;
            float _Glow, _CloudScale;
            CBUFFER_END
            struct Varyings { float4 position : SV_POSITION; float3 dir : TEXCOORD0; };
            Varyings vert(float3 vertex : POSITION)
            {
                Varyings o;
                o.position=TransformObjectToHClip(vertex);
                o.dir=vertex;
                return o;
            }
            float cloudSeed(float2 v)
            {
                float3 p=frac(v.xyx*float3(0.1031,0.11369,0.13787));
                p+=dot(p,p.yzx+19.19);
                return frac((p.x+p.y)*p.z);
            }
            float cloudNoise(float2 p)
            {
                float2 cell=floor(p),t=frac(p);
                t=t*t*(3-2*t);
                float row0=lerp(cloudSeed(cell),cloudSeed(cell+float2(1,0)),t.x);
                float row1=lerp(cloudSeed(cell+float2(0,1)),cloudSeed(cell+float2(1,1)),t.x);
                return lerp(row0,row1,t.y);
            }
            half4 frag(Varyings i) : SV_Target
            {
                float3 ray=normalize(i.dir);
                float3 color=lerp(_Horizon.rgb,_Top.rgb,sqrt(saturate(ray.y * 1.33)));
                float d=saturate(dot(ray,_SunDir.xyz));
                float sun=smoothstep(.99962,.99983,d) + .24*pow(d,52.0);
                color+=_Glow*sun*float3(1,.83,.54);
                // Two-tone cloud banks. Project onto a dome, avoiding UV seams on cubemap faces.
                float2 p=ray.xz*(_CloudScale/max(.21,ray.y+.18));
                p+=float2(1.72+1.4*_Weather.w,2.8);
                float mass=.57*cloudNoise(p)+.30*cloudNoise(p*2.53+8.2)+.13*cloudNoise(p*6.3);
                float edge=.622-.30*_Weather.y;
                float mask=smoothstep(edge-.015,edge+.014,mass)*smoothstep(.005,.16,ray.y);
                float bright=smoothstep(edge+.08,edge+.12,mass+ray.y*.12);
                float3 cloud=lerp(float3(.67,.80,.94),float3(1,.97,.91),bright);
                cloud=lerp(cloud,float3(.98,.53,.31)+.23*bright,_Weather.z);
                cloud=lerp(cloud,float3(.30,.39,.52)+.20*bright,_Weather.y);
                cloud=lerp(float3(.036,.056,.139),cloud,_Weather.x);
                return half4(lerp(color,cloud,mask*.92),1);
            }
            ENDHLSL
        }
    }
}
