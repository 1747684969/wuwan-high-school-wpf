using System;
using System.Text;
using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows;

namespace HighSchoolSimulator.Windows
{
    // D3D11.0 x64 ABI, using the base interfaces only. All resources live on the UI thread.
    // DXGI factory -> explicitly selected adapter -> offscreen RT -> software WPF composition.
    internal unsafe sealed partial class SchoolGpu : IDisposable
    {
        [DllImport("dxgi.dll",ExactSpelling=true)]
        static extern int CreateDXGIFactory1(ref Guid id,out IntPtr factory);
        [DllImport("d3d11.dll",ExactSpelling=true)]
        static extern int D3D11CreateDevice(IntPtr adapter,int type,IntPtr software,uint flags,
            uint* requested,uint count,uint sdk,out IntPtr device,out uint actual,out IntPtr context);
        [DllImport("d3dcompiler_47.dll",ExactSpelling=true)]
        static extern int D3DCompile(byte[] src, UIntPtr size,IntPtr source,IntPtr definitions,IntPtr include,
            [MarshalAs(UnmanagedType.LPStr)]string entry,[MarshalAs(UnmanagedType.LPStr)]string profile,
            uint opt,uint effect,out IntPtr result,out IntPtr error);

        [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
        struct Adapter
        {
            public fixed char Name[128];
            public uint Vendor,Device,Subsys,Revision;
            public ulong Memory,SystemMemory,SharedMemory,Luid;
            public uint Flags;
        }
        [StructLayout(LayoutKind.Sequential)]
        struct MapInfo {public IntPtr Bits; public uint Row,Depth;}
        [StructLayout(LayoutKind.Sequential)]
        public struct Vertex
        {
            public float X,Y,Z,Nx,Ny,Nz;
            public uint Color;
            public float U,V;
        }
        IntPtr gpu,context,layout,vs,ps,skyVs,skyPs,depthVs,constants;
        IntPtr color,resolved,staging,rtv,depth,shadowView,shadowResource,letters;
        IntPtr paving,deskWood,pavingNormal,pavingRoughness,contacts,detailFilter;
        const int BGRA=87;
        internal const int ShadowEdge=2048;
        int samples=1;
        public string Description{get;private set;}
        public WriteableBitmap Image {get;private set;}
        static void* Fn(IntPtr obj,int slot)=>(*(void***)obj)[slot];
        static void Check(int hr,string op)
        {
            if(hr<0)throw new InvalidOperationException(op+" 失败 (0x"+hr.ToString("X8")+").");
        }
        static void Drop(ref IntPtr p)
        {
            if(p==IntPtr.Zero)return;
            ((delegate* unmanaged[Stdcall]<IntPtr,uint>)Fn(p,2))(p);
            p=IntPtr.Zero;
        }
        void Open()
        {
            if(IntPtr.Size!=8)throw new PlatformNotSupportedException("需要 64 位 Windows。");
            var id=new Guid("770aae78-f26f-4dba-a829-253c83d1b387");
            Check(CreateDXGIFactory1(ref id,out var factory),"CreateDXGIFactory1");
            try
            {
                var next=(delegate* unmanaged[Stdcall]<IntPtr,int,IntPtr*,int>)Fn(factory,12);
                for(int i=0;i<32;i++)
                {
                    IntPtr adapter=IntPtr.Zero;
                    int hr=next(factory,i,&adapter);
                    if(hr==unchecked((int)0x887A0002))break;
                    Check(hr,"EnumAdapters1");
                    try
                    {
                        Adapter info=default;
                        Check(((delegate* unmanaged[Stdcall]<IntPtr,Adapter*,int>)Fn(adapter,10))(adapter,&info),"GetDesc1");
                        string name=new string(info.Name);
                        if(info.Vendor!=0x10de || (info.Flags&3)!=0 || info.Memory<(2UL<<30) ||
                           !name.Equals("NVIDIA GeForce RTX 3050 Laptop GPU", StringComparison.OrdinalIgnoreCase))continue;
                        uint level=0xb000;
                        // D3D_DRIVER_TYPE_UNKNOWN is required with a non-null, explicitly selected adapter.
                        Check(D3D11CreateDevice(adapter,0,IntPtr.Zero,32,&level,1,7,out gpu,out uint actual,out context),"D3D11CreateDevice");
                        Description=name+" / "+(info.Memory>>20)+" MiB / D3D11 0x"+actual.ToString("X");
                        return;
                    }
                    finally { Drop(ref adapter); }
                }
            }
            finally { Drop(ref factory); }
            throw new InvalidOperationException("未检测到 NVIDIA GeForce RTX 3050 Laptop GPU，已停止渲染，禁止使用其他设备。");
        }
        public SchoolGpu()
        {
            try
            {
                Open();
                vs=Shader("SceneVS",true,true);ps=Shader("ScenePS",false);
                skyVs=Shader("SkyVS",true);skyPs=Shader("SkyPS",false);depthVs=Shader("LightVS",true);
                constants=Buffer(7*16,4,null);
                var check=(delegate* unmanaged[Stdcall]<IntPtr,int,int,uint*,int>)Fn(gpu,30);
                uint colorQuality=0,depthQuality=0;
                if(check(gpu,BGRA,4,&colorQuality)>=0 && colorQuality>0 &&
                   check(gpu,40,4,&depthQuality)>=0 && depthQuality>0)samples=4;
                Description+=" / MSAA "+samples+"x";
                paving=ReadSurface(@"textures\campus\concrete_049_albedo_2k.jpg");
                deskWood=ReadSurface(@"models\classroom\textures\school_desk_albedo_2k.jpg");
                pavingNormal=ReadSurface(@"textures\campus\concrete_049_normal_gl_2k.jpg");
                pavingRoughness=ReadSurface(@"textures\campus\concrete_049_roughness_2k.jpg");
                detailFilter=CreateDetailFilter();
                Description+=" / paving + GL normal + roughness + desk 2048x2048 / 8x AF";
                fixed(byte* data=SchoolType.Lettering())
                {
                    var tex=Texture(SchoolType.AtlasSize,SchoolType.AtlasSize,BGRA,1,8,data);
                    try {letters=View(tex,7,null);}finally{Drop(ref tex);}
                }
                var shadow=Texture(ShadowEdge,ShadowEdge,39,1,72); // R32_TYPELESS for D32_FLOAT + R32_FLOAT views.
                try
                {
                    int* dsv=stackalloc int[]{40,3,0,0,0,0};
                    int* srv=stackalloc int[]{41,4,0,1,0,0};
                    shadowView=View(shadow,10,dsv);
                    shadowResource=View(shadow,7,srv);
                }
                finally{Drop(ref shadow);}
            }
            catch{Dispose();throw;}
        }

        [StructLayout(LayoutKind.Sequential)]
        struct Input
        {
            public IntPtr Name;
            public int Index,Format,Slot,Offset,Class,Step;
            public Input(IntPtr name,int format,int offset)
            {Name=name;Format=format;Offset=offset;Index=Slot=Class=Step=0;}
        }
        IntPtr Shader(string entry,bool vertex,bool makeLayout=false)
        {
            byte[] src=Encoding.ASCII.GetBytes(ShaderCode);
            int hr=D3DCompile(src,(UIntPtr)src.Length,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero,
                entry,vertex?"vs_5_0":"ps_5_0",0x8000,0,out var blob,out var error);
            try
            {
                if(hr<0)
                {
                    var reason=error==IntPtr.Zero ? "":Marshal.PtrToStringAnsi(((delegate* unmanaged[Stdcall]<IntPtr,IntPtr>)Fn(error,3))(error));
                    throw new InvalidOperationException(entry+" "+reason);
                }
                var ptr=((delegate* unmanaged[Stdcall]<IntPtr,IntPtr>)Fn(blob,3))(blob);
                var size=((delegate* unmanaged[Stdcall]<IntPtr,UIntPtr>)Fn(blob,4))(blob);
                if(makeLayout)
                {
                    var name=Marshal.StringToHGlobalAnsi("POSITION\0NORMAL\0COLOR\0TEXCOORD\0");
                    try
                    {
                        Input* elements=stackalloc Input[]{new Input(name,6,0),new Input(name+9,6,12),
                            new Input(name+16,28,24),new Input(name+22,16,28)};
                        IntPtr handle=IntPtr.Zero;
                        Check(((delegate* unmanaged[Stdcall]<IntPtr,Input*,int,IntPtr,UIntPtr,IntPtr*,int>)Fn(gpu,11))(
                            gpu,elements,4,ptr,size,&handle),"CreateInputLayout");
                        layout=handle;
                    }
                    finally{Marshal.FreeHGlobal(name);}
                }
                IntPtr shader=IntPtr.Zero;
                Check(((delegate* unmanaged[Stdcall]<IntPtr,IntPtr,UIntPtr,IntPtr,IntPtr*,int>)Fn(gpu,vertex?12:15))(
                    gpu,ptr,size,IntPtr.Zero,&shader),"CreateShader");
                return shader;
            }
            finally{Drop(ref blob);Drop(ref error);}
        }
        IntPtr Buffer(int size,int bind,void* data)
        {
            int* desc=stackalloc int[]{size,data==null?0:1,bind,0,0,0};
            MapInfo initial=new MapInfo{Bits=(IntPtr)data};
            IntPtr result=IntPtr.Zero;
            Check(((delegate* unmanaged[Stdcall]<IntPtr,int*,MapInfo*,IntPtr*,int>)Fn(gpu,3))(
                gpu,desc,data==null?null:&initial,&result),"CreateBuffer");
            return result;
        }
        IntPtr Texture(int w,int h,int format,int count,int bind,byte* data=null)
        {
            int* desc=stackalloc int[]{w,h,1,1,format,count,0,bind==0?3:0,bind,bind==0?0x20000:0,0};
            MapInfo initial=new MapInfo{Bits=(IntPtr)data,Row=(uint)w*4};
            IntPtr result=IntPtr.Zero;
            Check(((delegate* unmanaged[Stdcall]<IntPtr,int*,MapInfo*,IntPtr*,int>)Fn(gpu,5))(
                gpu,desc,data==null?null:&initial,&result),"CreateTexture2D");
            return result;
        }
        IntPtr View(IntPtr tex,int slot,int* description)
        {
            IntPtr result=IntPtr.Zero;
            Check(((delegate* unmanaged[Stdcall]<IntPtr,IntPtr,int*,IntPtr*,int>)Fn(gpu,slot))(
                gpu,tex,description,&result),"CreateView "+slot);
            return result;
        }
        // D3D11_SAMPLER_DESC. Wrap both tiled surfaces, retain detail at grazing angles.
        IntPtr CreateDetailFilter()
        {
            int* desc=stackalloc int[]{0x55,1,1,1,0,8,1,0,0,0,0,0,0};
            ((float*)desc)[12]=float.MaxValue;
            IntPtr handle=IntPtr.Zero;
            Check(((delegate* unmanaged[Stdcall]<IntPtr,int*,IntPtr*,int>)Fn(gpu,23))(
                gpu,desc,&handle),"CreateSamplerState");
            return handle;
        }
        IntPtr ReadSurface(string filename)
        {
            const int edge=2048, stride=edge*4;
            var source=SchoolType.ReadArtwork(filename,edge,edge);
            var bgra=new FormatConvertedBitmap(source,PixelFormats.Bgra32,null,0);
            var pixels=new byte[stride*edge];
            bgra.CopyPixels(pixels,stride,0);
            // Full mip chain, shader resource + render target, GENERATE_MIPS. The
            // D3D device used for downsampling is the same verified adapter as the scene.
            int* desc=stackalloc int[]{edge,edge,0,1,BGRA,1,0,0,8|32,0,1};
            IntPtr texture=IntPtr.Zero;
            Check(((delegate* unmanaged[Stdcall]<IntPtr,int*,MapInfo*,IntPtr*,int>)Fn(gpu,5))(
                gpu,desc,null,&texture),"Create detail texture");
            try
            {
                fixed(byte* data=pixels)
                    ((delegate* unmanaged[Stdcall]<IntPtr,IntPtr,int,IntPtr,byte*,int,int,void>)Fn(context,48))(
                        context,texture,0,IntPtr.Zero,data,stride,0);
                var resource=View(texture,7,null);
                ((delegate* unmanaged[Stdcall]<IntPtr,IntPtr,void>)Fn(context,54))(context,resource);
                return resource;
            }
            finally{Drop(ref texture);}
        }
        // One linear R8 texture per location. No per-frame CPU baking or extra draws.
        public void SetContactMap(byte[] pixels)
        {
            const int edge=Core.SchoolSurfaces.Edge;
            if(pixels.Length!=edge*edge)throw new ArgumentException("Invalid contact map.");
            int* desc=stackalloc int[]{edge,edge,1,1,61,1,0,1,8,0,0};
            IntPtr texture=IntPtr.Zero;
            fixed(byte* bytes=pixels)
            {
                MapInfo initial=new MapInfo{Bits=(IntPtr)bytes,Row=edge};
                Check(((delegate* unmanaged[Stdcall]<IntPtr,int*,MapInfo*,IntPtr*,int>)Fn(gpu,5))(
                    gpu,desc,&initial,&texture),"Create floor contact texture");
            }
            try
            {
                var next=View(texture,7,null);
                Drop(ref contacts);
                contacts=next;
            }
            finally {Drop(ref texture);}
        }
        void CloseImages()
        {
            Drop(ref rtv);Drop(ref depth);Drop(ref color);Drop(ref resolved);Drop(ref staging);
            Image=null;
        }
        public void Resize(int w,int h)
        {
            CloseImages();
            color=Texture(w,h,BGRA,samples,32);
            if(samples>1)resolved=Texture(w,h,BGRA,1,32);
            staging=Texture(w,h,BGRA,1,0);
            rtv=View(color,9,null);
            var z=Texture(w,h,40,samples,64);
            try{depth=View(z,10,null);}finally{Drop(ref z);}
            Image=new WriteableBitmap(w,h,96,96,PixelFormats.Bgr32,null);
        }
        public void Dispose()
        {
            CloseImages();Drop(ref buildings);Drop(ref actors);
            Drop(ref pavingNormal);Drop(ref pavingRoughness);Drop(ref contacts);
            Drop(ref paving);Drop(ref deskWood);Drop(ref detailFilter);
            Drop(ref shadowView);Drop(ref shadowResource);Drop(ref letters);
            Drop(ref vs);Drop(ref ps);Drop(ref skyVs);Drop(ref skyPs);Drop(ref depthVs);
            Drop(ref constants);Drop(ref layout);Drop(ref context);Drop(ref gpu);
        }
    }
}
