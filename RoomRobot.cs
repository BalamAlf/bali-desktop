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
        static readonly Brush Plate=Paint("#B5C4CD"), PlateShade=Paint("#6D899B"), Seam=Paint("#283C51"),
            Joint=Paint("#395267"), Edge=Paint("#859EB0"), White=Paint("#DCE7E9"), Accent=Paint("#89DCD9"),
            Amber=Paint("#E8B487"), Dark=Paint("#17283B");
        static readonly Pen JointPen=Stroke(Joint,10), ShellPen=Stroke(Plate,7), EdgePen=Stroke(Edge,2);
        readonly RotateTransform lie=new RotateTransform(0,52,FootY);
        readonly TranslateTransform shift=new TranslateTransform();
        readonly ScaleTransform visor=new ScaleTransform(1,1,44,44);
        RoomStance stance;
        double time,stride,heading,lay,seat,previousLay,previousSeat;
        public RoomRobot(BaliExpressionEngine expressions,FaceStyle style,ExperienceOptions options)
        {
            Width=BodyWidth;Height=BodyHeight;ClipToBounds=false;
            Head=new Face(expressions,style){Width=88,Height=88,Options=options,IsHitTestVisible=false,RenderTransform=visor};
            Children.Add(Head);
            var pose=new TransformGroup();pose.Children.Add(lie);pose.Children.Add(shift);RenderTransform=pose;
        }
        public RoomStance Stance {get{return stance;}}
        public double Gait {get{return stride;}}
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
            if(next==RoomStance.Walk)nod=-Math.Abs(stride)*3;
            visor.ScaleX=1-.15*Math.Abs(heading);
            Head.Opacity=1-.37*lay;
            SetLeft(Head,8+heading*(4+seat*7));SetTop(Head,-11+seat*20+nod);
            InvalidateVisual();Head.InvalidateVisual();
        }

        static Brush Paint(string hex)
        {var value=new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));value.Freeze();return value;}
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
            double y=seat*20+bounce, turn=heading*(4+seat*3);
            var hip=new Point(52+turn,87+y);
            Leg(dc,hip,-1);Leg(dc,hip,1);
            Arm(dc,-1,y,turn);
            Round(dc,Dark,34+turn,47+y,37,47,11);
            Round(dc,PlateShade,34+turn,47+y,35,43,10);
            Round(dc,Plate,36+turn,48+y,28,33,9);
            Round(dc,White,41+turn,49+y,16,3,1);
            Round(dc,Seam,43+turn,61+y,17,12,4);
            Brush status=StyleVariant==FaceStyle.RetroPixel?Amber:Accent;
            Round(dc,status,46+turn,65+y,11,3,StyleVariant==FaceStyle.RetroPixel?0:1.5);
            Round(dc,Edge,40+turn,79+y,20,4,2);
            Round(dc,Dark,44+turn,87+y,17,4,2);
            // A neck mount continues behind the shared face.
            Round(dc,Joint,45+turn,43+y,13,8,3);
            Arm(dc,1,y,turn);
        }
        void Leg(DrawingContext dc,Point hip,int side)
        {
            var upper=new Point(hip.X+side*9,hip.Y);
            double phase=stride*side;
            var knee=new Point(upper.X+side*2+phase*9+seat*(side*4+heading*13),upper.Y+13-seat*12);
            var foot=new Point(upper.X+side*4+phase*12+seat*(side*4+heading*15),FootY-7-Math.Max(0,phase)*8-seat*2);
            Segment(dc,upper,knee);Circle(dc,Joint,knee,5.2);Circle(dc,Edge,knee,2.5);Segment(dc,knee,foot);
            Round(dc,Dark,foot.X-8,foot.Y-1,17,8,3);Round(dc,PlateShade,foot.X-6,foot.Y-2,14,4,2);
            Round(dc,Accent,foot.X+side*3-1,foot.Y+2,3,1.5,.5);
        }
        void Arm(DrawingContext dc,int side,double y,double turn)
        {
            var shoulder=new Point(52+turn+side*18,58+y);
            double lift=stance==RoomStance.Eat && side>0?37+4*Math.Sin(time*4.8):
                stance==RoomStance.Affection?22+Math.Sin(time*4)*4:stance==RoomStance.Wake?18:
                stance==RoomStance.Sit?14+Math.Sin(time*8+side)*2:stance==RoomStance.Play?17+Math.Sin(time*5+side)*2:0;
            var elbow=new Point(shoulder.X+side*(6-lift*.08)-side*stride*5,shoulder.Y+13-lift*.3);
            var hand=new Point(elbow.X+side*(3-lift*.48)-side*stride*4+(stance==RoomStance.Sit?heading*15:0),elbow.Y+12-lift*.73);
            Circle(dc,Seam,shoulder,7);Circle(dc,PlateShade,shoulder,5.5);
            Segment(dc,shoulder,elbow);Circle(dc,Seam,elbow,4.7);Circle(dc,Accent,elbow,1.5);
            Segment(dc,elbow,hand);
            Round(dc,PlateShade,hand.X-4.7,hand.Y-3,10,8,3);
            dc.DrawLine(EdgePen,new Point(hand.X-2,hand.Y+4),new Point(hand.X-2,hand.Y+6));
            dc.DrawLine(EdgePen,new Point(hand.X+2,hand.Y+4),new Point(hand.X+2,hand.Y+6));
            if(stance==RoomStance.Eat && side>0){Circle(dc,Amber,new Point(hand.X-1,hand.Y-4),4.7);Circle(dc,White,new Point(hand.X-2,hand.Y-5),1);}
        }
    }
}
