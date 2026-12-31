namespace HighSchoolSimulator.Windows
{
    internal sealed unsafe partial class SchoolGpu
    {
        // HLSL authored in display colour space for the common hex palette (BGRA8 UNORM).
        // The eye and the light both use a +Z-forward world; camera FOV is horizontal.
        const string ShaderCode=@"
cbuffer Campus : register(b0) {
    float4 eye;          // position and tangent of half horizontal FOV
    float4 side;         // camera right and aspect
    float4 up;
    float4 forward;
    float4 sun;          // direction towards the sun and shadow strength
    float4 light;        // daylight, gold, cloud, lamp
    float4 strength;     // sunlight, indoor flag, atlas resolution, shadow resolution
};
Texture2D<float> depthMap : register(t0);
Texture2D<float4> letters : register(t1);
Texture2D<float4> paving : register(t2);
Texture2D<float4> deskWood : register(t3);
Texture2D<float4> relief : register(t4);
Texture2D<float4> roughness : register(t5);
Texture2D<float> contact : register(t6);
SamplerState detailFilter : register(s0);
struct Input { float3 p:POSITION; float3 n:NORMAL; float4 tint:COLOR; float2 uv:TEXCOORD; };
struct Surface {
    float4 clip:SV_Position;
    float3 p:TEXCOORD0;
    float3 n:TEXCOORD1;
    float4 tint:COLOR;
    float2 uv:TEXCOORD2;
};
float3 lightProjection(float3 p) {
    float3 r=normalize(float3(sun.z,0,-sun.x));
    float3 u=cross(r,sun.xyz);
    return float3(dot(p,r)/42, dot(p,u)/42, .5-dot(p,sun.xyz)/128);
}
float4 LightVS(Input v):SV_Position {return float4(lightProjection(v.p),1);}
Surface SceneVS(Input v) {
    Surface o;
    float3 q=v.p-eye.xyz;
    float z=dot(q,forward.xyz);
    o.clip=float4(dot(q,side.xyz)/eye.w,dot(q,up.xyz)*side.w/eye.w,(z-.055)*(150.0/149.945),z);
    o.p=v.p;o.n=v.n;o.tint=v.tint;o.uv=v.uv;
    return o;
}
float3 horizon() {
    float3 d=lerp(float3(.94,.99,.97),float3(.80,.87,.90),light.z);
    return lerp(float3(.18,.26,.45),lerp(d,float3(1,.73,.53),light.y),light.x);
}
float shade(float3 p,float cosine) {
    if (sun.w<.005 || cosine<=0) return 0;
    float3 q=lightProjection(p);
    if(any(abs(q.xy)>.997))return 0;
    float2 uv=(q.xy*float2(.5,-.5)+.5)*strength.w;
    float bias=(.013+.045*(1-saturate(cosine)))/128;
    float v=0;
    [unroll]for(int i=-1;i<=1;i++) [unroll]for(int j=-1;j<=1;j++)
        v+=(depthMap.Load(int3(int2(uv)+int2(i,j),0))<q.z-bias?1:0);
    return v*(sun.w/9);
}
float cloud(float2 p);
// Finishes use the shared enum. Negative U leaves the sign atlas untouched.
float3 LocalLight(float3 delta,float3 n,float radius,float3 tint)
{
    float d2=max(dot(delta,delta),.02);
    float atten=saturate(1-d2/(radius*radius));
    return tint*atten*atten*saturate(dot(n,delta*rsqrt(d2))*.76+.24);
}
float4 ScenePS(Surface s):SV_Target {
    float3 n=normalize(s.n),base=s.tint.rgb;
    float3 view=eye.xyz-s.p;
    float3 v=normalize(view);
    bool flat=abs(n.y)>.7;
    bool front=abs(n.z)>abs(n.x);
    float2 detailUV=flat?s.p.xz:(front?s.p.xy:s.p.zy);
    int finish=s.uv.x< -2.5?5:(s.uv.x<0?(int)(s.uv.y+.5):0);
    float gloss=.02;
    float shine=20;
    if(finish==5) {
        detailUV=float2(-3-s.uv.x,1-s.uv.y);
        base=deskWood.Sample(detailFilter,detailUV).rgb*1.12;
        gloss=.105;
    } else if(finish>=1 && finish<=3) {
        float2 uv=detailUV/2.4;
        float3 grain=paving.Sample(detailFilter,uv).rgb;
        float2 bump=relief.Sample(detailFilter,uv).rg*2-1;
        float rough=roughness.Sample(detailFilter,uv).r;
        float amount=finish==1?.75:(finish==2?.42:.51);
        float3 slope=flat?float3(bump.x,0,bump.y):(front?float3(bump.xy,0):float3(0,bump.y,bump.x));
        n=normalize(n+slope*amount*.72);
        float value=dot(grain,float3(.28,.58,.14));
        base*=1+(value-.45)*amount;
        gloss=(1-rough)*(.10+.28*smoothstep(.50,.88,light.z)*(finish==1?1:0));
        shine=lerp(48,10,rough);
    } else if(finish==4) {
        float2 st=detailUV*float2(1.8,46);
        float grain=cloud(st+cloud(st*.13)*2.4);
        base*=1+(grain-.5)*.21*saturate(1-length(view)*.092);
        gloss=.075;
    } else if(finish==6) {
        base*=.91+.17*cloud(detailUV*3+s.p.y*.5);
    } else if(finish==7 || finish==8 || finish==10) {
        gloss=finish==8?.29:(finish==7?.19:.095);
        shine=finish==10?14:50;
    }
    float diffuse=dot(n,sun.xyz);
    float shadow=shade(s.p,diffuse);
    float band=smoothstep(-.12,.22,diffuse)*lerp(.54,1,saturate(diffuse));
    // Skylight on upward faces, warm bounce and a cooler terminator on side faces.
    float3 fill=lerp(float3(.29,.39,.59),float3(.67,.76,.87),light.x);
    fill=lerp(fill,float3(.68,.63,.61),strength.y);
    fill+=n.y*float3(.105,.096,.072);
    float3 key=lerp(float3(1,.91,.72),float3(1,.58,.29),light.y);
    float3 dir=key*strength.x*band*(1-shadow)*.38;
    float3 c=base*(fill*(1-float3(.17,.13,.07)*shadow)+dir);
    float edge=pow(saturate(1-abs(dot(n,v))),3);
    float3 halfDir=normalize(v+sun.xyz);
    float spec=pow(saturate(dot(n,halfDir)),shine);
    c+=key*gloss*spec*strength.x*band*(1-shadow);
    c+=.036*edge*(.22+.78*light.x)*key;
    if(finish==6)c+=base*float3(.18,.13,.045)*light.x*saturate(-diffuse+.2);
    if(finish==8) {
        float axis=front?s.p.x:s.p.z;
        float reflected=saturate(.48+.4*reflect(-v,n).y+.19*sin(axis*1.3+s.p.y*.48));
        float streak=frac((axis+s.p.y*.62)*.53);
        float stripe=smoothstep(.6,.67,streak)*(1-smoothstep(.76,.84,streak));
        c=lerp(c,horizon()*float3(.63,.87,1),(.10+.22*edge+.25*reflected+.14*stripe)*light.x);
    }
    if(finish==9)c+=base*float3(.11,.062,.044)*(.35+.65*light.x);
    if(finish==10)c+=float3(.093,.073,.108)*smoothstep(.78,.98,1-abs(n.y-.31)*1.95)*light.x;
    if(finish==11)c*=.93+.09*smoothstep(.10,.37,n.y);
    float emissive=s.tint.a;
    if(emissive>.01) c=lerp(c,float3(1,.84,.49),emissive*(emissive>.8?.54+.46*light.w:light.w));
    if(strength.y>.5) {
        float3 ceiling=LocalLight(float3(0,3.22,0)-s.p,n,8,float3(.31,.295,.24));
        float3 lamp=LocalLight(float3(2.33,1.8,3.9)-s.p,n,3.1,float3(.58,.35,.12));
        c+=base*(ceiling+lamp);
        c+=gloss*float3(.66,.50,.28)*pow(saturate(dot(n,normalize(v+normalize(float3(0,3.22,0)-s.p)))),shine);
    } else {
        float3 room=LocalLight(float3(-3.7,3.52,15)-s.p,n,9,float3(.24,.23,.21))
                   +LocalLight(float3(3.7,3.52,15)-s.p,n,9,float3(.24,.23,.21));
        float3 stalls=LocalLight(float3(-18,3.1,5)-s.p,n,10,float3(.52,.37,.23));
        float3 shop=LocalLight(float3(0,2.7,-20.4)-s.p,n,9,float3(.42,.32,.20));
        float3 lampPos=float3(s.p.x<0?-7.25:7.25,3.64,clamp(round(s.p.z/7),-1,1)*7);
        float3 lamp=LocalLight(lampPos-s.p,n,8.5,float3(.60,.41,.19));
        c+=base*(room*(.49+light.w*1.51)+stalls*(.36+light.w)+light.w*(lamp+shop));
    }
    if(s.p.y<.16 && n.y>.6 && all(abs(s.p.xz)<31)) {
        float occlusion=contact.SampleLevel(detailFilter,s.p.xz/64+.5,0);
        c*=1-float3(.33,.29,.23)*occlusion*(1-smoothstep(.06,.16,s.p.y));
    }
    // Rain catches the sky on the exposed paving. World-space noise stays still
    // as the camera turns. Roofed rooms, desk tops, turf and the HUD stay dry.
    if(light.z>.60 && strength.y<.5 && s.p.y>=-.001 && s.p.y<.03 && n.y>.98 &&
       (s.p.z<-.56 || (abs(s.p.x)<8 && s.p.z<6.6) || (s.p.z<3.4 && s.p.x>-10))) {
        float2 st=s.p.xz*float2(.94,3.2);
        float pool=smoothstep(.29,.62,cloud(st*.51)*.74+cloud(st*2.2)*.26);
        float fresnel=pow(saturate(1-n.y*normalize(view).y),3);
        float wet=pool*smoothstep(.6,.88,light.z);
        c=lerp(c,c*float3(.74,.86,.92),wet*.72);
        c=lerp(c,horizon()*float3(.86,1,1),wet*(.19+.50*fresnel));
        c+=smoothstep(.79,.87,cloud(st*float2(2.2,8.0)))*wet*light.x*.14;
    }
    // Preserve colour in bright paint and overhead lights.
    float3 excess=max(0,c-.82);
    c=min(c,.82)+.18*excess/(.18+excess);
    if (s.uv.x>=0) {
        // Four neighbouring alpha taps prevent thin CJK strokes from shimmering.
        float2 p=clamp(s.uv-.5,0,strength.z-2);
        int2 at=int2(p);
        float2 sub=frac(p);
        float alpha=lerp(lerp(letters.Load(int3(at,0)).a,letters.Load(int3(at+int2(1,0),0)).a,sub.x),
                         lerp(letters.Load(int3(at+int2(0,1),0)).a,letters.Load(int3(at+int2(1,1),0)).a,sub.x),sub.y);
        c=lerp(c,float3(1,.995,.93),alpha);
    }
    float fog=smoothstep(lerp(22,10,light.z),lerp(85,50,light.z),length(view));
    c=lerp(c,horizon(),fog*(1-strength.y)*.85);
    return float4(saturate(c),1);
}
struct Sky { float4 clip:SV_Position; float3 ray:TEXCOORD; };
Sky SkyVS(uint id:SV_VertexID) {
    Sky o;
    float2 xy=float2(id==1?3:-1,id==2?-3:1);
    o.clip=float4(xy,.999999,1);
    o.ray=forward.xyz+eye.w*(side.xyz*xy.x+up.xyz*xy.y/side.w);
    return o;
}
float noise(float2 p) {
    float3 p3=frac(p.xyx*float3(.1031,.1030,.0973));
    p3+=dot(p3,p3.yzx+33.33);return frac((p3.x+p3.y)*p3.z);
}
float cloud(float2 p) {
    float2 f=frac(p);p=floor(p);f=f*f*(3-2*f);
    return lerp(lerp(noise(p),noise(p+float2(1,0)),f.x),
        lerp(noise(p+float2(0,1)),noise(p+1),f.x),f.y);
}
float4 SkyPS(Sky i):SV_Target {
    float3 ray=normalize(i.ray);
    float e=saturate(ray.y);
    float3 zenith=lerp(float3(.21,.63,.92),float3(.54,.63,.72),light.z);
    zenith=lerp(zenith,float3(.43,.51,.77),light.y);
    zenith=lerp(float3(.045,.079,.21),zenith,light.x);
    float3 c=lerp(horizon(),zenith,smoothstep(-.05,.63,e));
    float2 q=ray.xz/(.08+e)*1.7;
    float n=.62*cloud(q)+.26*cloud(q*2.8)+.12*cloud(q*7);
    float intensity=smoothstep(.50-light.z*.28,.61-light.z*.28,n)*smoothstep(.01,.15,e);
    float3 white=lerp(float3(.28,.35,.53),float3(1,.998,.975),light.x);
    c=lerp(c,white,intensity*(.81-light.z*.37));
    float facing=saturate(dot(ray,sun.xyz));
    c+=float3(1,.85,.52)*light.x*(1-light.z)*(.26*pow(facing,18)+.6*smoothstep(.9987,.9992,facing));
    return float4(c,1);
}";
    }
}
