using System;
using System.Linq;
using System.Runtime.Serialization;
using System.Windows;
using System.Windows.Media;

namespace BaliDesktop
{
    [DataContract] public sealed class ExperienceOptions
    {
        [DataMember] public int Theme, EyeColor, CompactResponse;
        [DataMember] public int RoomScene;
        [DataMember] public double Glow=.65, Speed=1;
        [DataMember] public bool KeepChat, ChatTop, CompactPet, ReduceMotion, Still;
        [DataMember] public int FloatingActions, ActionPlacement;
        [DataMember] public double ActionMotion=1;
        [OnDeserializing] void Defaults(StreamingContext _){Glow=.65;Speed=1;ActionMotion=1;}
    }
    public sealed partial class Face
    {
        static readonly Brush[] NewEyes={BrushOf("#7BE9EC"),BrushOf("#81AAFF"),BrushOf("#CAB0FF"),
            BrushOf("#9BE2A6"),BrushOf("#FFD68A"),BrushOf("#EFF8FD")};
        static readonly Pen[] Orbits=NewEyes.Select(x=>CreateLip(x,1.25)).ToArray();
        static readonly Pen[] ModernLips=NewEyes.Select(x=>CreateLip(x,2)).ToArray();
        static readonly Brush OrbShell=Gradient("#344760","#0D1625",70);
        static readonly Brush OrbLens=Gradient("#182C3E","#070E19",87);
        static readonly Brush PixelShell=BrushOf("#8195A4"), PixelBody=BrushOf("#243647"),
            PixelScreen=BrushOf("#101C22"), PixelCell=BrushOf("#182C33");
        static readonly Pen OrbEdge=CreateLip(BrushOf("#52677D"),1.3);
        internal ExperienceOptions Options {get;set;}
        int ColorIndex {get{return Options==null?0:Math.Max(0,Math.Min(NewEyes.Length-1,Options.EyeColor));}}
        Brush ModernEye {get{return NewEyes[ColorIndex];}}
        double Ambient
        {get{return Options==null?.65:Options.Still || Options.ReduceMotion?0:BaliLifeEngine.Limit(Options.Glow);}}
        void DrawOrb(DrawingContext dc)
        {
            var pose=engine.Pose;var center=new Point(110,110);
            double pulse=Ambient*(.07+.06*(engine.Breath+1)/2+.08*pose[6]);
            dc.PushOpacity(pulse);dc.DrawEllipse(ModernEye,null,center,104,102);dc.Pop();
            dc.DrawEllipse(Shade,null,new Point(110,202),63,8);
            dc.DrawEllipse(OrbShell,OrbEdge,center,93,93);
            dc.DrawEllipse(OrbLens,null,new Point(110,103),79,76);
            var orbit=new StreamGeometry();
            using(var path=orbit.Open())
            {
                path.BeginFigure(new Point(37,140),false,false);
                path.QuadraticBezierTo(new Point(109,205),new Point(183,140),true,false);
            }
            dc.PushOpacity(.22+pose[6]*.20);dc.DrawGeometry(null,Orbits[ColorIndex],orbit);dc.Pop();
            dc.PushOpacity(.53+.47*pose[6]);
            double x=engine.X*6,y=engine.Y*4;
            OrbEye(dc,75+x,96+y,pose[0],-pose[3]);
            OrbEye(dc,145+x,96+y,pose[1],pose[3]);
            if(engine.Expression==Expression.Escucha)
            {
                dc.DrawRoundedRectangle(ModernEye,null,new Rect(51,117,4,15),2,2);
                dc.DrawRoundedRectangle(ModernEye,null,new Rect(165,117,4,15),2,2);
            }
            else if(engine.Expression==Expression.Procesamiento)
                for(int i=0;i<3;i++)dc.DrawEllipse(ModernEye,null,new Point(102+i*8,154),2,2);
            double height=SpeechMouth.HasValue?SpeechMouth.Value.Opening*16:pose[5]*10;
            double width=SpeechMouth.HasValue?SpeechMouth.Value.Width*13:10;
            double smile=SpeechMouth.HasValue?SpeechMouth.Value.Smile*6:pose[4]*6;
            DrawCurve(dc,110+x*.6,132+y,width,height,smile);
            dc.Pop();
        }
        void OrbEye(DrawingContext dc,double x,double y,double opening,double angle)
        {
            double width=29*engine.Pose[2];
            double height=Math.Max(2,19*opening*engine.Blink);
            dc.PushTransform(new RotateTransform(angle*.62,x,y));
            dc.DrawRoundedRectangle(ModernEye,null,new Rect(x-width/2,y-height/2,width,height),Math.Min(height/2,8),Math.Min(height/2,8));
            dc.Pop();
        }
        void DrawCurve(DrawingContext dc,double x,double y,double width,double height,double smile)
        {
            var line=new StreamGeometry();
            using(var path=line.Open())
            {
                path.BeginFigure(new Point(x-width,y),false,false);
                path.QuadraticBezierTo(new Point(x,y+smile-height*.62),new Point(x+width,y),true,false);
                if(height>.4)path.QuadraticBezierTo(new Point(x,y+smile+height),new Point(x-width,y),true,false);
            }
            dc.DrawGeometry(null,ModernLips[ColorIndex],line);
        }
        void DrawPixel(DrawingContext dc)
        {
            var p=engine.Pose;
            dc.DrawRectangle(Shade,null,new Rect(14,59,198,111));
            dc.DrawRectangle(PixelShell,null,new Rect(14,52,192,111));
            dc.DrawRectangle(PixelBody,null,new Rect(19,57,182,101));
            dc.DrawRectangle(PixelScreen,null,new Rect(25,63,170,85));
            for(int row=0;row<14;row++)dc.DrawRectangle(PixelCell,null,new Rect(27,65+row*6,166,1));
            double x=Math.Round(engine.X*2), y=Math.Round(engine.Y);
            dc.PushOpacity(.58+.42*p[6]);
            PixelEye(dc,7+x,7+y,p[0],-p[3]);
            PixelEye(dc,20+x,7+y,p[1],p[3]);
            var mouth=SpeechMouth;
            int half=mouth.HasValue?Math.Max(1,(int)Math.Round(mouth.Value.Width*7)-3):2;
            int hole=mouth.HasValue?(int)Math.Round(mouth.Value.Opening*5):(int)Math.Round(p[5]*2);
            double smile=mouth.HasValue?mouth.Value.Smile:p[4];
            for(int col=-half;col<=half;col++)
            {
                int curve=(int)Math.Round(smile*(1-Math.Abs(col)/(double)half));
                PixelDot(dc,13+col+x,11+y+curve);
                if(hole>0 && Math.Abs(col)<half)PixelDot(dc,13+col+x,11+y+curve+Math.Min(3,hole));
                else if(hole>1)PixelDot(dc,13+col+x,12+y+curve);
            }
            dc.Pop();
            dc.PushOpacity(.32+Ambient*.28*p[6]);
            dc.DrawRectangle(ModernEye,null,new Rect(28,153,9,3));
            dc.Pop();
        }
        void PixelEye(DrawingContext dc,double x,double y,double openness,double tilt)
        {
            int height=Math.Max(1,Math.Min(7,(int)Math.Round(4*openness*engine.Blink)));
            for(int col=-2;col<=2;col++)
            for(int row=0;row<height;row++)
                if(height<=2 || Math.Abs(col)<2 || row>0 && row<height-1)
                    PixelDot(dc,x+col,y-height/2+row+(height>=3 && Math.Abs(tilt)>3 && Math.Abs(col)>1?Math.Sign(tilt*col):0));
        }
        void PixelDot(DrawingContext dc,double x,double y)
        {dc.DrawRectangle(ModernEye,null,new Rect(29+x*6,65+y*5.7,4.9,4.7));}
    }
}
