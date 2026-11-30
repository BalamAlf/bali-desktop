using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace BaliDesktop
{
    enum RoomLight { Morning, Afternoon, Night }

    sealed class LivingRoomArt : FrameworkElement
    {
        public const double SceneWidth=620, SceneHeight=365;
        readonly Dictionary<RoomLight,DrawingGroup> scenes=new Dictionary<RoomLight,DrawingGroup>();
        RoomLight previous,current;
        double blend=1;
        readonly Dictionary<string,Brush> colors=new Dictionary<string,Brush>();
        public static RoomLight AtHour(int hour)
        {return hour>=6 && hour<12?RoomLight.Morning:hour>=12 && hour<19?RoomLight.Afternoon:RoomLight.Night;}
        public static Point Floor(double x,double y,double z=0)
        {return new Point(310+255*(x-y),139+96*(x+y)-z);}
        public void Illuminate(RoomLight old,RoomLight next,double mix)
        {
            if(old==previous && next==current && blend==mix)return;
            previous=old;current=next;blend=mix;InvalidateVisual();
        }
        protected override void OnRender(DrawingContext dc)
        {
            dc.DrawDrawing(Scene(blend<1?previous:current));
            if(blend<1 && previous!=current)
            {dc.PushOpacity(blend);dc.DrawDrawing(Scene(current));dc.Pop();}
        }
        DrawingGroup Scene(RoomLight light)
        {
            DrawingGroup group;
            if(scenes.TryGetValue(light,out group))return group;
            group=new DrawingGroup();
            using(var dc=group.Open())DrawRoom(dc,light);
            group.Freeze();scenes.Add(light,group);return group;
        }
        Brush Color(string hex)
        {
            Brush result;
            if(!colors.TryGetValue(hex,out result))
            {result=new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));result.Freeze();colors.Add(hex,result);}
            return result;
        }
        void Shape(DrawingContext dc,string color,params Point[] points)
        {
            var figure=new StreamGeometry();
            using(var c=figure.Open()){c.BeginFigure(points[0],true,true);c.PolyLineTo(new ArraySegment<Point>(points,1,points.Length-1),true,false);}
            dc.DrawGeometry(Color(color),null,figure);
        }
        void Line(DrawingContext dc,string color,double width,Point a,Point b)
        {dc.DrawLine(new Pen(Color(color),width),a,b);}
        void Panel(DrawingContext dc,string color,double x,double y,double w,double h,double r=0)
        {dc.DrawRoundedRectangle(Color(color),null,new Rect(x,y,w,h),r,r);}
        void Dot(DrawingContext dc,string color,double x,double y,double rx,double ry)
        {dc.DrawEllipse(Color(color),null,new Point(x,y),rx,ry);}
        void Glow(DrawingContext dc,string color,double x,double y,double rx,double ry)
        {
            var glow=new RadialGradientBrush((System.Windows.Media.Color)ColorConverter.ConvertFromString(color),Colors.Transparent);
            dc.DrawEllipse(glow,null,new Point(x,y),rx,ry);
        }
        void Slab(DrawingContext dc,string color,double x,double y,double w,double d,double z=0)
        {Shape(dc,color,Floor(x,y,z),Floor(x+w,y,z),Floor(x+w,y+d,z),Floor(x,y+d,z));}
        void Box(DrawingContext dc,double x,double y,double w,double d,double z,double h,string top,string front,string side)
        {
            Shape(dc,front,Floor(x+w,y,z+h),Floor(x+w,y+d,z+h),Floor(x+w,y+d,z),Floor(x+w,y,z));
            Shape(dc,side,Floor(x,y+d,z+h),Floor(x+w,y+d,z+h),Floor(x+w,y+d,z),Floor(x,y+d,z));
            Slab(dc,top,x,y,w,d,z+h);
        }
        void WindowQuad(DrawingContext dc,string fill,double t,double span,double top,double bottom)
        {Shape(dc,fill,Floor(0,t,top),Floor(0,t+span,top),Floor(0,t+span,bottom),Floor(0,t,bottom));}
        void DrawRoom(DrawingContext dc,RoomLight phase)
        {
            bool night=phase==RoomLight.Night, morning=phase==RoomLight.Morning;
            var backdrop=new LinearGradientBrush((Color)ColorConverter.ConvertFromString(night?"#0B1726":"#142C43"),
                (Color)ColorConverter.ConvertFromString(night?"#142335":"#0C1A28"),90);
            dc.DrawRoundedRectangle(backdrop,null,new Rect(0,0,SceneWidth,SceneHeight),16,16);
            Dot(dc,"#6030719A",310,243,270,101);
            Box(dc,0,0,1,1,-13,13,night?"#334052":"#465D70","#17283B","#263B4F");
            Shape(dc,night?"#232C44":"#335568",Floor(0,0),Floor(0,1),Floor(0,1,110),Floor(0,0,110));
            Shape(dc,night?"#30324A":"#425872",Floor(0,0),Floor(1,0),Floor(1,0,110),Floor(0,0,110));
            Line(dc,"#6685A2",2,Floor(0,1,110),Floor(0,0,110));
            Line(dc,"#8196AB",2,Floor(0,0,110),Floor(1,0,110));
            for(int i=1;i<9;i++)
            {
                double n=i*.112;
                Line(dc,"#30415D78",1,Floor(n,0),Floor(n,1));
                Line(dc,"#30415D78",1,Floor(0,n),Floor(1,n));
            }
            Line(dc,"#6992AC",2,Floor(0,1,5),Floor(0,0,5));
            Line(dc,"#527D97",2,Floor(0,0,5),Floor(1,0,5));
            for(int i=1;i<5;i++)
                Line(dc,"#3851697C",1,Floor(i*.2,0,109),Floor(i*.2,0,11));
            WindowQuad(dc,"#132437",.19,.61,96,34);
            WindowQuad(dc,night?"#182749":morning?"#88BEC9":"#AD937E",.208,.574,92,38);
            WindowQuad(dc,night?"#365175":"#5C8C9F",.208,.574,56,38);
            var sun=Floor(0,.38,73);
            Dot(dc,night?"#D7DFE8":"#FAD7A6",sun.X,sun.Y,night?7:9,night?8:10);
            for(int i=0;i<9;i++)
            {
                var a=Floor(0,.22+i*.06,40+((i*7)%17));
                Shape(dc,night?"#222E55":"#547284",a,new Point(a.X-11,a.Y+4),new Point(a.X-11,a.Y+13),new Point(a.X,a.Y+9));
                if(night){var b=Floor(0,.24+i*.06,64+((i*11)%24));Dot(dc,"#B3D1DD",b.X,b.Y,1,1);}
            }
            Line(dc,"#264761",3,Floor(0,.48,92),Floor(0,.48,38));
            Line(dc,"#385C73",2,Floor(0,.21,62),Floor(0,.78,62));
            Line(dc,"#6A95A2",4,Floor(0,.19,34),Floor(0,.80,34));
            Shape(dc,night?"#183A739B":"#30FAD8A3",Floor(.03,.23),Floor(.03,.75),Floor(.47,.89),Floor(.42,.37));
            if(!night)Shape(dc,"#21F5E6AB",Floor(.06,.25),Floor(.06,.68),Floor(.33,.78),Floor(.30,.33));

            // A framed print and cabinet behind the workstation.
            Shape(dc,"#1C293D",Floor(.48,0,92),Floor(.64,0,92),Floor(.64,0,60),Floor(.48,0,60));
            Shape(dc,"#7795A1",Floor(.498,0,87),Floor(.622,0,87),Floor(.622,0,66),Floor(.498,0,66));
            Line(dc,"#D9AB7C",2,Floor(.51,0,72),Floor(.60,0,83));
            Box(dc,.79,.08,.13,.18,0,38,"#5E7182","#303C58","#485A70");
            Line(dc,"#C2A184",2,Floor(.81,.261,25),Floor(.88,.261,25));
            Plant(dc,.87,.14,38);
            Plant(dc,.11,.14,0);

            // Bed, quilt and pillow.
            var bedShade=Floor(.27,.71);
            Glow(dc,"#94131828",bedShade.X,bedShade.Y+13,86,32);
            Box(dc,.12,.56,.29,.31,0,13,"#526173","#263449","#384456");
            Box(dc,.12,.56,.29,.065,8,27,"#637389","#33425A","#445773");
            Box(dc,.135,.63,.26,.21,13,9,"#C4ADAB","#617186","#88949C");
            Box(dc,.143,.72,.246,.112,22,3,night?"#877893":"#A98898","#766980","#BC9BA0");
            Line(dc,"#E3C2B7",2,Floor(.15,.747,25),Floor(.386,.747,25));
            for(int i=0;i<5;i++)Line(dc,"#53F1D3CA",.9,Floor(.16+i*.044,.76,25),Floor(.16+i*.044,.816,25));
            Box(dc,.16,.637,.105,.062,22,5,"#DED0C9","#9B9BA9","#B4AEB4");
            Box(dc,.30,.637,.07,.062,22,5,"#B3B5C9","#748296","#A1A7B9");

            // PC, keyboard and chair.
            var deskShade=Floor(.58,.24);
            Glow(dc,"#88101828",deskShade.X,deskShade.Y+12,67,30);
            Box(dc,.44,.16,.033,.13,0,25,"#516879","#303A4C","#5B616D");
            Box(dc,.68,.16,.043,.14,0,25,"#546477","#374355","#646C77");
            Box(dc,.43,.15,.30,.16,25,4,"#AD8C7C","#574E59","#70606A");
            Box(dc,.442,.176,.039,.061,29,4,"#C6B39C","#867F84","#9C8C83");
            Box(dc,.485,.162,.182,.075,29,4,"#30485E","#243448","#435569");
            Shape(dc,"#132335",Floor(.485,.199,57),Floor(.665,.199,57),Floor(.665,.199,35),Floor(.485,.199,35));
            Shape(dc,night?"#487FA3":"#5DA2B7",Floor(.496,.201,53),Floor(.655,.201,53),Floor(.655,.201,39),Floor(.496,.201,39));
            if(night)
            {
                var screen=Floor(.58,.204,46);
                Glow(dc,"#6064BDE6",screen.X,screen.Y,44,29);
            }
            Line(dc,"#B8F4F0",2,Floor(.515,.202,47),Floor(.60,.202,47));
            Line(dc,"#80D4E5",2,Floor(.515,.202,43),Floor(.555,.202,43));
            Slab(dc,"#A3ABB3",.51,.25,.105,.042,30);
            Box(dc,.56,.345,.092,.09,0,13,"#688F9B","#263C55","#48697D");
            Box(dc,.56,.413,.092,.022,12,11,"#6E8F9C","#344F67","#48697D");

            // Rug, controller, and feeding and charging dock.
            Slab(dc,"#374B68",.49,.53,.32,.39);
            Slab(dc,night?"#565071":"#665976",.51,.55,.28,.35,1);
            for(int i=1;i<6;i++)Line(dc,"#826B8B",.8,Floor(.52,.55+i*.051,1),Floor(.78,.55+i*.051,1));
            Box(dc,.60,.78,.15,.075,1,10,"#8D748C","#3B3F58","#625773");
            var pad=Floor(.675,.818,12);
            Line(dc,"#DEBEAE",2,new Point(pad.X-8,pad.Y),new Point(pad.X-2,pad.Y));
            Dot(dc,"#DCC1C0",pad.X+4,pad.Y,1.8,1.8);
            Box(dc,.81,.48,.15,.23,0,12,"#718F9B","#324861","#586B82");
            Box(dc,.831,.52,.10,.061,12,6,"#496680","#274BB2","#374F6F");
            var feed=Floor(.886,.548,20);
            Dot(dc,"#B6E2D3",feed.X,feed.Y,10,5);
            Dot(dc,"#36596A",feed.X,feed.Y,6,2.6);
            if(night)Glow(dc,"#6590EADC",feed.X,feed.Y+4,29,16);
            Line(dc,"#99E6DD",2,Floor(.84,.665,14),Floor(.925,.665,14));
            Plant(dc,.88,.864,0);

            // Pendant and wall lighting.
            var lamp=Floor(.77,0,83);
            Line(dc,"#526679",1,new Point(lamp.X,lamp.Y-28),lamp);
            Glow(dc,night?"#B5D7A174":"#54EFC39C",lamp.X,lamp.Y+24,59,61);
            Panel(dc,"#F1CA9F",lamp.X-9,lamp.Y-1,18,4,2);
            Line(dc,night?"#EBA272":"#DEBB9B",2,Floor(.69,0,39),Floor(.90,0,39));
        }
        void Plant(DrawingContext dc,double x,double y,double z)
        {
            Box(dc,x-.027,y-.027,.054,.054,z,10,"#CCA691","#645A70","#917982");
            var s=Floor(x,y,z+10);
            Line(dc,"#426F6A",2,s,new Point(s.X,s.Y-22));
            Shape(dc,"#3F826F",s,new Point(s.X-15,s.Y-12),new Point(s.X-17,s.Y-21),new Point(s.X-5,s.Y-17));
            Shape(dc,"#78A58B",s,new Point(s.X+9,s.Y-21),new Point(s.X+17,s.Y-24),new Point(s.X+9,s.Y-12));
            Shape(dc,"#5B967D",s,new Point(s.X-4,s.Y-27),new Point(s.X+3,s.Y-30),new Point(s.X+6,s.Y-20));
        }
    }
}
