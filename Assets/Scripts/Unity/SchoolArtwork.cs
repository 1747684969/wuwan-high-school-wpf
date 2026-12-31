using System;
using UnityEngine;
using HighSchoolSimulator.Core;

namespace HighSchoolSimulator.UnityClient
{
    public sealed partial class SchoolPlayer
    {
        [SerializeField] Font font, boldFont;
        [SerializeField, HideInInspector] string calendarXml, clockXml;
        [SerializeField] TextAsset deskGeometry;
        [SerializeField] Texture2D deskWood, deskNormal, deskRoughness, deskMetallic;
        Texture2D calendarIcon, clockIcon;
        Mesh desk;
        Material deskMaterial;

        // References are serialized in the prepared scene, never taken from installed system fonts.
        public void BindArtwork(Font regular, Font heading, string calendar, string clock,
                                TextAsset geometry, Texture2D wood, Texture2D normal, Texture2D roughness, Texture2D metallic)
        {
            font=regular; boldFont=heading; calendarXml=calendar; clockXml=clock;
            deskGeometry=geometry; deskWood=wood;
            deskNormal=normal; deskRoughness=roughness; deskMetallic=metallic;
        }

        [Serializable]
        sealed class DeskData
        {
            public int version=0;
            public string source=null;
            public float[] positions=null, normals=null, uv=null;
            public int[] indices=null;
        }

        void LoadArtwork()
        {
            Require(font && boldFont && deskGeometry && deskWood && deskNormal && deskRoughness && deskMetallic, "Missing artwork. Prepare the September scene.");
            calendarIcon=SchoolIcon.Read(calendarXml, "lucide_calendar");
            clockIcon=SchoolIcon.Read(clockXml, "lucide_clock");
            var data=JsonUtility.FromJson<DeskData>(deskGeometry.text);
            Require(data!=null && data.version==1 && data.source=="school_desk" &&
                data.positions!=null && data.normals!=null && data.indices!=null && data.uv!=null,
                "Incorrect desk mesh schema");
            int count=data.positions.Length/3;
            Require(count>0 && count<65535 && count*3==data.positions.Length &&
                data.positions.Length==data.normals.Length && count*2==data.uv.Length &&
                data.indices.Length>0 && data.indices.Length%3==0 &&
                Array.TrueForAll(data.indices, index=>index>=0 && index<count), "Incorrect desk mesh data");
            var vertices=new Vector3[count];
            var normals=new Vector3[count];
            var uvs=new Vector2[count];
            for(int i=0;i<count;i++)
            {
                int j=i*3;
                vertices[i]=new Vector3(data.positions[j], data.positions[j+1], data.positions[j+2]);
                normals[i]=new Vector3(data.normals[j], data.normals[j+1], data.normals[j+2]);
                uvs[i]=new Vector2(data.uv[i*2],data.uv[i*2+1]);
            }
            desk=new Mesh {name="school_desk",vertices=vertices,normals=normals,uv=uvs,triangles=data.indices};
            // Recover tangent space after Blender's Z-up to Y-up conversion. UV seams are split by export.
            desk.RecalculateTangents();
            desk.RecalculateBounds();
            var size=desk.bounds.size;
            Require(size.x>.1f && size.z>.1f && size.y>.1f,"Empty desk bounds");
            Campus.UseExternalDesks=true;
        }

        void PlaceDesks(Transform parent,Material surface)
        {
            if(!deskMaterial)
            {
                deskMaterial=new Material(surface){name="Classroom ash wood",enableInstancing=true};
                deskMaterial.SetTexture("_BaseMap",deskWood);
                deskMaterial.SetColor("_BaseColor",Color.white);
                deskMaterial.SetTexture("_DeskNormal",deskNormal);
                deskMaterial.SetTexture("_DeskRoughness",deskRoughness);
                deskMaterial.SetTexture("_DeskMetallic",deskMetallic);
                deskMaterial.SetFloat("_Finish",(float)Finish.Desk);
            }
            // Only the instance is fitted to the original stationery anchors. No colliders.
            var bounds=desk.bounds;
            var stretch=new Vector3(1.13f/bounds.size.x,.869f/bounds.size.y,.747f/bounds.size.z);
            var pivot=Vector3.Scale(new Vector3(bounds.center.x,bounds.min.y,bounds.center.z),stretch);
            foreach(var center in view.Scene.DeskCenters)
            {
                var item=new GameObject("课桌");
                item.transform.SetParent(parent,false);
                item.transform.localPosition=new Vector3(center.X,center.Y,center.Z)-pivot;
                item.transform.localScale=stretch;
                item.AddComponent<MeshFilter>().sharedMesh=desk;
                item.AddComponent<MeshRenderer>().sharedMaterial=deskMaterial;
            }
        }

        void ReleaseArtwork()
        {
            Campus.UseExternalDesks=false;
            if(calendarIcon)Destroy(calendarIcon);
            if(clockIcon)Destroy(clockIcon);
            if(deskMaterial)Destroy(deskMaterial);
            if(desk)Destroy(desk);
        }
    }
}
