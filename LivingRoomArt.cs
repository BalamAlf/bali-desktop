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
        readonly int[] variants=new int[9];
        RoomLight previous,current;
        double blend=1;
        RoomStudy study;
        public RoomStudy Study {get{return study;}set{if(study!=value){study=value;scenes.Clear();InvalidateVisual();}}}
        readonly Dictionary<string,Brush> colors=new Dictionary<string,Brush>();
        public void SetDesign(PetRoomDesign design)
        {
            bool changed=false;
            for(int i=0;i<variants.Length;i++)
            {
                changed|=variants[i]!=design.Room[i];
                variants[i]=design.Room[i];
            }
            if(changed){scenes.Clear();InvalidateVisual();}
        }
        int At(RoomSlot slot){return variants[(int)slot];}
        string Finish(RoomSlot slot,string original,string alternate){return At(slot)==1?alternate:original;}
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
            using(var dc=group.Open()){
                if(study==RoomStudy.Taller)DrawRoom(dc,light);
                else{
                    var rect=new Rect(0,0,SceneWidth,SceneHeight);
                    dc.DrawImage(RoomPlates.Get(study),rect);
                    if(light!=RoomLight.Morning)dc.DrawRectangle(Color(light==RoomLight.Night?"#44152452":"#119A5420"),null,rect);
                }
            }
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
        void RightWall(DrawingContext dc,string fill,double x,double width,double top,double bottom)
        {Shape(dc,fill,Floor(x,0,top),Floor(x+width,0,top),Floor(x+width,0,bottom),Floor(x,0,bottom));}
        void Pipe(DrawingContext dc,params Point[] points)
        {
            for(int i=1;i<points.Length;i++)Line(dc,"#291D21",10,points[i-1],points[i]);
            for(int i=1;i<points.Length;i++)Line(dc,"#A16B49",5,points[i-1],points[i]);
            for(int i=1;i<points.Length;i++)Line(dc,"#49F3BA7F",1,points[i-1]+new Vector(0,-1),points[i]+new Vector(0,-1));
        }
        void StonePier(DrawingContext dc,double x,double y,double w,double d,double height)
        {
            Box(dc,x,y,w,d,0,height,"#6B5A46","#382D2B","#51423A");
            for(int z=18;z<height;z+=19)
            {
                Line(dc,"#302625",1.6,Floor(x,y+d,z),Floor(x+w,y+d,z));
                Line(dc,"#77604B",.9,Floor(x,y+d,z+2),Floor(x+w,y+d,z+2));
                Line(dc,"#251E20",1.4,Floor(x+w,y+d,z),Floor(x+w,y,z));
            }
            Box(dc,x-.007,y-.007,w+.014,d+.014,height,4,"#827058","#423434","#55473B");
        }
        void Bookcase(DrawingContext dc)
        {
            Box(dc,.20,.065,.16,.065,0,76,Finish(RoomSlot.Estanteria,"#9C6342","#A4554A"),"#4D3229",Finish(RoomSlot.Estanteria,"#71432D","#753A35"));
            var bookColors=new[]{"#BBC196","#9A5550","#5E8982","#B88756","#746779"};
            foreach(int height in new[]{16,36,56})
            {
                Slab(dc,"#3E2925",.213,.127,.135,.005,height+15);
                for(int j=0;j<6;j++)
                {
                    double x=.212+j*.022;
                    Box(dc,x,.115,.015,.018,height-1,8+(j*5)%8,bookColors[(j+height)%5],"#58463B",bookColors[(j+height)%5]);
                }
                Box(dc,.203,.104,.153,.028,height-3,3,"#B37B50","#5C3A2A","#895635");
            }
            Box(dc,.19,.057,.18,.08,75,5,Finish(RoomSlot.Estanteria,"#BD8054","#CF8071"),"#553527",Finish(RoomSlot.Estanteria,"#99603E","#954B40"));
        }
        void DrawRoom(DrawingContext dc,RoomLight phase)
        {
            bool night=phase==RoomLight.Night, morning=phase==RoomLight.Morning;
            var backdrop=new LinearGradientBrush((Color)ColorConverter.ConvertFromString(night?"#132625":"#29413A"),
                (Color)ColorConverter.ConvertFromString("#101D1D"),90);
            dc.DrawRoundedRectangle(backdrop,null,new Rect(0,0,SceneWidth,SceneHeight),16,16);
            Glow(dc,"#B3081514",310,262,294,100);

            Box(dc,0,0,1,1,-14,14,night?"#66402E":"#8C593A","#302F28","#4B3027");
            var planks=night?new[]{"#79503A","#68452F","#714631","#82553A"}:new[]{"#A76D45","#855235","#935C3A","#B17B50"};
            for(int i=0;i<20;i++)
            {
                double n=i*.05;
                Slab(dc,planks[i%4],.003,n, .994,.049);
                Line(dc,"#68402B",1,Floor(0,n),Floor(1,n));
                double join=.22+(i*17%49)/100d;
                Line(dc,"#804A32",.8,Floor(join,n),Floor(join,n+.05));
                Line(dc,"#35E9AE73",.55,Floor(.11,n+.027),Floor(.43+(i%4)*.1,n+.027));
            }
            Shape(dc,Finish(RoomSlot.Ambiente,night?"#454537":"#737460",night?"#343E2E":"#68764B"),Floor(0,0),Floor(0,1),Floor(0,1,110),Floor(0,0,110));
            Shape(dc,Finish(RoomSlot.Ambiente,night?"#594B38":"#968065",night?"#4B5236":"#8D9166"),Floor(0,0),Floor(1,0),Floor(1,0,110),Floor(0,0,110));
            dc.DrawImage(RetroRoom.Shell(night,Finish(RoomSlot.Ambiente,night?"#535948":"#82907B","#778662"),
                Finish(RoomSlot.Ambiente,night?"#655443":"#A79278","#909674")),new Rect(0,0,SceneWidth,SceneHeight));
            WindowQuad(dc,"#341F1D",0,1,14,1);
            RightWall(dc,"#513427",0,1,15,1);
            Line(dc,"#B78358",2,Floor(0,1,14),Floor(0,0,14));
            Line(dc,"#BC8C62",2,Floor(0,0,15),Floor(1,0,15));
            Line(dc,"#AA8C67",2,Floor(0,1,110),Floor(0,0,110));
            Line(dc,"#BAA383",2,Floor(0,0,110),Floor(1,0,110));
            Pipe(dc,Floor(.039,.38,112),Floor(.039,.38,123),Floor(.039,.28,123),Floor(.039,.17,123),Floor(.039,.17,108));
            WindowQuad(dc,"#221F1B",.19,.61,96,34);
            WindowQuad(dc,night?"#233C47":morning?"#A6BFB0":"#CA9566",.208,.574,92,38);
            WindowQuad(dc,night?"#3D4F4C":"#71877A",.208,.574,56,38);
            var sun=Floor(0,.38,73);
            Dot(dc,night?"#D7DFE8":"#FAD7A6",sun.X,sun.Y,night?7:9,night?8:10);
            for(int i=0;i<9;i++)
            {
                var a=Floor(0,.22+i*.06,40+((i*7)%17));
                Shape(dc,night?"#2C393D":"#66786B",a,new Point(a.X-11,a.Y+4),new Point(a.X-11,a.Y+13),new Point(a.X,a.Y+9));
                if(night){var b=Floor(0,.24+i*.06,64+((i*11)%24));Dot(dc,"#B3D1DD",b.X,b.Y,1,1);}
            }
            for(int tower=0;tower<12;tower++)
            {
                double t=.215+tower*.046;int top=47+tower*11%22;
                WindowQuad(dc,night?"#253543":"#6F7977",t,.038,top,39);
                for(int floor=42;floor<top-2;floor+=4)
                    WindowQuad(dc,night?"#E2AE70":"#BCC4A4",t+.009,.009,floor+1.6,floor);
            }
            Line(dc,"#403A2B",4,Floor(0,.48,92),Floor(0,.48,38));
            Line(dc,"#42382B",3,Floor(0,.21,62),Floor(0,.78,62));
            Box(dc,0,.178,.032,.634,31,4,"#B47C51","#603C29","#75462E");
            Shape(dc,night?"#2446737C":"#32F5CF8F",Floor(.03,.23),Floor(.03,.75),Floor(.47,.89),Floor(.42,.37));
            if(!night)Shape(dc,"#21F5E6AB",Floor(.06,.25),Floor(.06,.68),Floor(.33,.78),Floor(.30,.33));

            StonePier(dc,.005,.012,.06,.077,112);
            StonePier(dc,.01,.863,.064,.13,108);
            StonePier(dc,.934,.007,.06,.065,110);
            if(At(RoomSlot.Cuadro)!=2)
            {
                RightWall(dc,"#684335",.49,.17,99,61);
                RightWall(dc,"#B38958",.505,.140,94,66);
                RightWall(dc,Finish(RoomSlot.Cuadro,"#566654","#263842"),.515,.120,91,69);
                if(At(RoomSlot.Cuadro)==1)
                {
                    var orbit=Floor(.57,0,80);
                    dc.DrawEllipse(null,new Pen(Color("#DCB477"),1.1),orbit,11,5);
                    Dot(dc,"#F3DE9C",orbit.X,orbit.Y,3,3);
                    Dot(dc,"#9DE2CB",orbit.X+9,orbit.Y-3,2,2);
                }
                else
                {
                    Line(dc,"#ECD095",1.8,Floor(.53,0,74),Floor(.611,0,87));
                    Line(dc,"#ECD095",1.5,Floor(.55,0,83),Floor(.595,0,77));
                }
            }
            Bookcase(dc);
            Box(dc,.79,.08,.13,.18,0,38,"#895C41","#412E28","#66452F");
            for(int row=0;row<3;row++)
            {
                double z=8+row*10;
                Line(dc,"#523827",1,Floor(.80,.261,z),Floor(.91,.261,z));
                var handle=Floor(.855,.261,z+4);
                Panel(dc,"#C2A184",handle.X-3,handle.Y-1,6,2,1);
            }
            var clock=Floor(.88,.19,49);
            Dot(dc,"#503C2F",clock.X,clock.Y,9,11);
            Dot(dc,night?"#AC9B73":"#E6C78C",clock.X,clock.Y,6.4,8.3);
            Line(dc,"#513C2E",1.1,clock,new Point(clock.X-1,clock.Y-4.5));
            Line(dc,"#513C2E",1.1,clock,new Point(clock.X+3.5,clock.Y+1.8));
            if(At(RoomSlot.Plantas)==0)Plant(dc,.87,.14,38);
            if(At(RoomSlot.Plantas)!=2)Plant(dc,.26,.093,80);
            if(At(RoomSlot.Plantas)==1)Plant(dc,.32,.093,80);

            // Bed, quilt and pillow.
            var bedShade=Floor(.27,.71);
            Glow(dc,"#94131828",bedShade.X,bedShade.Y+13,86,32);
            Box(dc,.12,.56,.29,.31,0,13,"#955F42","#492B28","#6E4232");
            Box(dc,.12,.56,.29,.065,8,27,"#A98057","#624132","#815237");
            Box(dc,.135,.63,.26,.21,13,9,"#B8A585","#84715D","#A49A79");
            Box(dc,.143,.72,.246,.112,22,3,Finish(RoomSlot.Cama,night?"#905348":"#B1654F",night?"#4A6F62":"#6A9B80"),"#62443D",Finish(RoomSlot.Cama,"#8B4842","#435E58"));
            Line(dc,"#E6A577",1.5,Floor(.15,.741,25),Floor(.386,.741,25));
            Line(dc,"#E6A577",1.5,Floor(.15,.813,25),Floor(.386,.813,25));
            for(int i=0;i<5;i++)
            {
                double x=.164+i*.044;
                if(At(RoomSlot.Cama)==0)Shape(dc,"#69504A",Floor(x,.772,25),Floor(x+.016,.751,25),Floor(x+.032,.772,25),Floor(x+.016,.793,25));
                else Line(dc,"#C9D5A0",1,Floor(x,.75,25),Floor(x,.805,25));
            }
            Box(dc,.16,.637,.105,.062,22,5,"#D6C097","#8C7B60","#A89070");
            Box(dc,.30,.637,.07,.062,22,5,"#C0AE84","#877255","#A89070");

            // Stitched quilt drapes across the near edge. Brass bedposts anchor the frame.
            for(int stitch=0;stitch<13;stitch++)
            {
                double x=.148+stitch*.019;
                Box(dc,x,.831,.014,.008,15,8,Finish(RoomSlot.Cama,"#B6755F","#7B9D83"),
                    Finish(RoomSlot.Cama,"#875043","#4D7062"),"#624A3D");
            }
            foreach(double x in new[]{.126,.398})foreach(double y in new[]{.568,.848})
            {
                Box(dc,x,y,.015,.015,0,y<.6?37:17,"#C49A6B","#634336","#846043");
                var cap=Floor(x+.007,y+.007,y<.6?38:18);
                Dot(dc,"#D2AA74",cap.X,cap.Y,3,2);
            }

            // PC, keyboard and chair.
            var deskShade=Floor(.58,.24);
            Glow(dc,"#88101828",deskShade.X,deskShade.Y+12,67,30);
            Box(dc,.44,.16,.033,.13,0,25,"#936C4E","#4C382A","#72513B");
            Box(dc,.68,.16,.043,.14,0,25,"#7C6B54","#40352D","#715641");
            Box(dc,.43,.15,.30,.16,25,4,Finish(RoomSlot.Escritorio,"#AB754F","#795447"),"#57392C",Finish(RoomSlot.Escritorio,"#876046","#55382C"));
            if(At(RoomSlot.Escritorio)==1)Box(dc,.46,.284,.22,.02,23,2,"#BEA079","#48352B","#9B764E");
            Box(dc,.445,.189,.042,.081,29,3,"#DDCC9F","#75684F","#B69A6F");
            Line(dc,"#897454",.7,Floor(.454,.201,32),Floor(.454,.256,32));
            Box(dc,.51,.159,.142,.089,29,33,"#AF8F6D","#584039","#79624F");
            var tubeDepth=.249;
            Shape(dc,"#362F28",Floor(.518,tubeDepth,57),Floor(.639,tubeDepth,57),Floor(.639,tubeDepth,34),Floor(.518,tubeDepth,34));
            Shape(dc,"#537E78",Floor(.525,tubeDepth,54),Floor(.618,tubeDepth,54),Floor(.625,tubeDepth,50),
                Floor(.625,tubeDepth,39),Floor(.618,tubeDepth,37),Floor(.525,tubeDepth,37),Floor(.522,tubeDepth,41),Floor(.522,tubeDepth,51));
            Shape(dc,"#C1F6DB",Floor(.531,tubeDepth,51),Floor(.614,tubeDepth,51),Floor(.619,tubeDepth,48),
                Floor(.619,tubeDepth,42),Floor(.613,tubeDepth,39),Floor(.531,tubeDepth,39),Floor(.528,tubeDepth,42),Floor(.528,tubeDepth,48));
            if(night)
            {
                var screen=Floor(.575,tubeDepth,45);
                Glow(dc,"#7396FFDE",screen.X,screen.Y,47,33);
            }
            for(int z=41;z<=49;z+=2)Line(dc,"#49769D87",.55,Floor(.533,tubeDepth,z),Floor(.609,tubeDepth,z));
            var dial=Floor(.632,tubeDepth,39);Dot(dc,"#BEA477",dial.X,dial.Y,1.6,1.6);
            Box(dc,.516,.263,.111,.035,29,1,"#C2AD8D","#736353","#8D7558");
            for(int j=0;j<7;j++)Line(dc,"#655746",.65,Floor(.524+j*.014,.267,30),Floor(.524+j*.014,.293,30));
            Box(dc,.56,.345,.092,.09,0,13,"#98524C","#453A31","#695049");
            Box(dc,.56,.413,.092,.022,12,11,"#9B6153","#49392F","#744D42");

            // CRT vents and labelled drawers, kept in the same footprint as the desk.
            for(int vent=0;vent<6;vent++)Line(dc,"#524638",1.3,Floor(.653,.171+vent*.011,52),Floor(.653,.171+vent*.011,45));
            for(int drawer=0;drawer<2;drawer++)
            {
                Box(dc,.668,.219,.052,.078,4+drawer*10,8,"#997451","#583D31","#765642");
                Line(dc,"#D6B783",1.6,Floor(.678,.298,9+drawer*10),Floor(.708,.298,9+drawer*10));
            }
            // Rug, controller, and feeding and charging dock.
            Slab(dc,"#44392F",.49,.53,.32,.39);
            Slab(dc,Finish(RoomSlot.Alfombra,night?"#3F6052":"#537361",night?"#683B42":"#8D5156"),.51,.55,.28,.35,1);
            for(int i=0;i<3;i++)for(int j=0;j<3;j++)
            {
                double x=.552+i*.097,y=.602+j*.112;
                if(At(RoomSlot.Alfombra)==1)
                {
                    Line(dc,"#E3A47D",1.4,Floor(x-.04,y-.037,1),Floor(x+.04,y+.037,1));
                    Line(dc,"#E3A47D",1.4,Floor(x-.04,y+.037,1),Floor(x+.04,y-.037,1));
                    continue;
                }
                Shape(dc,"#C6915D",Floor(x-.032,y,1),Floor(x,y+.043,1),Floor(x+.032,y,1),Floor(x,y-.043,1));
                Shape(dc,"#516E59",Floor(x-.024,y,1),Floor(x,y+.030,1),Floor(x+.024,y,1),Floor(x,y-.030,1));
            }
            Box(dc,.60,.78,.15,.075,1,10,"#8A755C","#34362D","#625645");
            var pad=Floor(.675,.818,12);
            Line(dc,"#DEBEAE",2,new Point(pad.X-8,pad.Y),new Point(pad.X-2,pad.Y));
            Dot(dc,"#DCC1C0",pad.X+4,pad.Y,1.8,1.8);
            Box(dc,.81,.48,.15,.23,0,12,Finish(RoomSlot.Recarga,"#75765D","#BAB6A0"),"#353D34",Finish(RoomSlot.Recarga,"#5B5C47","#76887F"));
            Box(dc,.831,.52,.10,.061,12,6,"#788579","#354C46","#486057");
            var feed=Floor(.886,.548,20);
            var charge=Floor(.884,.625,17);
            Dot(dc,"#303733",charge.X,charge.Y,20,10);
            Dot(dc,Finish(RoomSlot.Recarga,"#C59B66","#A3DCCC"),charge.X,charge.Y-3,15,7);
            Dot(dc,"#426A5C",charge.X,charge.Y-3,11,5);
            Dot(dc,"#BEE7CD",feed.X,feed.Y,10,5);
            Dot(dc,"#465B51",feed.X,feed.Y,6,2.6);
            if(night)Glow(dc,"#6590EADC",feed.X,feed.Y+4,29,16);
            Line(dc,"#DAAE75",2,Floor(.84,.665,14),Floor(.925,.665,14));
            if(At(RoomSlot.Plantas)==0)Plant(dc,.88,.864,0);

            // Pendant and wall lighting.
            var lamp=Floor(.77,0,83);
            Line(dc,"#413628",1.5,new Point(lamp.X,lamp.Y-28),lamp);
            Glow(dc,Finish(RoomSlot.Luz,night?"#B5E7A15D":"#63F2C377",night?"#9CB3DC8C":"#57D7EB9F"),lamp.X,lamp.Y+26,61,63);
            if(At(RoomSlot.Luz)==1)Dot(dc,"#426653",lamp.X,lamp.Y-1,15,7);
            else Shape(dc,"#85624C",new Point(lamp.X-8,lamp.Y-7),new Point(lamp.X+8,lamp.Y-7),new Point(lamp.X+13,lamp.Y+4),new Point(lamp.X-13,lamp.Y+4));
            Panel(dc,"#FFE0A0",lamp.X-11,lamp.Y+3,22,3,2);
        }
        void Plant(DrawingContext dc,double x,double y,double z)
        {
            Box(dc,x-.027,y-.027,.054,.054,z,10,Finish(RoomSlot.Plantas,"#CCA691","#B9AB72"),"#645A70",Finish(RoomSlot.Plantas,"#917982","#727343"));
            var s=Floor(x,y,z+10);
            for(int leaf=0;leaf<7;leaf++)
            {
                double dx=(leaf-3)*3.4,dy=9+((leaf*7)%11);
                Line(dc,"#527B59",1.4,s,new Point(s.X+dx,s.Y-dy));
                for(int k=1;k<4;k++)
                {
                    double px=s.X+dx*k/4,py=s.Y-dy*k/4;
                    Panel(dc,k%2==0?"#86AA78":"#5D9073",px-3,py-2,5,2);
                }
            }
            Line(dc,"#426F6A",2,s,new Point(s.X,s.Y-22));
            Shape(dc,"#3F826F",s,new Point(s.X-15,s.Y-12),new Point(s.X-17,s.Y-21),new Point(s.X-5,s.Y-17));
            Shape(dc,"#78A58B",s,new Point(s.X+9,s.Y-21),new Point(s.X+17,s.Y-24),new Point(s.X+9,s.Y-12));
            Shape(dc,"#5B967D",s,new Point(s.X-4,s.Y-27),new Point(s.X+3,s.Y-30),new Point(s.X+6,s.Y-20));
        }
    }
}
