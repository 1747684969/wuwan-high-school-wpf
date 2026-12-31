using System;
using System.Windows;

namespace HighSchoolSimulator.Windows
{
    internal sealed unsafe partial class SchoolGpu
    {
        IntPtr buildings,actors;
        int buildingCount,actorCount;
        public void Upload(Vertex[] vertices,bool animated)
        {
            fixed(Vertex* data=vertices)
            {
                var buffer=vertices.Length==0?IntPtr.Zero:Buffer(checked(vertices.Length*sizeof(Vertex)),1,data);
                if(animated){Drop(ref actors);actors=buffer;actorCount=vertices.Length;}
                else{Drop(ref buildings);buildings=buffer;buildingCount=vertices.Length;}
            }
        }
        void Draw(int count) =>
            ((delegate* unmanaged[Stdcall]<IntPtr,int,int,void>)Fn(context,13))(context,count,0);
        void Scene()
        {
            ((delegate* unmanaged[Stdcall]<IntPtr,IntPtr,void>)Fn(context,17))(context,layout);
            void Part(IntPtr vertices,int count)
            {
                if(count==0)return;
                int stride=sizeof(Vertex),offset=0;
                ((delegate* unmanaged[Stdcall]<IntPtr,int,int,IntPtr*,int*,int*,void>)Fn(context,18))(
                    context,0,1,&vertices,&stride,&offset);
                Draw(count);
            }
            Part(buildings,buildingCount);Part(actors,actorCount);
        }
        void Set(int slot,IntPtr item) =>
            ((delegate* unmanaged[Stdcall]<IntPtr,IntPtr,IntPtr,int,void>)Fn(context,slot))(context,item,IntPtr.Zero,0);
        void Bind(int slot,int index,IntPtr item) =>
            ((delegate* unmanaged[Stdcall]<IntPtr,int,int,IntPtr*,void>)Fn(context,slot))(context,index,1,&item);
        void StartPass(IntPtr target,IntPtr z,int w,int h)
        {
            float* viewport=stackalloc float[]{0,0,w,h,0,1};
            ((delegate* unmanaged[Stdcall]<IntPtr,int,float*,void>)Fn(context,44))(context,1,viewport);
            ((delegate* unmanaged[Stdcall]<IntPtr,int,IntPtr*,IntPtr,void>)Fn(context,33))(
                context,target==IntPtr.Zero?0:1,&target,z);
            ((delegate* unmanaged[Stdcall]<IntPtr,IntPtr,int,float,byte,void>)Fn(context,53))(context,z,1,1f,0);
        }
        // Render the sun's orthographic depth map only when geometry or daylight changed.
        public void Present(float[] values,bool refreshShadow)
        {
            if(values.Length!=28)throw new ArgumentException("Scene constant buffer must have exactly seven vectors.");
            int w=Image.PixelWidth,h=Image.PixelHeight;
            fixed(float* p=values)
                ((delegate* unmanaged[Stdcall]<IntPtr,IntPtr,int,IntPtr,float*,int,int,void>)Fn(context,48))(
                    context,constants,0,IntPtr.Zero,p,0,0);
            Bind(7,0,constants);Bind(16,0,constants);
            ((delegate* unmanaged[Stdcall]<IntPtr,int,void>)Fn(context,24))(context,4);
            if(refreshShadow)
            {
                Bind(8,0,IntPtr.Zero);
                StartPass(IntPtr.Zero,shadowView,ShadowEdge,ShadowEdge);
                Set(11,depthVs);Set(9,IntPtr.Zero);Scene();
            }
            StartPass(rtv,depth,w,h);
            ((delegate* unmanaged[Stdcall]<IntPtr,IntPtr,void>)Fn(context,17))(context,IntPtr.Zero);
            Set(11,skyVs);Set(9,skyPs);Draw(3);
            Bind(8,0,shadowResource);Bind(8,1,letters);
            Bind(8,2,paving);Bind(8,3,deskWood);Bind(10,0,detailFilter);
            Bind(8,4,pavingNormal);Bind(8,5,pavingRoughness);Bind(8,6,contacts);
            Set(11,vs);Set(9,ps);Scene();
            IntPtr source=color;
            if(samples>1)
            {
                ((delegate* unmanaged[Stdcall]<IntPtr,IntPtr,int,IntPtr,int,int,void>)Fn(context,57))(
                    context,resolved,0,color,0,BGRA);
                source=resolved;
            }
            ((delegate* unmanaged[Stdcall]<IntPtr,IntPtr,IntPtr,void>)Fn(context,47))(context,staging,source);
            MapInfo mapped=default;
            Check(((delegate* unmanaged[Stdcall]<IntPtr,IntPtr,int,int,int,MapInfo*,int>)Fn(context,14))(
                context,staging,0,1,0,&mapped),"Map");
            try{Image.WritePixels(new Int32Rect(0,0,w,h),mapped.Bits,checked((int)mapped.Row*h),(int)mapped.Row);}
            finally{((delegate* unmanaged[Stdcall]<IntPtr,IntPtr,int,void>)Fn(context,15))(context,staging,0);}
        }
    }
}
