using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Collections.Generic;
using HighSchoolSimulator.Core;
using Page = HighSchoolSimulator.Core.Page;

namespace HighSchoolSimulator.Windows
{
    internal sealed class GameScreen : Grid,IDisposable
    {
        public readonly Interface Ui;
        public readonly ViewState State=new ViewState();
        readonly SchoolView view=new SchoolView();
        readonly Image openingArt=new Image {Source=SchoolType.Cover,Stretch=Stretch.UniformToFill,
                                              IsHitTestVisible=false,ClipToBounds=true};
        readonly Grid overlay=new Grid{Width=1440,Height=810};
        TextBlock date,clock,goal,status,notice,prompt,counter;
        Border toast;
        readonly HashSet<Key> keys=new HashSet<Key>();
        readonly DesktopLook look=new DesktopLook();
        int revision=-1;
        double timer;
        string displayed="";
        readonly Dictionary<string,Brush> brushes=new Dictionary<string,Brush>();
        Brush B(string hex)
        {
            if(!brushes.TryGetValue(hex,out var brush))
            {
                brush=new SolidColorBrush((Color)ColorConverter.ConvertFromString("#"+hex));brush.Freeze();brushes.Add(hex,brush);
            }
            return brush;
        }
        const string Ink="173653", InkSoft="425F70", Teal="086C71", Blue="255683",
            Coral="EE745E", Paper="FFFCF3", Foam="E8F2F0", Line="C3D9D6", Snow="FFFFFF";
        const double SheetWidth=848, Inset=36;
        TextBlock Label(string line,double size,string color,bool strong=false)
        {
            return new TextBlock
            {
                Text=line, FontFamily=SchoolType.Family, FontSize=size, Foreground=B(color),
                FontWeight=strong?FontWeights.Bold:FontWeights.Normal,
                TextWrapping=TextWrapping.Wrap, LineHeight=size*1.5,
                LineStackingStrategy=LineStackingStrategy.BlockLineHeight,
                VerticalAlignment=VerticalAlignment.Center
            };
        }

        // Unbounded width is used only for decorative rules, never for multiline text.
        Border Rule(string color,double height,double width=double.NaN)
            => new Border{Width=width,Height=height,Background=B(color),IsHitTestVisible=false};

        Border Panel(UIElement child,string bg,double radius,double xPad,double yPad)
            => new Border{Child=child,Background=B(bg),CornerRadius=new CornerRadius(radius),
                Padding=new Thickness(xPad,yPad,xPad,yPad)};

        void Place(UIElement item, HorizontalAlignment x,VerticalAlignment y,Thickness margin)
        {
            var element=(FrameworkElement)item;
            element.HorizontalAlignment=x;
            element.VerticalAlignment=y;
            element.Margin=margin;
            overlay.Children.Add(element);
        }

        Grid WithIcon(TextBlock text,bool isClock,string color)
        {
            var row=new Grid();
            var icon=SchoolType.Icon(isClock,24,B(color));
            icon.HorizontalAlignment=HorizontalAlignment.Left;
            icon.VerticalAlignment=VerticalAlignment.Center;
            text.Margin=new Thickness(36,0,0,0);
            row.Children.Add(icon);row.Children.Add(text);
            return row;
        }

        public GameScreen(Interface ui)
        {
            Ui=ui;
            Focusable=true;
            TextElementSetup();
            // Menus own Tab traversal. In the first-person view Tab still opens the map.
            KeyboardNavigation.SetTabNavigation(overlay,KeyboardNavigationMode.Cycle);
            ClipToBounds=true;
            Children.Add(view);
            RenderOptions.SetBitmapScalingMode(openingArt,BitmapScalingMode.HighQuality);
            Children.Add(openingArt);
            Children.Add(new Viewbox{Child=overlay,Stretch=Stretch.Uniform});
            PreviewKeyDown+=(sender,e)=>{
                if(e.Key==Key.Tab && Ui.Current!=null)return;
                if(selectCover!=null && Ui.Current!=null && CoverKey(e.Key,e.IsRepeat))
                {e.Handled=true;return;}
                if(Keyboard.FocusedElement is TextBox && e.Key!=Key.Escape&&e.Key!=Key.Enter)return;
                if(e.Key==Key.Enter&&Keyboard.FocusedElement is TextBox){Focus();e.Handled=true;return;}
                if(e.Key==Key.Space && Ui.Active)
                {
                    e.Handled=true;
                    if(!e.IsRepeat)Frame(0,true);
                    return;
                }
                if(e.IsRepeat)return;
                keys.Add(e.Key);
                Ui.Key(e.Key==Key.Escape?"Esc":e.Key.ToString());
                if(e.Key==Key.Tab||e.Key==Key.F5||e.Key==Key.F9||e.Key==Key.Escape)e.Handled=true;
                Frame(0);
            };
            PreviewKeyUp+=(sender,e)=>keys.Remove(e.Key);
            Unloaded+=(sender,e)=>ReleaseKeys();
            Frame(0);
        }
        void TextElementSetup()
        {
            System.Windows.Documents.TextElement.SetFontFamily(this,SchoolType.Family);
            TextOptions.SetTextFormattingMode(this,TextFormattingMode.Ideal);
            TextOptions.SetTextRenderingMode(this,TextRenderingMode.Grayscale);
        }
        public string Adapter=>view.Adapter;
        public void Dispose(){ReleaseKeys();view.Dispose();}
        // Artist studies use a disposable camera, never the player's pose or save state.
        // Draw only the 3D background so preview lighting cannot be mistaken for live HUD data.
        internal FrameworkElement Study(int minute,string weather,double x,double z,double yaw,double pitch)
        {
            view.Draw(State,Ui,minute,weather,new SaveSnapshot {X=x,Z=z,Yaw=yaw,Pitch=pitch});
            return view;
        }
        public void ReleaseKeys(){keys.Clear();look.Release(this);}
        int Held(Key k)=>keys.Contains(k)?1:0;
        public void Frame(double dt,bool jumpPressed=false)
        {
            Ui.Tick(dt);
            State.Rebuild(Ui);
            if(revision!=Ui.Revision)keys.Clear();
            look.Read(this,Ui,dt>0,out double turn,out double tilt);
            State.Walk(Ui,Held(Key.D)-Held(Key.A),Held(Key.W)-Held(Key.S),
                turn+(Held(Key.Right)-Held(Key.Left))*dt*102,tilt+(Held(Key.Up)-Held(Key.Down))*dt*80,dt,Held(Key.LeftShift)+Held(Key.RightShift)>0,jumpPressed);
            bool opening=Ui.Current?.Title=="高中模拟器";
            if(!opening)view.Draw(State,Ui);
            if(revision!=Ui.Revision)
            {
                revision=Ui.Revision;
                openingArt.Visibility=opening?Visibility.Visible:Visibility.Collapsed;
                selectCover=null;
                overlay.Children.Clear();
                Fits=true;
                if(Ui.Current==null) Hud();else Menu(Ui.Current);
                counter=Label("",17,Snow,true);
                toast=Panel(counter,"F21A4159",10,19,9);
                toast.MaxWidth=400;
                Place(toast,HorizontalAlignment.Center,VerticalAlignment.Top,new Thickness(116,12,0,0));
                counter.TextAlignment=TextAlignment.Center;
            }
            if(Ui.Message!=""){displayed=Ui.Message;Ui.Message="";timer=3.4;}
            timer-=dt;
            toast.Visibility=timer>0?Visibility.Visible:Visibility.Collapsed;counter.Text=displayed;
            if(Ui.Active)
            {
                date.Text=Ui.DateLine;clock.Text=Ui.Game.Countdown;goal.Text=Ui.Game.Goal;
                status.Text=Ui.Status;notice.Text=Ui.S.Notice;prompt.Text=Ui.Prompt;
                notePanel.Visibility=string.IsNullOrWhiteSpace(notice.Text)?Visibility.Collapsed:Visibility.Visible;
            }
        }
        Border notePanel;
        void Hud()
        {
            string accent=Ui.S.Profile.Style=="赤橙"?"B74D37":Ui.S.Profile.Style=="海蓝"?Blue:Teal;
            var top=new StackPanel();
            top.Children.Add(WithIcon(date=Label("",21,Ink,true),false,accent));
            goal=Label("",17,InkSoft);
            goal.Margin=new Thickness(36,4,0,0);
            top.Children.Add(goal);
            var agenda=Panel(top,"F9FFFCF3",2,18,13);
            agenda.Background=Wash("FFFFFCF3","DBFFFCF3");
            // Reserve the widest date, weather and zone combination in the Noto bold face.
            agenda.Width=544;agenda.BorderBrush=B(accent);agenda.BorderThickness=new Thickness(6,0,0,0);
            Place(agenda,HorizontalAlignment.Left,VerticalAlignment.Top,new Thickness(30,26,0,0));
            clock=Label("",21,Snow,true);
            var countdown=Panel(WithIcon(clock,true,Snow),accent,2,21,12);
            countdown.Background=Wash(accent,Ink);
            countdown.BorderBrush=B("FFB17C");countdown.BorderThickness=new Thickness(0,0,5,0);
            Place(countdown,HorizontalAlignment.Right,VerticalAlignment.Top,new Thickness(0,26,30,0));

            var reticle=new Grid{Width=22,Height=22,IsHitTestVisible=false,Opacity=.85};
            reticle.Children.Add(Rule(Ink,5,22));reticle.Children.Add(Rule(Ink,22,5));
            reticle.Children.Add(Rule(Snow,2,20));reticle.Children.Add(Rule(Snow,20,2));
            overlay.Children.Add(reticle);

            // Stack upward from a fixed baseline so long notices cannot cover the prompt.
            var messages=new StackPanel{MaxWidth=940};
            notice=Label("",18,Snow,true);notice.TextAlignment=TextAlignment.Center;
            notePanel=Panel(notice,"D820435F",3,20,8);
            notePanel.HorizontalAlignment=HorizontalAlignment.Center;
            notePanel.Margin=new Thickness(0,0,0,8);
            messages.Children.Add(notePanel);
            prompt=Label("",19,Ink,true);prompt.TextAlignment=TextAlignment.Center;
            var interaction=Panel(prompt,"FAFFFCF3",3,25,11);
            interaction.HorizontalAlignment=HorizontalAlignment.Center;
            interaction.BorderBrush=B(Coral);interaction.BorderThickness=new Thickness(0,0,0,4);
            messages.Children.Add(interaction);
            Place(messages,HorizontalAlignment.Center,VerticalAlignment.Bottom,new Thickness(0,0,0,91));
            status=Label("",17,Snow,true);
            var foot=new Grid{Height=92,Background=new LinearGradientBrush(BColor("00132F4C"),BColor("ED102A44"),90)};
            Place(foot,HorizontalAlignment.Stretch,VerticalAlignment.Bottom,new Thickness(0));
            Place(Panel(status,"DC173653",2,17,10),HorizontalAlignment.Left,VerticalAlignment.Bottom,new Thickness(30,0,0,25));
            Place(Panel(Label("C 同学录     J 日记     F5 存档     Esc 菜单",17,Snow,true),"DC173653",2,17,10),
                HorizontalAlignment.Right,VerticalAlignment.Bottom,new Thickness(0,0,30,25));
        }

        Border Button(Option choice,bool answer)
        {
            var text=Label(choice.Text,18,choice.Primary?Snow:Ink,choice.Primary||answer);
            text.TextAlignment=TextAlignment.Center;
            var normal=B(choice.Primary?Teal:answer?"E0ECF7":Foam);
            var hover=B(choice.Primary?"08585E":"D5EAE5");
            var item=Panel(text,Paper,3,12,6);
            item.Background=normal;item.Margin=new Thickness(5);item.MinHeight=49;
            item.Cursor=Cursors.Hand;item.Focusable=true;
            KeyboardNavigation.SetIsTabStop(item,true);
            System.Windows.Automation.AutomationProperties.SetName(item,choice.Text);
            item.BorderThickness=new Thickness(2);
            void Highlight()
            {
                bool active=item.IsMouseOver||item.IsKeyboardFocusWithin;
                item.Background=active?hover:normal;
                item.BorderBrush=active?B(Coral):choice.Primary?normal:B(answer?"BFD6E8":Line);
            }
            item.MouseEnter+=(s,e)=>Highlight();item.MouseLeave+=(s,e)=>Highlight();
            item.IsKeyboardFocusWithinChanged+=(s,e)=>Highlight();
            Highlight();
            void Run(){Focus();Ui.Message="";choice.Run();Frame(0);}
            item.MouseLeftButtonUp+=(s,e)=>{if(item.IsMouseOver){e.Handled=true;Run();}};
            item.KeyDown+=(s,e)=>{if(e.Key==Key.Enter||e.Key==Key.Space){e.Handled=true;Run();}};
            return item;
        }

        // The three coloured printer's marks and the thin rules recur on every sheet.
        void Masthead(StackPanel box,Page page,bool report)
        {
            var row=new Grid{Height=30};
            var label=Label(page.Caption,16,Teal,true);
            label.Margin=new Thickness(0,0,74,0);row.Children.Add(label);
            var marks=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};
            foreach(string color in new[]{Blue,Teal,Coral})
            {
                var chip=Rule(color,16,14);chip.Margin=new Thickness(5,0,0,0);
                marks.Children.Add(chip);
            }
            row.Children.Add(marks);
            box.Children.Add(row);
            var rule=Rule(Line,1);rule.Margin=new Thickness(0,10,0,0);box.Children.Add(rule);
            var title=Label(page.Title,36,Ink,true);
            title.Margin=new Thickness(0,7,0,5);
            box.Children.Add(title);
            if(page.Body.Length==0)return;
            if(report)
            {
                string[] lines=page.Body.Split('\n');
                for(int i=0;i<lines.Length;i++)
                {
                    bool advice=i==lines.Length-1;
                    var line=Label(lines[i],18,advice?Teal:Ink,i==1||advice);
                    var entry=Panel(line,advice?"DCF0E7":i%2==0?"F1F4EE":Paper,5,12,6);
                    if(advice)entry.Margin=new Thickness(0,5,0,17);
                    box.Children.Add(entry);
                }
            }
            else
            {
                var body=Label(page.Body,19,InkSoft);
                body.Margin=new Thickness(0,0,0,17);box.Children.Add(body);
            }
        }

        public bool Fits {get;private set;}=true;
        void Menu(Page page)
        {
            if(page.Title=="高中模拟器"){Cover(page);return;}
            bool exam=page.Title=="九月诊断考";
            bool report=page.Caption.StartsWith("九月月报",StringComparison.Ordinal);
            var shade=Wash("A80F3352","7915314A");
            overlay.Children.Add(new Border{Background=shade});
            var box=new StackPanel();
            Masthead(box,page,report);
            if(page.NameField)
            {
                var name=new TextBox{Text=Ui.Setup.Name,FontFamily=SchoolType.Family,FontSize=23,MaxLength=10,Padding=new Thickness(12,7,12,7),
                    Margin=new Thickness(0,0,0,14),Foreground=B(Ink),Background=B(Snow),
                    BorderBrush=B(Teal),BorderThickness=new Thickness(1,1,1,3)};
                System.Windows.Automation.AutomationProperties.SetName(name,"角色姓名");
                name.TextChanged+=(s,e)=>Ui.Setup.Name=name.Text;box.Children.Add(name);
            }
            var grid=new UniformGrid{Columns=page.Columns,Margin=new Thickness(-5,0,-5,0)};
            for(int i=0;i<page.Choices.Count;i++)
                grid.Children.Add(Button(page.Choices[i],exam && i<4));
            box.Children.Add(grid);
            var panel=Panel(box,Paper,4,Inset,25);
            panel.BorderThickness=new Thickness(0,5,0,0);
            panel.BorderBrush=Wash(Teal,"24A8A3");
            panel.Width=SheetWidth;
            var shadow=Panel(panel,"5313334F",4,0,0);
            shadow.Padding=new Thickness(0,0,0,7);
            shadow.Measure(new Size(900,double.PositiveInfinity));
            Fits=shadow.DesiredSize.Height<=780;
            if(!Fits)
            {
                double ratio=780/shadow.DesiredSize.Height;
                shadow.LayoutTransform=new ScaleTransform(ratio,ratio);
            }
            Place(shadow,HorizontalAlignment.Center,VerticalAlignment.Center,new Thickness(0));
        }
        static Brush Wash(string from,string to)
        {
            var paint=new LinearGradientBrush(BColor(from),BColor(to),0);
            paint.Freeze();
            return paint;
        }

        // Keep selectors and targets in the same order as the save-dependent option list.
        int selected;
        Action<int> selectCover;
        bool CoverKey(Key key,bool repeat)
        {
            if(key==Key.Enter || key==Key.Space)
            {
                if(!repeat)ActivateCover(selected);
                return true;
            }
            if(key!=Key.Up && key!=Key.Down)return false;
            int count=Ui.Current.Choices.Count;
            int target=(selected+(key==Key.Up?-1:1)+count)%count;
            selectCover(target);
            return true;
        }
        void ActivateCover(int index)
        {
            Focus();Ui.Message="";
            Ui.Current.Choices[index].Run();
            Frame(0);
        }
        void Cover(Page page)
        {
            // Warm sunlight behind type, clear air on the right of the illustration.
            var haze=new LinearGradientBrush{StartPoint=new Point(0,.35),EndPoint=new Point(.58,.49)};
            haze.GradientStops.Add(new GradientStop(BColor("FFFFFCF0"),0));
            haze.GradientStops.Add(new GradientStop(BColor("F3FFFDF4"),.35));
            haze.GradientStops.Add(new GradientStop(BColor("B3FFFDF4"),.60));
            haze.GradientStops.Add(new GradientStop(BColor("00FFFDF4"),1));
            overlay.Children.Add(new Border{Background=haze,IsHitTestVisible=false});
            void At(FrameworkElement item,double x,double y) =>
                Place(item,HorizontalAlignment.Left,VerticalAlignment.Top,new Thickness(x,y,0,0));
            const double left=94;
            At(Rule(Coral,4,39),left,88);
            At(Label(page.Caption,16,Teal,true),left+54,77);
            At(Label(page.Title,82,Ink,true),left-5,101);
            At(Label("S E P T E M B E R    /    梧 湾  ·  九 月",16,Teal,true),left+1,230);
            At(Label(page.Body,18,InkSoft),left,281);

            var list=new StackPanel{Width=370};
            var onSelect=new List<Action<bool>>();
            selected=-1;
            selectCover=index=>{
                if(index==selected)return;
                int before=selected;selected=index;
                if(before>=0)onSelect[before](false);
                onSelect[index](true);
            };
            for(int i=0;i<page.Choices.Count;i++)
            {
                int index=i;
                var choice=page.Choices[i];
                var row=new Grid{Height=54};
                var item=new Border{Child=row,Focusable=true,Cursor=Cursors.Hand,Margin=new Thickness(0,0,0,6)};
                KeyboardNavigation.SetIsTabStop(item,true);
                System.Windows.Automation.AutomationProperties.SetName(item,choice.Text);
                var accentLine=Rule(Coral,54,5);accentLine.HorizontalAlignment=HorizontalAlignment.Left;
                row.Children.Add(accentLine);
                var number=Label((i+1).ToString("D2"),15,Teal,true);
                number.Margin=new Thickness(24,0,0,0);row.Children.Add(number);
                var text=Label(choice.Text.TrimEnd(' ','›'),23,Ink,true);
                text.Margin=new Thickness(72,0,0,0);row.Children.Add(text);
                var slide=new TranslateTransform();
                text.RenderTransform=slide;
                var enter=Label("ENTER",13,Paper,true);
                enter.HorizontalAlignment=HorizontalAlignment.Right;
                enter.Margin=new Thickness(0,0,26,0);row.Children.Add(enter);
                var stripe=Rule("4D086C71",1);
                stripe.VerticalAlignment=VerticalAlignment.Bottom;row.Children.Add(stripe);
                var selectedPaint=Wash("09676E","11848B");
                onSelect.Add(active=>{
                    item.Background=active?selectedPaint:B("43FFFCF3");
                    text.Foreground=B(active?Snow:Ink);
                    number.Foreground=B(active?"B7F4E7":Teal);
                    enter.Visibility=accentLine.Visibility=active?Visibility.Visible:Visibility.Hidden;
                    if(IsLoaded && SystemParameters.ClientAreaAnimation)
                        slide.BeginAnimation(TranslateTransform.XProperty,
                            new DoubleAnimation(active?9:0,TimeSpan.FromMilliseconds(145))
                            {EasingFunction=new QuadraticEase{EasingMode=EasingMode.EaseOut}});
                    else slide.X=active?9:0;
                });
                item.MouseEnter+=(s,e)=>selectCover(index);
                item.GotKeyboardFocus+=(s,e)=>selectCover(index);
                item.MouseLeftButtonDown+=(s,e)=>{e.Handled=true;item.Focus();item.CaptureMouse();};
                item.MouseLeftButtonUp+=(s,e)=>{
                    if(!item.IsMouseCaptured)return;
                    e.Handled=true;
                    var pos=e.GetPosition(item);
                    item.ReleaseMouseCapture();
                    if(new Rect(item.RenderSize).Contains(pos))ActivateCover(index);
                };
                list.Children.Add(item);
                onSelect[i](false);
            }
            selectCover(0);
            list.Measure(new Size(370,double.PositiveInfinity));
            Fits=378+list.DesiredSize.Height<=704;
            At(list,left,378);
            At(Label("方向键  选择       Enter  确认",16,InkSoft,true),left,721);
        }
        static Color BColor(string value)=>(Color)ColorConverter.ConvertFromString("#"+value);
    }
}

