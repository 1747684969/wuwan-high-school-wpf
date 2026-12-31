using System.Collections.Generic;
using HighSchoolSimulator.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace HighSchoolSimulator.UnityClient
{
    internal sealed class SchoolLighting
    {
        Light sun, ceiling, desk;
        Material sky;
        readonly List<Light> outside=new List<Light>();
        readonly Dictionary<Material,string> glow=new Dictionary<Material,string>();
        int lastMinute=-1;
        string weather;
        bool room;

        public void Create(Transform parent)
        {
            Light NewLamp(string name,Vector3 position,float range,Color color)
            {
                var light=new GameObject(name).AddComponent<Light>();
                light.transform.SetParent(parent,false);
                light.transform.localPosition=position;
                light.type=LightType.Point;light.range=range;light.color=color;
                light.shadows=LightShadows.None;light.enabled=false;
                return light;
            }
            var warm=new Color(1,.78f,.50f);
            sun=NewLamp("September sun",Vector3.zero,1,Color.white);
            sun.type=LightType.Directional;sun.shadows=LightShadows.Soft;
            RenderSettings.sun=sun;
            foreach(int side in new[]{-1,1})
            {
                for(int j=-1;j<=1;j++)outside.Add(NewLamp("Courtyard lamp",new Vector3(side*7.25f,3.64f,j*7),8.6f,warm));
                outside.Add(NewLamp("Classroom",new Vector3(side*3.7f,3.52f,15),9,new Color(.93f,.96f,1)));
            }
            outside.Add(NewLamp("Canteen",new Vector3(-18,3.1f,5),10,warm));
            outside.Add(NewLamp("Shop",new Vector3(0,2.7f,-20.4f),9,warm));
            ceiling=NewLamp("Ceiling",new Vector3(0,3.1f,0),8,new Color(1,.88f,.71f));
            desk=NewLamp("Reading light",new Vector3(2.33f,1.8f,3.9f),3.1f,warm);
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.fogMode=FogMode.Linear;
            var material=Resources.Load<Material>("SchoolSky");
            if(material){sky=new Material(material);RenderSettings.skybox=sky;}
        }
        public void AddEmitter(Material material,string key)
        {
            glow[material]=key;
            material.EnableKeyword("_EMISSION");
            lastMinute=-1;
        }
        public void Apply(int minute,string conditions,bool indoors)
        {
            if(lastMinute==minute && conditions==weather && indoors==room)return;
            lastMinute=minute;weather=conditions;room=indoors;
            var d=new Daylight(minute,conditions,indoors);
            float day=(float)d.Day,overcast=(float)d.Clouds,gold=(float)d.Gold,lamps=(float)d.Lamps;
            sun.enabled=d.Sun>.005;
            sun.transform.rotation=Quaternion.Euler((float)d.Elevation,(float)d.Azimuth,0);
            sun.color=Color.Lerp(new Color(1,.955f,.87f),new Color(1,.62f,.31f),gold);
            sun.intensity=(float)d.Sun;
            sun.shadowStrength=(float)d.Shadow;
            // Values for the toon shader are linear, unlike the display-referred sky palette.
            Color skyFill=Color.Lerp(new Color(.08f,.13f,.25f),new Color(.53f,.66f,.82f),day);
            Color bounce=Color.Lerp(new Color(.043f,.065f,.124f),new Color(.32f,.28f,.27f),day);
            skyFill=Color.Lerp(skyFill,new Color(.47f,.39f,.55f),gold);
            bounce=Color.Lerp(bounce,new Color(.43f,.26f,.18f),gold);
            skyFill=Color.Lerp(skyFill,new Color(.44f,.55f,.70f),overcast*day);
            if(room){skyFill=new Color(.39f,.37f,.42f);bounce=new Color(.24f,.18f,.155f);}
            Shader.SetGlobalVector("_WuwanSkyFill",skyFill);
            Shader.SetGlobalVector("_WuwanGroundFill",bounce);
            Shader.SetGlobalFloat("_WuwanRain",room?0:Mathf.SmoothStep(0,1,Mathf.InverseLerp(.49f,.78f,overcast)));
            Color horizon=Color.Lerp(new Color(.97f,.96f,.87f),new Color(.68f,.76f,.82f),overcast);
            horizon=Color.Lerp(new Color(.08f,.14f,.26f),Color.Lerp(horizon,new Color(1,.65f,.38f),gold),day);
            Color top=Color.Lerp(new Color(.13f,.54f,.88f),new Color(.34f,.45f,.61f),overcast);
            top=Color.Lerp(new Color(.018f,.032f,.11f),Color.Lerp(top,new Color(.31f,.42f,.66f),gold),day);
            RenderSettings.ambientSkyColor=room?new Color(.59f,.57f,.53f):
                Color.Lerp(new Color(.23f,.29f,.46f),new Color(.66f,.76f,.89f),day);
            RenderSettings.ambientEquatorColor=room?new Color(.49f,.44f,.41f):
                Color.Lerp(new Color(.18f,.22f,.34f),new Color(.55f,.61f,.68f),day);
            RenderSettings.ambientGroundColor=Color.Lerp(new Color(.13f,.12f,.19f),new Color(.43f,.39f,.33f),room?1:day);
            RenderSettings.fog=!room;RenderSettings.fogColor=horizon;
            RenderSettings.fogStartDistance=Mathf.Lerp(32,13,overcast);
            RenderSettings.fogEndDistance=Mathf.Lerp(95,54,overcast);
            if(sky)
            {
                sky.SetColor("_Top",top);sky.SetColor("_Horizon",horizon);
                sky.SetVector("_Weather",new Vector4(day,overcast,gold,minute/1440f));
                sky.SetVector("_SunDir",-sun.transform.forward);sky.SetFloat("_Glow",day*(1-overcast));
            }
            foreach(var lamp in outside)
            {
                bool interior=lamp.transform.localPosition.z>12||lamp.transform.localPosition.x< -15;
                lamp.intensity=Mathf.Lerp(interior?1.35f:0,5.6f,lamps);
                lamp.enabled=!room && lamp.intensity>.06f;
            }
            ceiling.enabled=desk.enabled=room;
            ceiling.intensity=3.85f;desk.intensity=1.45f;
            foreach(var pair in glow)
            {
                bool window=pair.Value=="76ADBD";
                float factor=window ? (room ? .29f*day : .86f*lamps) :
                    pair.Value=="FCFAE9" ? .65f : lamps;
                var tint=window && room ? new Color(.49f,.81f,1) : new Color(1,.77f,.49f);
                pair.Key.SetColor("_EmissionColor",tint*factor);
            }
        }
        public void Dispose(){if(sky)Object.Destroy(sky);}
    }
}
