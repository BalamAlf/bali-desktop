using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace BaliDesktop
{
    enum RoomStance { Stand, Walk, Sit, Sleep, Eat, Play, Affection, Charge, Wake }

    sealed class RoomRobot : Canvas
    {
        public const double BodyWidth=104, BodyHeight=134, FootY=123;
        public readonly Face Head;
        static readonly Brush Plate=Enamel("#658984","#335552"), PlateShade=Enamel("#4E7067","#223B38"), Seam=Paint("#222F30"),
            Joint=Paint("#4C5146"), Edge=Paint("#AB8B60"), White=Paint("#DFC087"), Accent=Paint("#92D5CF"),
            Amber=Paint("#E6AD64"), Dark=Paint("#262F2E"), Rubber=Paint("#26312C"), Housing=Enamel("#9E8868","#4B4840");
        static readonly Pen JointPen=Stroke(Joint,12), ShellPen=Stroke(Plate,8), EdgePen=Stroke(Edge,1.5);
        readonly RotateTransform lie=new RotateTransform(0,52,FootY);
        readonly TranslateTransform shift=new TranslateTransform();
        readonly ScaleTransform visor=new ScaleTransform(1,1,34,34);
        RoomStance stance;
        double time,stride,heading,lay,seat,previousLay,previousSeat,headY;
        public RoomRobot(BaliExpressionEngine expressions,FaceStyle style,ExperienceOptions options)
        {
            Width=BodyWidth;Height=BodyHeight;ClipToBounds=false;
            Head=new Face(expressions,style){Width=68,Height=68,Options=options,IsHitTestVisible=false,RenderTransform=visor};
            Children.Add(Head);
            var pose=new TransformGroup();pose.Children.Add(lie);pose.Children.Add(shift);RenderTransform=pose;
        }
        public RoomStance Stance {get{return stance;}}
        public double Gait {get{return stride;}}
        public double Recline {get{return lay;}}
        public FaceStyle StyleVariant {get{return Head.StyleVariant;}set{Head.StyleVariant=value;InvalidateVisual();}}

        public void Animate(RoomStance next,double progress,double travel,double facing,double elapsed,bool reduced)
        {
            if(stance!=next){previousLay=lay;previousSeat=seat;}
            stance=next;time=reduced?0:elapsed;heading=facing;
            stride=next==RoomStance.Walk && !reduced?Math.Sin(travel*.19):0;
            lay=previousLay+((next==RoomStance.Sleep?1:0)-previousLay)*progress;
            seat=previousSeat+((next==RoomStance.Sit || next==RoomStance.Play || next==RoomStance.Charge?1:0)-previousSeat)*progress;
            lie.Angle=-lay*65;
            shift.X=-lay*5;shift.Y=-lay*31;
            double nod=next==RoomStance.Eat?2+Math.Sin(time*5)*1.5:next==RoomStance.Sleep?Math.Sin(time*1.8)*.7:Math.Sin(time*1.9)*.7;
            if(next==RoomStance.Walk)nod=-Math.Abs(stride)*2;
            visor.ScaleX=1-.085*Math.Abs(heading);
            headY=6+seat*15+nod;
            SetLeft(Head,18+heading*4);SetTop(Head,headY);
            InvalidateVisual();Head.InvalidateVisual();
        }

        static Brush Paint(string hex)
        {var value=new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));value.Freeze();return value;}
        static Brush Enamel(string top,string bottom)
        {
            var value=new LinearGradientBrush((Color)ColorConverter.ConvertFromString(top),(Color)ColorConverter.ConvertFromString(bottom),70);
            value.Freeze();return value;
        }
        static Pen Stroke(Brush brush,double width)
        {var pen=new Pen(brush,width){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};pen.Freeze();return pen;}
        static void Round(DrawingContext dc,Brush brush,double x,double y,double width,double height,double r)
        {dc.DrawRoundedRectangle(brush,null,new Rect(x,y,width,height),r,r);}
        static void Circle(DrawingContext dc,Brush brush,Point center,double radius)
        {dc.DrawEllipse(brush,null,center,radius,radius);}
        static void Segment(DrawingContext dc,Point a,Point b)
        {dc.DrawLine(JointPen,a,b);dc.DrawLine(ShellPen,a,b);}

        protected override void OnRender(DrawingContext dc)
        {
            double bounce=stance==RoomStance.Walk?-Math.Abs(stride)*2:stance==RoomStance.Wake?-3+Math.Sin(time*3):0;
            double y=seat*15+bounce, turn=heading*4;
            var hip=new Point(52+turn,94+y);
            Leg(dc,hip,-1);Leg(dc,hip,1);
            Arm(dc,-1,y,turn);
            Round(dc,Dark,23+turn,45+y,58,53,23);
            Round(dc,PlateShade,25+turn,45+y,54,50,21);
            Round(dc,Plate,27+turn,46+y,46,43,18);
            Round(dc,Seam,27+turn,77+y,49,5,2);
            Round(dc,Edge,30+turn,77+y,40,1.2,.5);
            Round(dc,Dark,40+turn,63+y,25,11,4);
            Circle(dc,Amber,new Point(45+turn,68+y),2.6);
            Circle(dc,White,new Point(45+turn,67.5+y),1.1);
            Round(dc,StyleVariant==FaceStyle.RetroPixel?Amber:Accent,51+turn,67+y,9,2.3,1);
            for(int i=0;i<3;i++)Round(dc,Seam,47+turn+i*4,86+y,1.7,4,1);
            Round(dc,Rubber,40+turn,92+y,24,5,2);
            Round(dc,Dark,18+turn,headY+12,69,49,16);
            Round(dc,Housing,20+turn,headY+13,65,44,15);
            Round(dc,PlateShade,22+turn,headY+15.5,59,39,12);
            Round(dc,Edge,36+turn,headY+13,24,2,1);
            Circle(dc,Edge,new Point(24+turn,headY+43),1.8);
            Circle(dc,Edge,new Point(81+turn,headY+43),1.8);
            Arm(dc,1,y,turn);
        }
        void Leg(DrawingContext dc,Point hip,int side)
        {
            var upper=new Point(hip.X+side*13,hip.Y);
            double phase=stride*side;
            var knee=new Point(upper.X+side*2+phase*7+seat*(side*4+heading*13),upper.Y+8-seat*13);
            var foot=new Point(upper.X+side*4+phase*12+seat*(side*4+heading*15),FootY-7-Math.Max(0,phase)*8-seat*2);
            Segment(dc,upper,knee);Circle(dc,Joint,knee,5.2);Circle(dc,Edge,knee,2.5);Segment(dc,knee,foot);
            Round(dc,Rubber,foot.X-10,foot.Y-1,21,8,3);Round(dc,PlateShade,foot.X-8,foot.Y-3,17,5,2);
            Round(dc,Edge,foot.X-7,foot.Y+2,15,1.4,.6);
        }
        void Arm(DrawingContext dc,int side,double y,double turn)
        {
            var shoulder=new Point(52+turn+side*24,61+y);
            double lift=stance==RoomStance.Eat && side>0?37+4*Math.Sin(time*4.8):
                stance==RoomStance.Affection?22+Math.Sin(time*4)*4:stance==RoomStance.Wake?18:
                stance==RoomStance.Sit?14+Math.Sin(time*8+side)*2:stance==RoomStance.Play?17+Math.Sin(time*5+side)*2:0;
            var elbow=new Point(shoulder.X+side*(6-lift*.08)-side*stride*5,shoulder.Y+13-lift*.3);
            var hand=new Point(elbow.X+side*(3-lift*.48)-side*stride*4+(stance==RoomStance.Sit?heading*15:0),elbow.Y+12-lift*.73);
            Circle(dc,Seam,shoulder,8);Circle(dc,Edge,shoulder,6);Circle(dc,PlateShade,shoulder,4.6);
            Segment(dc,shoulder,elbow);Circle(dc,Seam,elbow,4.7);Circle(dc,Edge,elbow,1.8);
            Segment(dc,elbow,hand);
            Round(dc,PlateShade,hand.X-4.7,hand.Y-3,10,8,3);
            dc.DrawLine(EdgePen,new Point(hand.X-2,hand.Y+4),new Point(hand.X-2,hand.Y+6));
            dc.DrawLine(EdgePen,new Point(hand.X+2,hand.Y+4),new Point(hand.X+2,hand.Y+6));
            if(stance==RoomStance.Eat && side>0){Circle(dc,Amber,new Point(hand.X-1,hand.Y-4),4.7);Circle(dc,White,new Point(hand.X-2,hand.Y-5),1);}
        }
    }
}
