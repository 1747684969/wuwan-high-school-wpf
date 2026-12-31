using System;
using System.Collections.Generic;
using HighSchoolSimulator.Core;
using UnityEngine;

namespace HighSchoolSimulator.UnityClient
{
    public sealed partial class SchoolPlayer
    {
        // Match Windows/GameScreen.cs. Coordinates are in the original 1440 x 810 safe area.
        static class Press
        {
            public static readonly Color32 Ink=new Color32(23,54,83,255), Soft=new Color32(66,95,112,255),
                Teal=new Color32(8,108,113,255), Blue=new Color32(37,86,131,255),
                Coral=new Color32(238,116,94,255), Cream=new Color32(255,252,243,255),
                Foam=new Color32(232,242,240,255), Rule=new Color32(195,217,214,255),
                Night=new Color32(23,54,83,234), Mist=new Color32(255,252,243,249),
                DarkTeal=new Color32(8,88,94,255), Hover=new Color32(213,234,229,255),
                Answer=new Color32(224,236,247,255), AnswerLine=new Color32(191,214,232,255);
        }
        const float SheetWidth=848, Inset=36;
        readonly Dictionary<int,GUIStyle> typeStyles=new Dictionary<int,GUIStyle>();
        readonly GUIContent labelContent=new GUIContent();
        GUIStyle nameStyle;
        Page measuredPage;
        float bodyHeight,buttonHeight;
        string[] reportLines;
        float[] reportHeights;

        // The same style and scratch content serve all repaints. User names are always plain text.
        GUIStyle Type(int size,bool bold=false,bool center=false)
        {
            int key=size*4+(bold?2:0)+(center?1:0);
            if(typeStyles.TryGetValue(key,out var style))return style;
            style=new GUIStyle
            {
                font=bold&&boldFont?boldFont:font,fontSize=size,richText=false,wordWrap=true,
                clipping=TextClipping.Clip,alignment=center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft
            };
            typeStyles.Add(key,style);
            return style;
        }

        float TextHeight(string value,float width,int size,bool bold=false)
        {
            if(string.IsNullOrEmpty(value))return 0;
            labelContent.text=value;
            return Mathf.Ceil(Type(size,bold).CalcHeight(labelContent,width))+3;
        }
        float TextWidth(string value,int size,bool bold=false)
        {
            labelContent.text=value;
            return Mathf.Ceil(Type(size,bold).CalcSize(labelContent).x)+4;
        }
        static void Fill(Rect rect,Color tint,float radius=0)
        {
            if(Event.current.type!=EventType.Repaint)return;
            GUI.DrawTexture(rect,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,tint,0,radius);
        }
        static void Icon(Texture2D image,float x,float y,Color tint)
        {
            if(!image || Event.current.type!=EventType.Repaint)return;
            GUI.DrawTexture(new Rect(x,y,24,24),image,ScaleMode.ScaleToFit,true,1,tint,0,0);
        }
        void Text(Rect rect,string value,int size,Color color,bool center=false,bool bold=false)
        {
            if(Event.current.type!=EventType.Repaint||string.IsNullOrEmpty(value))return;
            Matrix4x4 saved=GUI.matrix;
            float density=saved.m00;
            var pos=saved.MultiplyPoint3x4(new Vector3(rect.x,rect.y,0));
            var output=new Rect(Mathf.Round(pos.x),Mathf.Round(pos.y),Mathf.Ceil(rect.width*density)+1,Mathf.Ceil(rect.height*density)+1);
            var style=Type(Mathf.Max(1,Mathf.RoundToInt(size*density)),bold,center);
            style.normal.textColor=color;
            labelContent.text=value;
            GUI.matrix=Matrix4x4.identity;
            try { style.Draw(output,labelContent,false,false,false,false); }
            finally { GUI.matrix=saved; }
        }

        void DrawHud(float scale)
        {
            if(Event.current.type!=EventType.Repaint)return;
            var accent=ui.S.Profile.Style=="赤橙"?new Color32(183,77,55,255):ui.S.Profile.Style=="海蓝"?Press.Blue:Press.Teal;
            Fill(new Rect(30,26,544,90),accent,13);
            Fill(new Rect(36,26,538,90),Press.Mist,11);
            Icon(calendarIcon,54,43,accent);
            Text(new Rect(90,36,467,37),ui.DateLine,21,Press.Ink,false,true);
            Text(new Rect(90,72,467,32),ui.Game.Goal,17,Press.Soft);
            string countdown=ui.Game.Countdown;
            float left=1410-78-TextWidth(countdown,21,true);
            Fill(new Rect(left,26,1410-left,56),accent,13);
            Icon(clockIcon,left+21,42,Color.white);
            Text(new Rect(left+57,26,1410-left-70,56),countdown,21,Color.white,false,true);
            DrawLabels(scale);
            if(look.Captured)
            {
                Fill(new Rect(709,402.5f,22,5),Press.Ink);Fill(new Rect(717.5f,394,5,22),Press.Ink);
                Fill(new Rect(710,404,20,2),Color.white);Fill(new Rect(719,395,2,20),Color.white);
            }

            string prompt=ui.Prompt;
            float promptWidth=Mathf.Min(940,TextWidth(prompt,19,true)+50);
            float promptHeight=Mathf.Max(55,TextHeight(prompt,promptWidth-44,19,true)+23);
            float y=719-promptHeight;
            Fill(new Rect(720-promptWidth/2,y,promptWidth,promptHeight),Press.Coral,11);
            Fill(new Rect(720-promptWidth/2,y,promptWidth,promptHeight-4),Press.Mist,10);
            Text(new Rect(742-promptWidth/2,y,promptWidth-44,promptHeight-4),prompt,19,Press.Ink,true,true);
            if(!string.IsNullOrWhiteSpace(ui.S.Notice))
            {
                float nWidth=Mathf.Min(940,TextWidth(ui.S.Notice,18,true)+40);
                float nHeight=Mathf.Max(43,TextHeight(ui.S.Notice,nWidth-34,18,true)+12);
                y-=nHeight+8;
                Fill(new Rect(720-nWidth/2,y,nWidth,nHeight),new Color32(32,67,95,216),10);
                Text(new Rect(737-nWidth/2,y,nWidth-34,nHeight),ui.S.Notice,18,Color.white,true,true);
            }
            string status=ui.Status;
            const string keys="C 同学录     J 日记     F5 存档     Esc 菜单";
            float statusWidth=TextWidth(status,17,true)+34,keysWidth=TextWidth(keys,17,true)+34;
            Fill(new Rect(30,739,statusWidth,46),Press.Night,4);
            Text(new Rect(30,739,statusWidth,46),status,17,Color.white,true,true);
            Fill(new Rect(1410-keysWidth,739,keysWidth,46),Press.Night,4);
            Text(new Rect(1410-keysWidth,739,keysWidth,46),keys,17,Color.white,true,true);
        }

        void DrawLabels(float scale)
        {
            foreach(var sign in view.Points)
            {
                var point=eyes.WorldToScreenPoint(new Vector3((float)sign.X,sign.Student<0?2.37f:1.94f,(float)sign.Z));
                if(point.z<.6f||point.z>(sign.Student<0?12:4))continue;
                float width=TextWidth(sign.Label,16,true)+28;
                var rect=new Rect((point.x-Screen.width*.5f)/scale+720-width/2,
                    (Screen.height*.5f-point.y)/scale+385,width,34);
                if(rect.y<119||rect.yMax>628||rect.x<0||rect.xMax>1440)continue;
                if(rect.Overlaps(new Rect(697,382,46,46)))rect.y=343;
                Fill(rect,sign==ui.Near?Press.Teal:Press.Night,9);
                Text(rect,sign.Label,16,Color.white,true,true);
            }
        }

        // Pages are replaced whenever choices or content change. Reflow just once per page.
        void MeasurePage(Page page,bool report,float width)
        {
            if(page==measuredPage)return;
            if(report)
            {
                reportLines=page.Body.Split('\n');
                reportHeights=new float[reportLines.Length];
                bodyHeight=5;
                for(int i=0;i<reportLines.Length;i++)
                {
                    float h=Mathf.Max(39,TextHeight(reportLines[i],width-24,18,i==1||i==reportLines.Length-1)+10);
                    reportHeights[i]=h;
                    bodyHeight+=h;
                }
            }
            else bodyHeight=TextHeight(page.Body,width,19);
            buttonHeight=49;
            float buttonWidth=(width+10)/page.Columns-10;
            foreach(var choice in page.Choices)
                buttonHeight=Mathf.Max(buttonHeight,TextHeight(choice.Text,buttonWidth-28,18,true)+13);
            measuredPage=page;
        }

        void DrawChoices(Page page,bool exam,float x,float y,float width)
        {
            float pitch=(width+10)/page.Columns;
            for(int i=0;i<page.Choices.Count;i++)
            {
                var r=new Rect(x+(i%page.Columns)*pitch,y+(i/page.Columns)*(buttonHeight+10),pitch-10,buttonHeight);
                var choice=page.Choices[i];
                bool hover=r.Contains(Event.current.mousePosition);
                bool answer=exam&&i<4;
                Color border=hover?Press.Coral:choice.Primary?Press.Teal:answer?Press.AnswerLine:Press.Rule;
                Color color=choice.Primary?(hover?Press.DarkTeal:Press.Teal):hover?Press.Hover:answer?Press.Answer:Press.Foam;
                Fill(r,border,4);
                Fill(new Rect(r.x+2,r.y+2,r.width-4,r.height-4),color,3);
                Text(new Rect(r.x+14,r.y,r.width-28,r.height),choice.Text,18,
                    choice.Primary?Color.white:Press.Ink,true,choice.Primary||answer);
                if(GUI.Button(r,GUIContent.none,GUIStyle.none)&&focused&&!verify&&!checkInput)
                {
                    choice.Run();GUI.FocusControl(null);SyncCursor();GUIUtility.ExitGUI();
                }
            }
        }

        [SerializeField] Texture2D septemberSky;
        Texture2D sunlight;
        public void BindPoster(Texture2D poster) { septemberSky=poster; }
        Page coverPage;
        int coverIndex;
        float focusTime;
        Vector2 lastPointer;
        const float CoverLeft=94;
        static readonly string[] Order={"01","02","03","04","05"};
        void SelectEntry(int index)
        {
            if(coverIndex==index)return;
            coverIndex=index;
            focusTime=Time.unscaledTime;
        }
        void CoverInput(int delta,bool confirm)
        {
            Page page=ui.Current;
            if(page==null || page.Title!="高中模拟器" || page.Choices.Count==0)return;
            if(coverPage!=page)
            {
                coverPage=page;coverIndex=0;focusTime=-1;
                lastPointer=new Vector2(float.NaN,float.NaN);
            }
            if(delta!=0) SelectEntry((coverIndex+delta+page.Choices.Count)%page.Choices.Count);
            if(confirm && focused && !verify)page.Choices[coverIndex].Run();
        }
        // Full bleed artwork and one continuous translucent wash, including ultrawide margins.
        void DrawCover(Page page,float scale)
        {
            CoverInput(0,false);
            float w=Screen.width/scale,h=Screen.height/scale;
            var full=new Rect(720-w*.5f,405-h*.5f,w,h);
            if(Event.current.type==EventType.Repaint)
            {
                if(!sunlight)
                {
                    sunlight=new Texture2D(512,1,TextureFormat.RGBA32,false) {
                        wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear,name="September daylight"};
                    for(int i=0;i<512;i++)
                    {
                        float t=i/511f;
                        float alpha=1-Mathf.SmoothStep(0,1,Mathf.Clamp01((t-.19f)/.81f));
                        sunlight.SetPixel(i,0,new Color(1,.988f,.943f,alpha));
                    }
                    sunlight.Apply(false,true);
                }
                GUI.DrawTexture(full,septemberSky,ScaleMode.ScaleAndCrop,false);
                if(full.x<0)Fill(new Rect(full.x,full.y,-full.x,h),Press.Cream);
                GUI.DrawTexture(new Rect(0,full.y,845,h),sunlight,ScaleMode.StretchToFill,true);
            }
            float x=CoverLeft;
            Fill(new Rect(x,88,39,4),Press.Coral);
            Text(new Rect(x+54,74,475,31),page.Caption,16,Press.Teal,false,true);
            Text(new Rect(x-5,101,542,122),page.Title,82,Press.Ink,false,true);
            Text(new Rect(x,223,500,35),"S E P T E M B E R    /    梧 湾  ·  九 月",16,Press.Teal,false,true);
            Text(new Rect(x,275,462,66),page.Body,18,Press.Soft);
            var mouse=Event.current.mousePosition;
            bool moved=Event.current.type==EventType.Repaint && mouse!=lastPointer;
            if(moved)lastPointer=mouse;
            for(int i=0;i<page.Choices.Count;i++)
            {
                var r=new Rect(x,378+i*60,370,54);
                if(moved && r.Contains(mouse) && !verify && !checkInput)SelectEntry(i);
                var choice=page.Choices[i];
                bool chosen=coverIndex==i;
                float offset=chosen ? Mathf.SmoothStep(0,9,(Time.unscaledTime-focusTime)/.145f) : 0;
                Fill(r,chosen ? Press.Teal : new Color32(255,252,242,105));
                if(chosen)
                {
                    Fill(new Rect(x,r.y,5,54),Press.Coral);
                    Text(new Rect(x+293,r.y,67,54),"ENTER",13,Color.white,true,true);
                }
                Fill(new Rect(x,r.yMax-1,370,1),new Color32(8,108,113,87));
                Text(new Rect(x+24,r.y,45,54),Order[i],15,chosen ? new Color32(183,244,231,255) : Press.Teal,false,true);
                Text(new Rect(x+72+offset,r.y,210,54),choice.Text.TrimEnd(' ','›'),23,chosen ? Color.white : Press.Ink,false,true);
                if(GUI.Button(r,GUIContent.none,GUIStyle.none)&&focused&&!verify&&!checkInput)
                {
                    choice.Run();GUI.FocusControl(null);SyncCursor();GUIUtility.ExitGUI();
                }
            }
            Text(new Rect(x,715,460,34),"方向键  选择       Enter  确认",16,Press.Soft,false,true);
        }


        void DrawPage(Page page,float scale)
        {
            if(page.Title=="高中模拟器"){DrawCover(page,scale);return;}
            bool exam=page.Title=="九月诊断考";
            bool report=page.Caption.StartsWith("九月月报",StringComparison.Ordinal);
            float w=SheetWidth,width=w-2*Inset;
            MeasurePage(page,report,width);
            int rows=(page.Choices.Count+page.Columns-1)/page.Columns;
            float bodyGap=bodyHeight>0?17:0;
            float total=25+41+66+bodyHeight+bodyGap+(page.NameField?66:0)+
                rows*(buttonHeight+10)+25+7;
            float screenW=Screen.width/scale,screenH=Screen.height/scale;
            Fill(new Rect(720-screenW/2,405-screenH/2,screenW,screenH),new Color32(22,49,74,131));
            // Shrink exceptionally tall journals as a unit, with identical transformed hit tests.
            Matrix4x4 previous=GUI.matrix;
            if(total>780)GUIUtility.ScaleAroundPivot(Vector2.one*(780/total),new Vector2(720,405));
            float left=(1440-w)/2,top=(810-total)/2;
            Fill(new Rect(left,top+7,w,total-7),new Color32(19,51,79,83),4);
            Fill(new Rect(left,top,w,total-7),Press.Cream,4);
            Fill(new Rect(left,top,w,5),Press.Teal);
            float x=left+Inset,y=top+25;
            Text(new Rect(x,y,width-74,30),page.Caption,16,Press.Teal,false,true);
            Fill(new Rect(x+width-52,y+7,14,16),Press.Blue);
            Fill(new Rect(x+width-33,y+7,14,16),Press.Teal);
            Fill(new Rect(x+width-14,y+7,14,16),Press.Coral);
            Fill(new Rect(x,y+40,width,1),Press.Rule);
            y+=41;
            Text(new Rect(x,y+7,width,54),
                page.Title,36,Press.Ink,false,true);
            y+=66;
            if(report)
            {
                for(int i=0;i<reportLines.Length;i++)
                {
                    bool advice=i==reportLines.Length-1;
                    if(advice)y+=5;
                    float h=reportHeights[i];
                    if(advice||i%2==0)
                        Fill(new Rect(x,y,width,h),advice?new Color32(220,240,231,255):new Color32(241,244,238,255),5);
                    Text(new Rect(x+12,y,width-24,h),reportLines[i],18,advice?Press.Teal:Press.Ink,false,i==1||advice);
                    y+=h;
                }
            }
            else
            {
                Text(new Rect(x,y,width,bodyHeight),page.Body,19,Press.Soft);
                y+=bodyHeight;
            }
            y+=bodyGap;
            if(page.NameField)
            {
                if(nameStyle==null)
                {
                    nameStyle=new GUIStyle(GUI.skin.textField)
                    {
                        font=font,fontSize=23,alignment=TextAnchor.MiddleLeft,
                        padding=new RectOffset(12,12,0,0),richText=false
                    };
                    nameStyle.normal.background=nameStyle.hover.background=nameStyle.focused.background=nameStyle.active.background=null;
                    nameStyle.normal.textColor=nameStyle.hover.textColor=nameStyle.focused.textColor=nameStyle.active.textColor=Press.Ink;
                }
                Fill(new Rect(x,y,width,52),Press.Teal,4);
                Fill(new Rect(x+1,y+1,width-2,48),Color.white,3);
                Color oldCursor=GUI.skin.settings.cursorColor;
                GUI.skin.settings.cursorColor=Press.Ink;
                ui.Setup.Name=GUI.TextField(new Rect(x,y,width,50),ui.Setup.Name,10,nameStyle);
                GUI.skin.settings.cursorColor=oldCursor;
                y+=66;
            }
            DrawChoices(page,exam,x,y+5,width);
            GUI.matrix=previous;
        }

        void OnGUI()
        {
            float scale=Mathf.Min(Screen.width/1440f,Screen.height/810f);
            if(scale<=0||ui==null)return;
            Matrix4x4 previous=GUI.matrix;
            GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1440*scale)/2,(Screen.height-810*scale)/2,0),
                Quaternion.identity,Vector3.one*scale);
            try
            {
                if(ui.Current==null)DrawHud(scale);else DrawPage(ui.Current,scale);
                if(messageTime>0)
                {
                    float width=Mathf.Min(400,TextWidth(toast,17,true)+38);
                    float height=Mathf.Max(44,TextHeight(toast,width-32,17,true)+16);
                    Fill(new Rect(778-width/2,12,width,height),new Color32(26,65,89,242),10);
                    Text(new Rect(794-width/2,12,width-32,height),toast,17,Color.white,true,true);
                }
            }
            finally { GUI.matrix=previous; }
        }
    }
}
