using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;
using Automation=System.Windows.Automation.AutomationProperties;
using Drawing=System.Drawing;
using Forms=System.Windows.Forms;

namespace BaliDesktop
{
    enum FloatingInteractionState
    { Idle, Nearby, Actions, Writing, Listening, Processing, Replying, Conversation, Minimized, Confirmation }

    sealed partial class BaliApp
    {
        Window floatingActions;
        Border actionsSurface;
        Button floatingWrite,floatingVoice,floatingOptions;
        DispatcherTimer revealActions,hideActions;
        Drawing.Rectangle actionsBounds;
        bool pointerNear,pointerOverActions,keyboardActions;
        FaceStyle? floatingPalette;
        FloatingInteractionState currentFloatingState;

        internal static Drawing.Rectangle FloatingPosition(Drawing.Rectangle area,Drawing.Rectangle anchor,
            int width,int height,int gap,int placement,Drawing.Rectangle? avoid=null)
        {
            width=Math.Min(area.Width,width);height=Math.Min(area.Height,height);
            int centerX=anchor.Left+(anchor.Width-width)/2, centerY=anchor.Top+(anchor.Height-height)/2;
            int x=Math.Max(area.Left,Math.Min(area.Right-width,centerX));
            int y=Math.Max(area.Top,Math.Min(area.Bottom-height,centerY));
            var positions=new[]{
                new Drawing.Rectangle(x,anchor.Top-height-gap,width,height),
                new Drawing.Rectangle(x,anchor.Bottom+gap,width,height),
                new Drawing.Rectangle(anchor.Left-width-gap,y,width,height),
                new Drawing.Rectangle(anchor.Right+gap,y,width,height)};
            Func<Drawing.Rectangle,bool> fits=p=>area.Contains(p) && (!avoid.HasValue || !p.IntersectsWith(avoid.Value));
            if(placement>=1 && placement<=4 && fits(positions[placement-1]))return positions[placement-1];
            foreach(int side in new[]{1,0,2,3})
                if(fits(positions[side]))return positions[side];
            return positions.Select(p=>new Drawing.Rectangle(
                Math.Max(area.Left,Math.Min(area.Right-width,p.X)),Math.Max(area.Top,Math.Min(area.Bottom-height,p.Y)),width,height))
                .OrderBy(p=>OverlapArea(p,anchor)+(avoid.HasValue?OverlapArea(p,avoid.Value):0)).First();
        }

        static int OverlapArea(Drawing.Rectangle a,Drawing.Rectangle b)
        {var overlap=Drawing.Rectangle.Intersect(a,b);return overlap.Width*overlap.Height;}

        internal static Drawing.Rectangle Silhouette(FaceStyle style,Drawing.Rectangle window)
        {
            // Bounds of the solid drawings in the face's 220-unit design space, with room for its small tilt.
            var solid=style==FaceStyle.RetroPixel?new Drawing.Rectangle(14,52,192,111):
                style==FaceStyle.Orb?new Drawing.Rectangle(16,16,188,188):
                style==FaceStyle.Clásico?new Drawing.Rectangle(7,27,206,161):new Drawing.Rectangle(9,45,202,129);
            int size=Math.Min(window.Width,window.Height);
            int x=window.Left+(window.Width-size)/2,y=window.Top+(window.Height-size)/2;
            return Drawing.Rectangle.FromLTRB(x+solid.Left*size/220,y+solid.Top*size/220,
                x+(solid.Right*size+219)/220,y+(solid.Bottom*size+219)/220);
        }

        Drawing.Rectangle PetVisualBounds(){return Silhouette(settings.Appearance,Desktop.Bounds(handle));}

        void InitializeFloatingInteraction()
        {
            revealActions=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(140)};
            revealActions.Tick+=(s,e)=>{revealActions.Stop();if(PointerKeepsActions)ShowFloatingActions();};
            hideActions=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(550)};
            hideActions.Tick+=(s,e)=>{hideActions.Stop();if(!KeepFloatingActions)HideFloatingActions();};
            pet.MouseEnter+=(s,e)=>SampleFloatingProximity(Forms.Cursor.Position);
            pet.MouseLeave+=(s,e)=>SampleFloatingProximity(Forms.Cursor.Position);
            pet.IsVisibleChanged+=(s,e)=>RefreshFloatingPreferences();
            pet.Activated+=(s,e)=>{if(settings.Experience.FloatingActions!=2)ShowFloatingActions();};
            pet.Deactivated+=(s,e)=>ScheduleFloatingActions();
            pet.LocationChanged+=(s,e)=>{if(!dragging)PositionFloatingInteraction();};
            pet.SizeChanged+=(s,e)=>PositionFloatingInteraction();
            pet.DpiChanged+=(s,e)=>Dispatcher.BeginInvoke(new Action(PositionFloatingInteraction));
            pet.PreviewKeyDown+=(s,e)=>
            {
                if(e.Key==Key.Tab){FocusFloatingActions();e.Handled=true;}
                if(e.Key==Key.Apps || e.Key==Key.F10 && Keyboard.Modifiers==ModifierKeys.Shift)
                {OpenPetMenuAt(face);e.Handled=true;}
            };
            RefreshFloatingPreferences();
        }

        bool FloatingActionsAllowed {get{return !closing && !dragging && pet.IsVisible && !settings.Pass;}}
        bool PointerKeepsActions {get{return settings.Experience.FloatingActions==0 && pointerNear;}}
        bool UnseenChatConfirmation
        {get{return settings.Experience.FloatingActions==0 && currentFloatingState==FloatingInteractionState.Confirmation &&
            (compactWindow==null || !compactWindow.IsVisible || compactWindow.WindowState==WindowState.Minimized);}}
        bool KeepFloatingActions
        {get{return settings.Experience.FloatingActions==1 || PointerKeepsActions || UnseenChatConfirmation || keyboardActions || pet.IsActive ||
            pointerOverActions || petMenu!=null && petMenu.IsOpen;}}

        void SampleFloatingProximity(Drawing.Point cursor)
        {
            if(revealActions==null)return;
            if(FloatingActionsAllowed && settings.Experience.FloatingActions==0)
            {
                var nearby=PetVisualBounds();
                int tolerance=(int)Math.Ceiling(11*Desktop.Scale(handle));
                nearby.Inflate(tolerance,tolerance);
                pointerNear=nearby.Contains(cursor) && (settings.Top || pet.IsMouseOver || pet.IsActive);
                pointerOverActions=ActionsAreVisible() && actionsBounds.Contains(cursor) &&
                    (settings.Top || floatingActions.IsMouseOver);
                ScheduleFloatingActions();
            }
            UpdateFloatingState();
        }

        void ScheduleFloatingActions()
        {
            if(!FloatingActionsAllowed)return;
            if(KeepFloatingActions)
            {
                hideActions.Stop();
                if(PointerKeepsActions && (floatingActions==null || !floatingActions.IsVisible) && !revealActions.IsEnabled)
                    revealActions.Start();
            }
            else
            {
                revealActions.Stop();
                if(floatingActions!=null && floatingActions.IsVisible && !hideActions.IsEnabled)hideActions.Start();
            }
        }

        void RefreshFloatingPreferences()
        {
            if(revealActions==null || closing)return;
            if(floatingPalette!=settings.Appearance)
            {floatingPalette=settings.Appearance;StyleFloatingSurfaces();}
            if(!FloatingActionsAllowed){HideFloatingActions();return;}
            if(settings.Experience.FloatingActions==1)ShowFloatingActions();
            else
            {
                pointerNear=false;
                if(settings.Experience.FloatingActions==2)HideFloatingActions();
                else SampleFloatingProximity(Forms.Cursor.Position);
            }
            PositionFloatingInteraction();
        }

        void ShowFloatingActions()
        {
            if(!FloatingActionsAllowed)return;
            if(floatingActions==null)CreateFloatingActions();
            if(floatingActions.IsVisible)return;
            PositionFloatingInteraction();
            ShowFloatingSurface(floatingActions,actionsSurface);
            PositionFloatingInteraction();
            UpdateFloatingState(true);
        }

        void HideFloatingActions()
        {
            if(revealActions!=null){revealActions.Stop();hideActions.Stop();}
            keyboardActions=false;pointerNear=false;pointerOverActions=false;
            if(floatingActions!=null && floatingActions.IsVisible)floatingActions.Hide();
        }

        void FocusFloatingActions()
        {
            if(settings.Pass){OpenFloatingWriting();return;}
            if(!pet.IsVisible)ShowPet();
            RememberVisualForeground();RememberComputerWindow();
            keyboardActions=true;
            ShowFloatingActions();
            if(floatingActions!=null && floatingActions.IsVisible)
            {floatingActions.Activate();Keyboard.Focus(floatingVoice);}
        }

        Window FloatingSurface(bool activated)
        {
            return new Window{ShowActivated=activated,ShowInTaskbar=false,AllowsTransparency=true,WindowStyle=WindowStyle.None,
                ResizeMode=ResizeMode.NoResize,Background=Brushes.Transparent,Topmost=settings.Top,
                WindowStartupLocation=WindowStartupLocation.Manual,FontFamily=new FontFamily("Segoe UI"),FontSize=14};
        }

        void ShowFloatingSurface(Window host,Border surface)
        {
            double intensity=Math.Max(0,Math.Min(1,settings.Experience.ActionMotion));
            surface.BeginAnimation(UIElement.OpacityProperty,null);
            surface.Opacity=1;
            if(!settings.Experience.ReduceMotion && intensity>0)
                surface.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(1-.8*intensity,1,
                    TimeSpan.FromMilliseconds(80+110*intensity)){FillBehavior=FillBehavior.Stop});
            host.Show();
        }

        static Button FloatingButton(Panel parent,string label,string icon,Action action)
        {
            var path=new Path{Data=Geometry.Parse(icon),StrokeThickness=1.6,StrokeStartLineCap=PenLineCap.Round,
                StrokeEndLineCap=PenLineCap.Round,StrokeLineJoin=PenLineJoin.Round,Width=18,Height=18,Stretch=Stretch.Uniform};
            var button=new Button{Content=path,MinHeight=40,MinWidth=40,ToolTip=label,BorderThickness=new Thickness(0),
                Cursor=Cursors.Hand,Background=Brushes.Transparent,Padding=new Thickness(9),Template=FloatingButtonTemplate};
            path.SetBinding(Shape.StrokeProperty,new System.Windows.Data.Binding("Foreground"){Source=button});
            Automation.SetName(button,label);button.Click+=(s,e)=>action();parent.Children.Add(button);
            return button;
        }
        const string MicIcon="M7,9 V5 A3,3 0 0 1 13,5 V9 A3,3 0 0 1 7,9 M4,9 A6,6 0 0 0 16,9 M10,15 V18 M7,18 H13";
        static readonly ControlTemplate FloatingButtonTemplate=(ControlTemplate)System.Windows.Markup.XamlReader.Parse(@"
<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
 xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Button'>
 <Border x:Name='hit' Margin='2' CornerRadius='18' Background='Transparent' BorderThickness='1' BorderBrush='Transparent'>
  <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
 </Border>
 <ControlTemplate.Triggers>
  <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='hit' Property='Background' Value='#334B60'/></Trigger>
  <Trigger Property='IsPressed' Value='True'><Setter TargetName='hit' Property='Background' Value='#486779'/></Trigger>
  <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='hit' Property='BorderBrush' Value='#A7DFEF'/></Trigger>
 </ControlTemplate.Triggers>
</ControlTemplate>");

        void CreateFloatingActions()
        {
            floatingActions=FloatingSurface(false);
            floatingActions.Width=134;floatingActions.Height=48;
            var row=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center,
                VerticalAlignment=VerticalAlignment.Center};
            actionsSurface=new Border{CornerRadius=new CornerRadius(24),BorderThickness=new Thickness(1),Child=row};
            floatingActions.Content=actionsSurface;
            floatingVoice=FloatingButton(row,"Hablar con Bali",MicIcon,()=>{RememberVisualForeground();RememberComputerWindow();ToggleFloatingVoice();});
            floatingWrite=FloatingButton(row,"Escribir a Bali","M2,4 H16 Q18,4 18,6 V12 Q18,14 16,14 H10 L5,18 V14 H4 Q2,14 2,12 Z M6,8 H14 M6,11 H11",OpenFloatingWriting);
            floatingOptions=FloatingButton(row,"Opciones de Bali","M3,10 H4 M9,10 H10 M15,10 H16",()=>OpenPetMenuAt(floatingOptions));
            floatingActions.SourceInitialized+=(s,e)=>
            {
                Desktop.Styles(new WindowInteropHelper(floatingActions).Handle,false);
                PlaceFloatingSurface(floatingActions,134,48,ref actionsBounds,true);
            };
            KeyboardNavigation.SetTabNavigation(row,KeyboardNavigationMode.Cycle);
            floatingActions.MouseEnter+=(s,e)=>{pointerOverActions=true;hideActions.Stop();};
            floatingActions.MouseLeave+=(s,e)=>{pointerOverActions=false;SampleFloatingProximity(Forms.Cursor.Position);};
            floatingActions.Deactivated+=(s,e)=>{keyboardActions=false;ScheduleFloatingActions();};
            floatingActions.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape){HideFloatingActions();e.Handled=true;}};
            StyleFloatingSurfaces();
        }

        void OpenFloatingWriting(){OpenCompactChat();}

        Brush FloatingFill {get{return FloatingPalette("#102A41","#182235","#212F38","#142637");}}
        Brush FloatingEdge {get{return FloatingPalette("#4A809C","#596F8D","#69818B","#47687B");}}
        Brush FloatingInk {get{return FloatingPalette("#B8EEFF","#C1E5FC","#C6EEDF","#DAEFF6");}}
        Brush FloatingPalette(string classic,string orb,string pixel,string minimal)
        {
            var style=settings.Appearance;
            return ColorOf(style==FaceStyle.Clásico?classic:style==FaceStyle.Orb?orb:style==FaceStyle.RetroPixel?pixel:minimal);
        }
        void StyleFloatingSurfaces()
        {
            if(actionsSurface!=null)
            {
                actionsSurface.Background=FloatingFill;actionsSurface.BorderBrush=FloatingEdge;
                var ink=FloatingInk;floatingActions.Foreground=ink;
                foreach(var button in new[]{floatingVoice,floatingWrite,floatingOptions})button.Foreground=ink;
            }
            StyleCompactSurface();
            StyleInitiativeSurface();
            StylePetLife();
        }
        void PositionFloatingInteraction()
        {
            if(handle==IntPtr.Zero || closing)return;
            if(floatingActions!=null && floatingActions.IsVisible)PlaceFloatingSurface(floatingActions,134,48,ref actionsBounds);
            if(initiativeWindow!=null && initiativeWindow.IsVisible)PlaceFloatingSurface(initiativeWindow,304,initiativeHeight,ref initiativeBounds);
            if(PetPanelVisible)PlaceFloatingSurface(petWindow,PetPanelWidth,petPanelHeight,ref petPanelBounds);
            if(compactWindow!=null && compactWindow.IsVisible)QueueCompactLayout();
        }

        void PlaceFloatingSurface(Window host,int width,int height,ref Drawing.Rectangle previous,bool force=false)
        {
            var target=new WindowInteropHelper(host).Handle;
            if(target==IntPtr.Zero)return;
            var anchor=PetVisualBounds();
            var area=Forms.Screen.FromRectangle(anchor).WorkingArea;
            double scale=Desktop.Scale(handle);
            int gap=(int)Math.Ceiling(7*scale);
            Drawing.Rectangle? avoid=compactWindow!=null && compactWindow.IsVisible && compactWindow.WindowState==WindowState.Normal?
                (Drawing.Rectangle?)Desktop.Bounds(new WindowInteropHelper(compactWindow).Handle):null;
            var bounds=FloatingPosition(area,anchor,(int)Math.Ceiling(width*scale),(int)Math.Ceiling(height*scale),gap,
                settings.Experience.ActionPlacement,avoid);
            if(host.Topmost!=settings.Top)host.Topmost=settings.Top;
            if(force || previous!=bounds || Desktop.Bounds(target)!=bounds)
            {Desktop.PlaceWindow(target,bounds.Location,bounds.Width,bounds.Height);previous=bounds;}
        }

        FloatingInteractionState ReadFloatingState()
        {
            var chat=dialogue.Find("chat");var voice=dialogue.Find("voz");
            if(capture!=null)return FloatingInteractionState.Listening;
            if(busyConversation || transcription!=null || speechPending || FloatingProcessing(chat) || FloatingProcessing(voice))
                return FloatingInteractionState.Processing;
            if(speaking)return FloatingInteractionState.Replying;
            if(WorkflowAwaitsAnswer("chat") || desktopPending!=null && desktopPendingOrigin=="chat" && DateTime.UtcNow<desktopExpires ||
                toolsRouter.AwaitsApproval("chat",DateTime.Now))return FloatingInteractionState.Confirmation;
            if(compactWindow!=null && compactWindow.IsVisible)
                return compactWindow.WindowState==WindowState.Minimized?FloatingInteractionState.Minimized:
                    compactStarted?FloatingInteractionState.Conversation:FloatingInteractionState.Writing;
            if(floatingActions!=null && floatingActions.IsVisible)return FloatingInteractionState.Actions;
            return pointerNear?FloatingInteractionState.Nearby:FloatingInteractionState.Idle;
        }

        static bool FloatingProcessing(DialogueTurn turn)
        {return turn!=null && (turn.Phase==DialoguePhase.Processing || turn.Phase==DialoguePhase.Streaming || turn.Phase==DialoguePhase.Executing);}

        void UpdateFloatingState(bool refresh=false)
        {
            var state=ReadFloatingState();
            if(!refresh && state==currentFloatingState)
            {
                if(UnseenChatConfirmation && !ActionsAreVisible())ShowFloatingActions();
                return;
            }
            currentFloatingState=state;
            RefreshCompactVoiceStatus(state);
            Automation.SetName(face,state==FloatingInteractionState.Listening?"Bali está escuchando":
                state==FloatingInteractionState.Processing?"Bali está procesando":
                state==FloatingInteractionState.Confirmation?"Bali espera una confirmación":"Bali");
            if(floatingVoice!=null)
            {
                Automation.SetName(floatingVoice,state==FloatingInteractionState.Listening?"Cancelar escucha":"Hablar con Bali");
                floatingVoice.ToolTip=Automation.GetName(floatingVoice);
            }
            if(floatingWrite!=null)
            {
                Automation.SetName(floatingWrite,state==FloatingInteractionState.Confirmation?"Ver confirmación pendiente":"Escribir a Bali");
                floatingWrite.ToolTip=Automation.GetName(floatingWrite);
                floatingWrite.Foreground=state==FloatingInteractionState.Confirmation?ColorOf("#FFD995"):floatingActions.Foreground;
            }
            if(UnseenChatConfirmation && !ActionsAreVisible())ShowFloatingActions();
        }

        bool ActionsAreVisible(){return floatingActions!=null && floatingActions.IsVisible;}
    }
}
