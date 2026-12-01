using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Markup;

namespace BaliDesktop
{
    // The two art studies share the game's real state. The editable room stays available.
    enum RoomStudy { Taller, Diorama, Puerto }

    static class RoomPlates
    {
        static BitmapSource torso;
        public static BitmapSource Torso {get{return torso??(torso=Load("Torso",128));}}
        static BitmapSource Load(string name,int width)
        {
            using(var stream=typeof(RoomPlates).Assembly.GetManifestResourceStream(name+".png")){
                var image=new BitmapImage();image.BeginInit();image.CacheOption=BitmapCacheOption.OnLoad;
                image.DecodePixelWidth=width;image.StreamSource=stream;image.EndInit();image.Freeze();return image;
            }
        }
        static readonly BitmapSource[] plates=new BitmapSource[3];
        public static BitmapSource Get(RoomStudy style)
        {
            int index=(int)style;
            if(plates[index]==null)plates[index]=Load(style.ToString(),1100);
            return plates[index];
        }

        // Outlines in the 620 × 365 stage, ordered like the scene's interactable objects.
        static readonly string[][] outlines={
            new[]{"M119,203 L181,173 242,193 241,226 171,252 117,229Z","M365,149 L416,129 482,159 479,195 436,202 368,176Z","M332,264 L377,244 419,261 378,282Z","M210,267 L277,245 330,270 263,295Z","M104,112 L246,57 246,129 104,185Z","M326,108 L369,92 394,111 393,175 334,159Z","M468,150 L488,156 502,141 522,151 503,192 484,198Z","M337,62 L359,70 384,57 379,98 353,106Z"},
            new[]{"M83,204 L164,167 185,140 237,151 244,199 226,222 146,262 84,250Z","M343,162 L399,148 403,116 436,113 455,128 454,160 480,171 470,182 466,238 432,240 425,196 353,180Z","M370,254 Q387,242 407,251 Q415,263 399,267 Q376,272 370,261Z","M145,275 L232,234 366,261 287,311Z","M86,103 L255,45 252,132 88,183Z","M313,72 L397,67 412,105 398,128 316,114Z","M476,156 Q488,125 522,136 L540,160 518,188 493,185Z","M350,69 Q363,42 400,58 L415,81 399,104 374,100Z"},
            new[]{"M49,197 Q69,166 109,173 L143,182 Q207,175 225,221 L212,230 74,241 46,230Z","M407,149 L433,142 434,103 465,100 491,110 486,144 508,150 520,207 494,222 470,215 465,164 414,156Z","M433,236 L456,226 484,235 480,247 452,251 433,244Z","M55,305 L93,247 324,247 351,305Z","M57,43 L307,14 307,138 57,175Z","M315,26 L403,46 420,91 407,198 315,176Z","M497,136 Q514,107 535,119 L547,131 574,128 579,146 551,180 558,212 546,232 522,233 518,193Z","M352,37 Q370,6 404,24 L433,69 426,113 397,82 372,72Z"}
        };
        public static Geometry Outline(RoomStudy style,int index){return Geometry.Parse(outlines[(int)style][index]);}
        public static Point Anchor(RoomStudy style,RoomZone zone)
        {
            if(style==RoomStudy.Taller)return RoomRoute.Foot(zone);
            bool port=style==RoomStudy.Puerto;
            switch(zone){
                case RoomZone.Bed:return port?new Point(124,223):new Point(142,214);
                case RoomZone.Desk:return port?new Point(435,210):new Point(383,216);
                case RoomZone.Station:return port?new Point(445,247):new Point(379,263);
                case RoomZone.Game:return port?new Point(226,274):new Point(255,274);
                case RoomZone.Window:return port?new Point(237,219):new Point(270,212);
                case RoomZone.Garden:return port?new Point(510,241):new Point(487,254);
                case RoomZone.Shelf:return port?new Point(344,208):new Point(332,214);
                case RoomZone.Explore:return port?new Point(345,295):new Point(305,286);
                default:return port?new Point(324,242):new Point(312,240);
            }
        }
    }

    sealed partial class BaliApp
    {
        RoomStudy roomStudy;
        Viewbox roomViewport;
        double roomScale=1;
        enum RoomObject { Bed, Desk, Station, Games, Window, Shelf, Garden, Fern, Bali }
        readonly System.Collections.Generic.Dictionary<RoomObject,Button> sceneSpots=new System.Collections.Generic.Dictionary<RoomObject,Button>();
        static readonly ControlTemplate silhouetteTemplate=(ControlTemplate)XamlReader.Parse(@"
<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Button'>
<Grid><ContentPresenter IsHitTestVisible='False'/>
<Path Data='{TemplateBinding Tag}' Fill='Transparent'/>
<Path x:Name='rim' IsHitTestVisible='False' Data='{TemplateBinding Tag}' Stroke='Transparent' StrokeThickness='1.25'/>
</Grid>
<ControlTemplate.Triggers>
<Trigger Property='IsMouseOver' Value='True'><Setter TargetName='rim' Property='Stroke' Value='#A0FFE7AB'/></Trigger>
<Trigger Property='IsPressed' Value='True'><Setter TargetName='rim' Property='Fill' Value='#35FFF2B1'/></Trigger>
<Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='rim' Property='Stroke' Value='#FFFFE5A4'/></Trigger>
</ControlTemplate.Triggers></ControlTemplate>");
        void SetSpotShape(Button button,Geometry geometry)
        {
            geometry=geometry.Clone();var bounds=geometry.Bounds;geometry.Transform=new TranslateTransform(-bounds.X+1,-bounds.Y+1);
            geometry.Freeze();button.Tag=geometry;button.Width=bounds.Width+2;button.Height=bounds.Height+2;
            Canvas.SetLeft(button,bounds.X-1);Canvas.SetTop(button,bounds.Y-1);
        }
        void SetRoomStudy(RoomStudy study)
        {
            roomStudy=study;roomArt.Study=study;
            foreach(var spot in sceneSpots)if(spot.Key!=RoomObject.Bali)SetSpotShape(spot.Value,RoomPlates.Outline(study,(int)spot.Key));
            terminalCursor.Visibility=study==RoomStudy.Taller?Visibility.Visible:Visibility.Collapsed;
            ShowRoomState(clock.Elapsed.TotalSeconds);RefreshPetLife();
        }
        void RoomArtMenu(Button button)
        {
            var menu=new ContextMenu{PlacementTarget=button,Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom,Resources=FloatingMenuResources(LightTheme)};
            foreach(RoomStudy style in Enum.GetValues(typeof(RoomStudy))){
                var choice=style;var item=new MenuItem{Header=style==RoomStudy.Taller?"Taller personalizable":style==RoomStudy.Diorama?"A · Diorama de latón":"B · Puerto de píxeles"};
                if(roomStudy==style)item.Icon=new TextBlock{Text="✓"};
                item.Click+=(s,e)=>{
                    if(worldDraftDirty){RoomFeedback("Guarda o cancela los cambios de decoración.");return;}
                    if(worldPage==WorldPage.Decoracion)OpenWorldPage(WorldPage.Habitacion);
                    settings.Experience.RoomScene=choice==RoomStudy.Taller?1:choice==RoomStudy.Puerto?2:0;
                    SetRoomStudy(choice);Save();
                };menu.Items.Add(item);
            }
            menu.Items.Add(new Separator());
            var scale=new MenuItem{Header="Escala del escenario"};menu.Items.Add(scale);
            foreach(double ratio in new[]{.75,.9,1}){
                var value=ratio;var item=new MenuItem{Header=value.ToString("P0")};
                item.Click+=(s,e)=>{roomScale=value;FitRoomView();};scale.Items.Add(item);
            }
            menu.IsOpen=true;
        }
    }
}