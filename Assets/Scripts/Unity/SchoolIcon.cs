using System;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEngine;

namespace HighSchoolSimulator.UnityClient
{
    // Small signed-distance rasterizer for the two pinned, round-stroke Lucide SVGs.
    // Unknown drawing commands fail instead of silently changing the HUD.
    internal static class SchoolIcon
    {
        const int Pixels=96;
        static float Number(string s) => float.Parse(s,CultureInfo.InvariantCulture);
        static float Attribute(string element,string key)
        {
            var a=Regex.Match(element,"\\b"+key+"=\"([0-9.]+)\"");
            if(!a.Success)throw new FormatException("Missing SVG "+key);
            return Number(a.Groups[1].Value);
        }

        internal static Texture2D Read(string xml,string id)
        {
            if(string.IsNullOrEmpty(xml) || !xml.Contains("viewBox=\"0 0 24 24\""))
                throw new FormatException("Invalid icon: "+id);
            var pixels=new Color32[Pixels*Pixels];
            float halfWidth=Attribute(xml,"stroke-width")*.5f;
            void Stroke(Func<Vector2,float> distance)
            {
                for(int y=0;y<Pixels;y++)
                for(int x=0;x<Pixels;x++)
                {
                    float d=distance(new Vector2((x+.5f)/4,(y+.5f)/4));
                    int i=(Pixels-1-y)*Pixels+x;
                    byte a=(byte)Mathf.RoundToInt(255*Mathf.Clamp01(.5f+(halfWidth-d)*4));
                    pixels[i]=new Color32(255,255,255,Math.Max(a,pixels[i].a));
                }
            }
            int strokes=0;
            foreach(Match element in Regex.Matches(xml,@"<(circle|path|rect)\b[^>]+/>"))
            {
                string tag=element.Value;
                float Attr(string key)=>Attribute(tag,key);
                if(element.Groups[1].Value=="circle")
                {
                    var c=new Vector2(Attr("cx"),Attr("cy"));
                    float r=Attr("r");
                    Stroke(p=>Mathf.Abs((p-c).magnitude-r));
                }
                else if(element.Groups[1].Value=="rect")
                {
                    var half=new Vector2(Attr("width"),Attr("height"))*.5f;
                    var c=new Vector2(Attr("x"),Attr("y"))+half;
                    float r=Attr("rx");
                    Stroke(p=>{
                        var v=p-c;
                        var d=new Vector2(Mathf.Abs(v.x),Mathf.Abs(v.y))-half+Vector2.one*r;
                        return Mathf.Abs(Vector2.Max(d,Vector2.zero).magnitude+Mathf.Min(Mathf.Max(d.x,d.y),0)-r);
                    });
                }
                else
                {
                    string d=Regex.Match(tag,"\\bd=\"([^\"]+)\"").Groups[1].Value;
                    var tokens=Regex.Matches(d,@"[a-zA-Z]|-?[0-9.]+");
                    if(tokens.Count<5 || tokens[0].Value!="M")throw new FormatException(id);
                    var start=new Vector2(Number(tokens[1].Value),Number(tokens[2].Value));
                    for(int i=3;i<tokens.Count;)
                    {
                        Vector2 delta;
                        var command=tokens[i++].Value;
                        float n=Number(tokens[i++].Value);
                        if(command=="v")delta=new Vector2(0,n);
                        else if(command=="h")delta=new Vector2(n,0);
                        else if(command=="l")delta=new Vector2(n,Number(tokens[i++].Value));
                        else throw new FormatException("Unsupported SVG command: "+command);
                        Stroke(p=>(p-start-delta*Mathf.Clamp01(Vector2.Dot(p-start,delta)/delta.sqrMagnitude)).magnitude);
                        start+=delta;
                    }
                }
                strokes++;
            }
            if(strokes!=(id=="lucide_clock"?2:4))throw new FormatException("Incomplete SVG: "+id);
            var icon=new Texture2D(Pixels,Pixels,TextureFormat.RGBA32,true)
                {name=id,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
            icon.SetPixels32(pixels);
            icon.Apply(true,true);
            return icon;
        }
    }
}
