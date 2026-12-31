using System;
using System.IO;
using System.Xml;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Globalization;
using System.Linq;

namespace HighSchoolSimulator.Windows
{
    // The project and standalone player use the same two registered font faces and SVGs.
    internal static class SchoolType
    {
        internal static readonly string Root = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
            Directory.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Assets","fonts")) ? "Assets" : "../Assets"));
        public static readonly FontFamily Family = OpenFont();
        public static readonly BitmapSource Cover=ReadArtwork(@"art\september_sky.jpg",1920,1080);
        internal static BitmapSource ReadArtwork(string relative,int width,int height)
        {
            using(var stream=File.OpenRead(Path.Combine(Root,relative)))
            {
                var image=BitmapFrame.Create(stream,BitmapCreateOptions.PreservePixelFormat|BitmapCreateOptions.IgnoreColorProfile,BitmapCacheOption.OnLoad);
                if(image.PixelWidth!=width || image.PixelHeight!=height)
                    throw new InvalidDataException("图片尺寸与登记不符 "+relative);
                image.Freeze();
                return image;
            }
        }
        static FontFamily OpenFont()
        {
            var fonts = new Uri(Path.Combine(Root,@"fonts\noto_sans_sc")+Path.DirectorySeparatorChar);
            var regular = new GlyphTypeface(new Uri(fonts,"noto_sans_sc_regular.ttf"));
            var bold = new GlyphTypeface(new Uri(fonts,"noto_sans_sc_bold.ttf"));
            foreach(var face in new[]{regular,bold})
                foreach(char c in "梧湾高中九月学期诊断卷")
                    if(!face.CharacterToGlyphMap.ContainsKey(c))
                        throw new InvalidDataException("Noto Sans SC 缺少校名或界面汉字。");
            var family = new FontFamily(fonts,"./#Noto Sans SC");
            foreach(var weight in new[]{FontWeights.Normal,FontWeights.Bold})
            {
                var face = new Typeface(family,FontStyles.Normal,weight,FontStretches.Normal);
                if(!face.TryGetGlyphTypeface(out var glyph) ||
                    !glyph.FontUri.LocalPath.StartsWith(fonts.LocalPath,StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("无法从项目的 Assets/fonts 加载 Noto Sans SC。");
            }
            return family;
        }

        static readonly DrawingGroup[] Icons = { Load("hud_calendar.svg"), Load("hud_clock.svg") };
        static DrawingGroup Load(string filename)
        {
            var drawing = new DrawingGroup();
            using(var dc=drawing.Open())
            using(var xml=XmlReader.Create(Path.Combine(Root,"icons","hud",filename),
                new XmlReaderSettings { DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=4096 }))
            {
                var pen = new Pen(Brushes.White,2) { StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round };
                double A(string name)=>double.Parse(xml.GetAttribute(name),CultureInfo.InvariantCulture);
                dc.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,24,24));
                while(xml.Read())
                {
                    if(xml.NodeType!=XmlNodeType.Element)continue;
                    switch(xml.LocalName)
                    {
                        case "svg":break;
                        case "circle":dc.DrawEllipse(null,pen,new Point(A("cx"),A("cy")),A("r"),A("r"));break;
                        case "rect":dc.DrawRoundedRectangle(null,pen,new Rect(A("x"),A("y"),A("width"),A("height")),A("rx"),A("rx"));break;
                        case "path":dc.DrawGeometry(null,pen,Geometry.Parse(xml.GetAttribute("d")));break;
                        default:throw new InvalidDataException("未经支持的图标元素");
                    }
                }
            }
            drawing.Freeze();return drawing;
        }
        public static FrameworkElement Icon(bool clock,double size,Brush brush) =>
            new Border { Width=size,Height=size,Background=brush,OpacityMask=new DrawingBrush(Icons[clock?1:0]) };

        // Each sign occupies one strip. Use the physical sign's aspect ratio so strokes stay square in perspective.
        public const int AtlasSize=2048, Strip=132;
        public static byte[] Lettering()
        {
            if(SchoolView.Signs.Length*Strip>AtlasSize)
                throw new InvalidDataException("标牌数量超过图集容量。");
            var visual=new DrawingVisual();
            var face=new Typeface(Family,FontStyles.Normal,FontWeights.Bold,FontStretches.Normal);
            using(var dc=visual.RenderOpen())
            {
                int i=0;
                foreach(var s in SchoolView.Signs)
                {
                    double width=s.Width/s.Height * (Strip-4);
                    if(width>AtlasSize)throw new InvalidDataException("标牌宽度超过图集容量。");
                    var caption=new FormattedText(s.Text,CultureInfo.GetCultureInfo("zh-CN"),
                        FlowDirection.LeftToRight,face,Math.Min((Strip-4)*.69,width/(s.Text.Length+1)),Brushes.White,1);
                    dc.DrawText(caption,new Point((width-caption.Width)/2,Strip*i+(Strip-caption.Height)/2));
                    i++;
                }
            }
            var target=new RenderTargetBitmap(AtlasSize,AtlasSize,96,96,PixelFormats.Pbgra32);
            target.Render(visual);
            var pixels=new byte[AtlasSize*AtlasSize*4];
            target.CopyPixels(pixels,AtlasSize*4,0);
            return pixels;
        }
    }
}
