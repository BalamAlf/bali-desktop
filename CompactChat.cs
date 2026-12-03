using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Automation=System.Windows.Automation.AutomationProperties;
using Forms=System.Windows.Forms;
using Drawing=System.Drawing;

namespace BaliDesktop
{
    sealed partial class BaliApp
    {
        Window compactWindow;
        TextBox compactInput, compactLive;
        TextBlock compactStatus, compactProvider;
        StackPanel compactMessages, compactApproval;
        ScrollViewer compactScroll;
        readonly System.Collections.Generic.Dictionary<ChatLine,FrameworkElement> compactItems=
            new System.Collections.Generic.Dictionary<ChatLine,FrameworkElement>();
        bool compactTypedContext, compactVoiceTurn, compactExpanded;
        string compactApprovalKey;
        ContextMenu petMenu;

        const double ComposerWidth=345, ComposerHeight=120;
        Border compactSurface;
        FrameworkElement compactHeaderActions,compactDetails,compactComposer,compactHeader;
        RowDefinition compactHistoryRow;
        StackPanel compactHistory;
        Button compactClose,compactMic,compactSend,compactExpand,compactCancel;
        bool compactStarted,compactLayoutQueued,compactBottomPending;
        string compactMessageStatus="Listo para conversar";
        int compactSide;

        void OpenCompactChat()
        {
            if(compactWindow==null || !compactWindow.IsActive)
            {RememberVisualForeground();RememberComputerWindow();}
            if(settings.Experience.FloatingActions!=1)HideFloatingActions();
            if(compactWindow==null)CreateCompactChat();
            var host=compactWindow;
            if(host.WindowState==WindowState.Minimized)host.WindowState=WindowState.Normal;
            if(!host.IsVisible)ShowFloatingSurface(host,compactSurface);
            host.Activate();compactInput.Focus();RefreshCompact();
            ApplyCompactBounds(false);UpdateFloatingState();
        }

        void CreateCompactChat()
        {
            var host=FloatingSurface(true);
            host.Title="Bali · Escribir";
            if(connectedValidation=="--connected-ui")host.ShowInTaskbar=true;
            host.Width=ComposerWidth;host.Height=ComposerHeight;
            host.Topmost=settings.Experience.ChatTop;
            compactWindow=host;
            var layout=new Grid{Margin=new Thickness(12,9,12,9)};
            layout.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
            layout.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
            compactHistoryRow=new RowDefinition{Height=new GridLength(0)};
            layout.RowDefinitions.Add(compactHistoryRow);
            layout.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});

            var head=new DockPanel();compactHeader=head;layout.Children.Add(head);
            var trailing=new StackPanel{Orientation=Orientation.Horizontal};DockPanel.SetDock(trailing,Dock.Right);head.Children.Add(trailing);
            var windowActions=new StackPanel{Orientation=Orientation.Horizontal};
            compactHeaderActions=windowActions;trailing.Children.Add(windowActions);
            compactExpand=ChatIcon(windowActions,"Ampliar","M3,8 V3 H8 M12,3 H17 V8 M17,12 V17 H12 M8,17 H3 V12",ToggleCompactExpansion);
            ChatIcon(windowActions,"Minimizar","M4,10 H16",()=>host.WindowState=WindowState.Minimized);
            var more=ChatIcon(windowActions,"Opciones","M3,10 H4 M9,10 H10 M15,10 H16",()=>{});
            compactClose=new Button{Content="×",FontSize=16,MinWidth=30,MinHeight=27,BorderThickness=new Thickness(0),
                Background=Brushes.Transparent,Template=FloatingButtonTemplate};
            Automation.SetName(compactClose,"Ocultar conversación");compactClose.Click+=(s,e)=>host.Hide();
            trailing.Children.Add(compactClose);
            head.Children.Add(new TextBlock{Text="Escribir a Bali",FontWeight=FontWeights.SemiBold,
                VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(2,0,0,0)});

            var details=new DockPanel{Margin=new Thickness(2,6,2,1),LastChildFill=true};
            compactDetails=details;Grid.SetRow(details,1);layout.Children.Add(details);
            var extras=new StackPanel{Orientation=Orientation.Horizontal};DockPanel.SetDock(extras,Dock.Right);details.Children.Add(extras);
            CompactButton(extras,"DeepSeek",()=>SendCompact(true));
            compactCancel=ChatIcon(extras,"Cancelar turno","M5,5 H15 V15 H5 Z",()=>CancelDialogue("chat"));
            var labels=new StackPanel{VerticalAlignment=VerticalAlignment.Center};details.Children.Add(labels);
            compactStatus=new TextBlock{Text="Listo para conversar",TextWrapping=TextWrapping.Wrap,MaxHeight=54};
            compactProvider=new TextBlock{Opacity=.76,FontSize=11,TextTrimming=TextTrimming.CharacterEllipsis};
            labels.Children.Add(compactStatus);labels.Children.Add(compactProvider);

            compactHistory=new StackPanel{Margin=new Thickness(0,8,0,0)};
            compactMessages=new StackPanel();
            compactApproval=new StackPanel{Background=ColorOf("#203B4B"),Visibility=Visibility.Collapsed,Margin=new Thickness(0,4,0,6)};
            compactHistory.Children.Add(compactMessages);compactHistory.Children.Add(compactApproval);
            compactScroll=new ScrollViewer{Content=compactHistory,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
            compactScroll.Resources[typeof(ScrollBar)]=CompactScrollbar;
            Automation.SetName(compactScroll,"Mensajes de la conversación");
            Grid.SetRow(compactScroll,2);layout.Children.Add(compactScroll);
            compactScroll.ScrollChanged+=(s,e)=>
            {
                if(compactBottomPending && (e.ExtentHeightChange!=0 || e.ViewportHeightChange!=0))
                    compactScroll.ScrollToEnd();
            };

            var compose=new DockPanel{Margin=new Thickness(0,7,0,0)};
            compactComposer=compose;Grid.SetRow(compose,3);layout.Children.Add(compose);
            var buttons=new StackPanel{Orientation=Orientation.Horizontal};
            DockPanel.SetDock(buttons,Dock.Right);compose.Children.Add(buttons);
            compactMic=FloatingButton(buttons,"Usar micrófono",MicIcon,StartCompactVoice);
            compactSend=FloatingButton(buttons,"Enviar mensaje","M3,9 H15 M10,4 L15,9 L10,14",()=>SendCompact(false));
            var field=new Border{Background=ColorOf("#0C1824"),BorderBrush=ColorOf("#345267"),
                BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(11),Margin=new Thickness(0,0,5,0)};
            compactInput=new TextBox{Foreground=ColorOf("#ECF4F8"),Background=Brushes.Transparent,BorderThickness=new Thickness(0),
                CaretBrush=Brushes.White,Padding=new Thickness(9,7,8,4),TextWrapping=TextWrapping.Wrap,
                AcceptsReturn=true,MaxLength=3000,Height=52,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
            Automation.SetName(compactInput,"Mensaje a Bali");field.Child=compactInput;compose.Children.Add(field);
            compactInput.PreviewKeyDown+=(s,e)=>
            {
                if(e.Key==Key.Enter && (Keyboard.Modifiers&ModifierKeys.Shift)==0){SendCompact(false);e.Handled=true;}
            };

            compactSurface=new Border{CornerRadius=new CornerRadius(18),BorderThickness=new Thickness(1),Child=layout};
            host.Content=compactSurface;
            var menu=new ContextMenu{Placement=PlacementMode.Bottom};
            Action<string,Action> add=(caption,action)=>
            {
                var item=new MenuItem{Header=caption};
                item.Click+=(s,e)=>action();menu.Items.Add(item);
            };
            add("Enviar a DeepSeek",()=>SendCompact(true));
            add("Ampliar o contraer",ToggleCompactExpansion);
            add("Minimizar",()=>host.WindowState=WindowState.Minimized);
            add("Cancelar turno",()=>CancelDialogue("chat"));
            add("Mantener encima",()=>{settings.Experience.ChatTop=!settings.Experience.ChatTop;host.Topmost=settings.Experience.ChatTop;Save();});
            add("Leer respuestas automáticamente",()=>
            {settings.Experience.CompactResponse=settings.Experience.CompactResponse==0?2:0;RefreshCompact();Save();});
            add("Abrir conversación principal",()=>OpenPanel(0));
            add("Nueva conversación",NewDialogue);
            add("Corregir transcripción",()=>
            {
                if(lastSpeech!=null && lastSpeech.HasText){compactInput.Text=lastSpeech.Text;compactInput.Focus();compactInput.SelectAll();}
                else CompactStatus("Todavía no hay una transcripción para revisar.");
            });
            compactSurface.ContextMenu=menu;
            more.Click+=(s,e)=>{menu.PlacementTarget=more;menu.IsOpen=true;};
            host.PreviewKeyDown+=(s,e)=>
            {
                if(e.Key!=Key.Escape)return;
                e.Handled=true;
                if(CompactTurnPending){CancelDialogue("chat");compactInput.Focus();}
                else host.Hide();
            };
            host.Closing+=(s,e)=>{if(!closing){e.Cancel=true;host.Hide();}};
            host.IsVisibleChanged+=(s,e)=>{if(host.IsVisible)QueueCompactLayout();};
            host.StateChanged+=(s,e)=>{if(host.WindowState==WindowState.Normal)QueueCompactLayout();};
            host.SizeChanged+=(s,e)=>PlaceCompactChat();
            host.DpiChanged+=(s,e)=>QueueCompactLayout();
            host.SourceInitialized+=(s,e)=>PlaceCompactChat();
            StyleCompactSurface();
            RefreshCompact();
        }

        void ToggleCompactExpansion()
        {
            compactExpanded=!compactExpanded;
            RefreshCompactPresentation();
            ApplyCompactBounds(true);
        }

        bool CompactTurnPending
        {
            get
            {
                var turn=dialogue.Find("chat");
                return compactVoiceTurn || FloatingProcessing(turn) || compactApprovalKey!=null ||
                    turn!=null && spokenDialogue==turn && (speaking || speechPending);
            }
        }

        void StartCompactVoice()
        {
            if(compactVoiceTurn){CancelDialogue("chat");return;}
            if(floatingActive || busyConversation || capture!=null || transcription!=null || speaking || speechPending)
            {CompactStatus("Ya hay un turno activo. Puedes seguir escribiendo.");return;}
            compactStarted=true;compactTypedContext=false;
            ToggleFloatingVoice();compactVoiceTurn=floatingActive;
            RefreshCompact();
        }

        void QueueCompactLayout(bool follow=false)
        {
            compactBottomPending|=follow;
            if(compactLayoutQueued || compactWindow==null || closing)return;
            compactLayoutQueued=true;
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded,new Action(()=>
            {
                compactLayoutQueued=false;
                ApplyCompactBounds(true);
                if(compactBottomPending && compactScroll!=null)compactScroll.ScrollToEnd();
                Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(()=>compactBottomPending=false));
            }));
        }

        void ApplyCompactBounds(bool animate)
        {
            var host=compactWindow;
            if(host==null || !host.IsVisible || host.WindowState!=WindowState.Normal || closing)return;
            var anchor=PetVisualBounds();
            var area=Forms.Screen.FromRectangle(anchor).WorkingArea;
            var scale=Desktop.Scale(handle);
            double width=Math.Min(area.Width/scale,compactExpanded?610:ComposerWidth);
            double limit=Math.Min(compactExpanded?640:430,area.Height/scale);
            double height=MeasureCompactHeight(width,limit);
            int placement=settings.Experience.ActionPlacement;
            var desired=CompactPosition(area,anchor,width,height,scale,placement);
            if(desired.IntersectsWith(anchor))
            {
                int gap=(int)Math.Ceiling(7*scale);
                double sideWidth=Math.Floor((Math.Max(anchor.Left-area.Left,area.Right-anchor.Right)-gap)/scale);
                double verticalHeight=Math.Floor((Math.Max(anchor.Top-area.Top,area.Bottom-anchor.Bottom)-gap)/scale);
                if(sideWidth>=(compactExpanded?440:280))
                {
                    width=Math.Min(width,sideWidth);
                    height=MeasureCompactHeight(width,limit);
                }
                else if(verticalHeight>=210)height=Math.Min(height,verticalHeight);
                desired=CompactPosition(area,anchor,width,height,scale,placement);
            }
            compactSide=desired.Top>=anchor.Bottom?2:desired.Bottom<=anchor.Top?1:
                desired.Right<=anchor.Left?3:desired.Left>=anchor.Right?4:0;
            if(Math.Abs(host.Width-width)>.5)host.Width=width;
            double previous=host.Height;
            double target=(double)host.GetAnimationBaseValue(Window.HeightProperty);
            if(Math.Abs(target-height)>.5)
            {
                host.BeginAnimation(Window.HeightProperty,null);
                host.Height=height;
                if(animate && !settings.Experience.ReduceMotion && settings.Experience.ActionMotion>0 && Math.Abs(previous-height)>7)
                {
                    var growth=new DoubleAnimation(previous,height,TimeSpan.FromMilliseconds(110+55*settings.Experience.ActionMotion))
                        {FillBehavior=FillBehavior.Stop,EasingFunction=new QuadraticEase{EasingMode=EasingMode.EaseOut}};
                    growth.Completed+=(s,e)=>{if(compactBottomPending)compactScroll.ScrollToEnd();};
                    host.BeginAnimation(Window.HeightProperty,growth);
                }
            }
            PlaceCompactChat();
        }

        double MeasureCompactHeight(double width,double limit)
        {
            if(compactScroll.Visibility!=Visibility.Visible)return Math.Min(ComposerHeight,limit);
            double inner=Math.Max(1,width-26);
            compactHeader.Measure(new Size(inner,Double.PositiveInfinity));
            compactDetails.Measure(new Size(inner,Double.PositiveInfinity));
            compactComposer.Measure(new Size(inner,Double.PositiveInfinity));
            compactHistory.Measure(new Size(Math.Max(1,inner-10),Double.PositiveInfinity));
            double height=Math.Ceiling(28+compactHeader.DesiredSize.Height+compactDetails.DesiredSize.Height+
                compactComposer.DesiredSize.Height+compactHistory.DesiredSize.Height);
            return Math.Min(limit,Math.Max(compactExpanded?365:ComposerHeight,height));
        }

        static readonly Style CompactScrollbar=(Style)System.Windows.Markup.XamlReader.Parse(@"
<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
       TargetType='ScrollBar'>
 <Setter Property='Width' Value='10'/>
 <Setter Property='Template'>
  <Setter.Value>
   <ControlTemplate TargetType='ScrollBar'>
    <Border Background='#152633' CornerRadius='5' Padding='2,1'>
     <Track x:Name='PART_Track' IsDirectionReversed='True' Orientation='Vertical'>
      <Track.DecreaseRepeatButton>
       <RepeatButton Command='{x:Static ScrollBar.PageUpCommand}' Focusable='False'>
        <RepeatButton.Template><ControlTemplate><Border Background='Transparent'/></ControlTemplate></RepeatButton.Template>
       </RepeatButton>
      </Track.DecreaseRepeatButton>
      <Track.Thumb>
       <Thumb MinHeight='16'>
        <Thumb.Template><ControlTemplate><Border Background='#7396AB' CornerRadius='3'/></ControlTemplate></Thumb.Template>
       </Thumb>
      </Track.Thumb>
      <Track.IncreaseRepeatButton>
       <RepeatButton Command='{x:Static ScrollBar.PageDownCommand}' Focusable='False'>
        <RepeatButton.Template><ControlTemplate><Border Background='Transparent'/></ControlTemplate></RepeatButton.Template>
       </RepeatButton>
      </Track.IncreaseRepeatButton>
     </Track>
    </Border>
   </ControlTemplate>
  </Setter.Value>
 </Setter>
</Style>");

        Drawing.Rectangle CompactPosition(Drawing.Rectangle area,Drawing.Rectangle anchor,double width,double height,double scale,int side)
        {
            return FloatingPosition(area,anchor,(int)Math.Ceiling(width*scale),(int)Math.Ceiling(height*scale),
                (int)Math.Ceiling(7*scale),side,settings.Experience.FloatingActions==1 && ActionsAreVisible()?
                    (Drawing.Rectangle?)actionsBounds:null);
        }

        void PlaceCompactChat()
        {
            var host=compactWindow;
            if(host==null || host.WindowState!=WindowState.Normal || closing)return;
            var target=new WindowInteropHelper(host).Handle;
            if(target==IntPtr.Zero)return;
            var anchor=PetVisualBounds();
            var area=Forms.Screen.FromRectangle(anchor).WorkingArea;
            double scale=Desktop.Scale(handle);
            var bounds=CompactPosition(area,anchor,host.Width,host.Height,scale,compactSide==0?settings.Experience.ActionPlacement:compactSide);
            if(Desktop.Position(target)!=bounds.Location)Desktop.MoveWindow(target,bounds.Location);
        }

        void StyleCompactSurface()
        {
            if(compactWindow==null)return;
            compactWindow.Foreground=FloatingInk;
            compactSurface.Background=FloatingFill;
            compactSurface.BorderBrush=FloatingEdge;
            foreach(var button in new[]{compactClose,compactMic,compactSend})button.Foreground=FloatingInk;
            var menu=compactSurface.ContextMenu;
            menu.Foreground=FloatingInk;menu.Background=FloatingFill;
            menu.Resources=ExperienceResources(FloatingInk,FloatingFill,FloatingEdge);
        }

        Button ChatIcon(Panel row,string label,string icon,Action click)
        {
            var item=FloatingButton(row,label,icon,click);
            item.MinWidth=30;item.MinHeight=27;
            item.SetBinding(Control.ForegroundProperty,new Binding("Foreground"){Source=compactWindow});
            return item;
        }

        Button CompactButton(Panel row,string label,Action click)
        {
            var item=new Button{Content=label,MinHeight=28,Padding=new Thickness(8,1,8,1),
                Margin=new Thickness(0,2,4,2),Background=Brushes.Transparent,Template=FloatingButtonTemplate};
            item.SetBinding(Control.ForegroundProperty,new Binding("Foreground"){Source=compactWindow});
            item.Click+=(s,e)=>click();row.Children.Add(item);return item;
        }
        void SendCompact(bool online)
        {
            if(compactInput==null || String.IsNullOrWhiteSpace(compactInput.Text))return;
            compactStarted=true;
            compactTypedContext=true;
            if(SubmitTyped(compactInput.Text.Trim(),online,"chat"))compactInput.Clear();
            RefreshCompactPresentation();
            if(compactWindow.IsActive)compactInput.Focus();
        }
        TextBox MessageText(string body,bool code=false)
        {
            var text=new TextBox{Text=body,IsReadOnly=true,TextWrapping=TextWrapping.Wrap,AcceptsReturn=true,
                BorderThickness=new Thickness(0),Background=Brushes.Transparent,
                FontFamily=new FontFamily(code?"Consolas":"Segoe UI"),Padding=new Thickness(0,3,0,3)};
            text.SetBinding(Control.ForegroundProperty,new Binding("Foreground"){Source=compactWindow});
            text.PreviewMouseWheel+=(s,e)=>
            {
                if(compactScroll.ScrollableHeight<=0)return;
                compactScroll.ScrollToVerticalOffset(compactScroll.VerticalOffset-e.Delta*.36);
                e.Handled=true;
            };
            return text;
        }
        FrameworkElement CompactMessage(ChatLine message)
        {
            bool user=message.Role=="user";
            var current=new StackPanel{Margin=new Thickness(10,7,10,6)};
            current.Children.Add(new TextBlock{Text=user?"Tú":"Bali",FontWeight=FontWeights.SemiBold});
            var parts=message.Text.Split(new[]{"```"},StringSplitOptions.None);
            for(int i=0;i<parts.Length;i++)
            {
                string body=parts[i].TrimEnd();
                if(i%2==1)
                {
                    int newline=body.IndexOf('\n');
                    if(newline>=0 && Regex.IsMatch(body.Substring(0,newline).Trim(),@"^[a-zA-Z0-9_+#.-]{1,24}$"))
                        body=body.Substring(newline+1);
                }
                if(body.Length>0)current.Children.Add(MessageText(body,i%2==1));
            }
            if(message.Role=="assistant")
            {
                var row=new WrapPanel();current.Children.Add(row);
                CompactButton(row,"Copiar",()=>{try{Clipboard.SetText(message.Text);}catch(System.Runtime.InteropServices.ExternalException){CompactStatus("Portapapeles ocupado. Intenta de nuevo.");}});
                if(message.OpenSource!=null)CompactButton(row,"Abrir fuente",message.OpenSource);
                CompactButton(row,"Escuchar",()=>{if(capture==null && transcription==null)Play(SpokenQuestion.ForSpeech(message.Text));});
            }
            return new Border{Child=current,CornerRadius=new CornerRadius(11),Margin=new Thickness(0,0,0,6),
                Background=ColorOf(user?"#0F1F2C":"#203747")};
        }
        void RefreshCompact()
        {
            if(compactMessages==null)return;
            bool bottom=compactScroll.ScrollableHeight-compactScroll.VerticalOffset<30;
            bool changed=false;
            foreach(var item in compactItems.Keys.Where(x=>!session.Contains(x)).ToArray())
            {compactMessages.Children.Remove(compactItems[item]);compactItems.Remove(item);changed=true;}
            foreach(var item in session.Where(x=>!compactItems.ContainsKey(x)))
            {
                var row=CompactMessage(item);
                compactItems[item]=row;compactMessages.Children.Insert(compactItems.Count-1,row);changed=true;
            }
            string partial=onlineDialogue==null?null:onlineDialogue.Partial;
            if(String.IsNullOrEmpty(partial) && compactLive!=null)
            {compactMessages.Children.Remove(compactLive);compactLive=null;changed=true;}
            else if(!String.IsNullOrEmpty(partial))
            {
                if(compactLive==null){compactLive=MessageText(partial);compactMessages.Children.Add(compactLive);changed=true;}
                else if(compactLive.Text!=partial){compactLive.Text=partial;changed=true;}
            }
            compactProvider.Text=(settings.Intelligence.Enabled && settings.Intelligence.Verified?"DeepSeek para preguntas generales":"Proveedor local")+
                " · "+(settings.Experience.CompactResponse==0?"Sin locución":"Con locución");
            var privacy=settings.Intelligence;
            compactProvider.ToolTip="Enviar y Enter resuelven primero los comandos locales. Si DeepSeek está verificado, recibe tu consulta general"+(privacy.VoiceTopicContext?", el tema reciente":"")+
                (privacy.ShareHistory?", últimos mensajes permitidos":"")+(privacy.ShareMemories?", recuerdos aprobados":"")+
                (privacy.ShareState?", estado de Bali":"")+(privacy.ShareHabits?", hábitos autorizados":"")+
                ". Los resultados solo locales quedan fuera del historial enviado.";
            RefreshCompactApproval();
            RefreshCompactVoiceStatus(ReadFloatingState());
            if(changed)QueueCompactLayout(bottom);
        }
        void RefreshCompactApproval()
        {
            if(compactApproval==null)return;
            string text=null,key=null,affirmative="sí",risk="Confirmación local";
            DateTime deadline=DateTime.UtcNow;
            if(WorkflowAwaitsAnswer("chat"))
            {key=workflowPending.Id;text=DescribeWorkflow(workflowPending.Plan);deadline=workflowExpires;risk="Plan · autorización por pasos";}
            else if(desktopPending!=null && desktopPendingOrigin=="chat" && DateTime.UtcNow<desktopExpires)
            {key=desktopPendingTool+desktopExpires.Ticks;text=desktopPendingDescription;deadline=desktopExpires;}
            else
            {
                var pending=toolsRouter.ApprovalCard("chat",DateTime.Now);
                if(pending!=null){key=pending.Item1;text=pending.Item2;deadline=pending.Item3.ToUniversalTime();affirmative="confirma";risk="Acción personal · confirmación";}
            }
            if(key==compactApprovalKey)return;
            compactApprovalKey=key;
            var current=dialogue.Find("chat");
            if(current!=null){current.Confirmation=key;if(key!=null)current.Phase=DialoguePhase.Approval;}
            compactApproval.Children.Clear();compactApproval.Visibility=key==null?Visibility.Collapsed:Visibility.Visible;
            if(key==null){RefreshCompactPresentation();QueueCompactLayout();return;}
            compactApproval.Children.Add(new TextBlock{Text=text+"\n"+risk+" · Vigente hasta "+deadline.ToLocalTime().ToString("HH:mm:ss"),
                TextWrapping=TextWrapping.Wrap,Margin=new Thickness(8,6,8,2)});
            var row=new WrapPanel{Margin=new Thickness(8,0,8,3)};compactApproval.Children.Add(row);
            Action<string> decide=answer=>
            {
                RefreshCompactApproval();
                if(compactApprovalKey!=key)return;
                var draft=compactInput.Text;var caret=compactInput.CaretIndex;
                compactInput.Text=answer;SendCompact(false);
                compactInput.Text=draft;compactInput.CaretIndex=Math.Min(draft.Length,caret);
            };
            CompactButton(row,"Confirmar",()=>decide(affirmative));
            CompactButton(row,"Cancelar confirmación",()=>decide("cancela"));
            RefreshCompactPresentation();QueueCompactLayout(true);
        }
        void CompactStatus(string message)
        {
            if(compactStatus==null)return;
            compactMessageStatus=message==lastSpoken?"Respuesta disponible":message;
            RefreshCompactVoiceStatus(ReadFloatingState());
            RefreshCompactApproval();
        }
        void RefreshCompactVoiceStatus(FloatingInteractionState state)
        {
            if(compactStatus==null)return;
            string status=state==FloatingInteractionState.Listening?"Escuchando…":
                state==FloatingInteractionState.Processing?"Procesando…":
                state==FloatingInteractionState.Replying?"Hablando…":
                state==FloatingInteractionState.Confirmation?"Confirmación pendiente":compactMessageStatus;
            if(compactStatus.Text!=status){compactStatus.Text=status;QueueCompactLayout();}
            RefreshCompactPresentation();
        }

        void RefreshCompactPresentation()
        {
            if(compactScroll==null)return;
            var visible=compactStarted || compactExpanded || compactItems.Count>0 || compactLive!=null ||
                compactApprovalKey!=null?Visibility.Visible:Visibility.Collapsed;
            if(compactScroll.Visibility!=visible || compactDetails.Visibility!=visible || compactHeaderActions.Visibility!=visible)
            {
                compactScroll.Visibility=compactDetails.Visibility=compactHeaderActions.Visibility=visible;
                compactHistoryRow.Height=visible==Visibility.Visible?new GridLength(1,GridUnitType.Star):new GridLength(0);
                QueueCompactLayout(true);
            }
            string label=compactExpanded?"Contraer":"Ampliar";
            Automation.SetName(compactExpand,label);compactExpand.ToolTip=label;
            compactCancel.Visibility=CompactTurnPending?Visibility.Visible:Visibility.Collapsed;
        }
        void OpenPetMenu(){OpenPetMenuAt(null);}
        void OpenPetMenuAt(UIElement target)
        {
            RememberVisualForeground();RememberComputerWindow();
            var foreground=ColorOf(LightTheme?"#142839":"#ECF4F8");
            var background=ColorOf(LightTheme?"#F8FAFC":"#142637");
            var menu=new ContextMenu{Placement=target==null?System.Windows.Controls.Primitives.PlacementMode.MousePoint:
                System.Windows.Controls.Primitives.PlacementMode.Top,PlacementTarget=target,Background=background,Foreground=foreground,
                Resources=FloatingMenuResources(LightTheme),UseLayoutRounding=true,SnapsToDevicePixels=true};
            petMenu=menu;
            Action<ItemsControl,string,Action> add=(parent,name,click)=>
            {
                var item=new MenuItem{Header=name};
                item.Click+=(s,e)=>click();parent.Items.Add(item);
            };
            add(menu,"Hablar con Bali",ToggleFloatingVoice);
            add(menu,"Escribir a Bali",OpenFloatingWriting);
            add(menu,"Acciones de Bali",FocusFloatingActions);
            
            add(menu,"Abrir panel principal",()=>OpenPanel());
            add(menu,"Consultar pendientes",()=>{OpenCompactChat();compactInput.Text="qué pendientes tengo hoy";SendCompact(false);});
            var modes=new MenuItem{Header="Modo · "+settings.Mode};menu.Items.Add(modes);
            foreach(Mode mode in Enum.GetValues(typeof(Mode))){var selected=mode;add(modes,mode.ToString(),()=>ChangeMode(selected));}
            var routines=new MenuItem{Header="Ejecutar rutina"};menu.Items.Add(routines);
            foreach(var routine in workflows.Routines.Where(r=>!r.Disabled).Select(r=>r.Name).Concat(desktopConfig.Routines.Select(r=>r.Name)).Distinct().Take(12))
            {
                var selected=routine;
                add(routines,selected,()=>{OpenCompactChat();compactInput.Text="ejecuta la rutina "+selected;SendCompact(false);});
            }
            if(routines.Items.Count==0)add(routines,"Administrar rutinas",()=>OpenPanel(WorkflowTab));
            var appearances=new MenuItem{Header="Apariencia · "+AppearanceName(settings.Appearance)};menu.Items.Add(appearances);
            foreach(FaceStyle style in Enum.GetValues(typeof(FaceStyle))){var chosen=style;add(appearances,AppearanceName(style),()=>ChangeAppearance(chosen));}
            add(menu,settings.Voice?"Silenciar respuestas de texto":"Activar voz para texto en el panel principal",()=>{settings.Voice=!settings.Voice;
                if(!settings.Voice)settings.Experience.CompactResponse=0;Save();});
            add(menu,"Ocultar temporalmente",HidePet);
            add(menu,"Configuración",()=>OpenPanel(SettingsTab));
            add(menu,"Manual sin conexión",OpenUserManual);
            add(menu,"Salir",()=>{Save();Shutdown();});
            var original=menu.Items.OfType<MenuItem>().ToArray();
            menu.Items.Clear();
            foreach(var title in Sections)
            {
                
                var group=new MenuItem{Header=title,MinWidth=202,Icon=new TextBlock{Text=SectionIcon(title),FontSize=16,FontFamily=new FontFamily("Segoe MDL2 Assets")}};menu.Items.Add(group);
                if(title=="Bali Life"){group.Click+=(s,e)=>OpenWorldDestination();continue;}
                if(title=="Mi día")add(group,"Agenda",()=>OpenPanel(AgendaTab));
                if(title=="Memoria")add(group,"Conocimiento",()=>OpenPanel(AgendaTab+3));
                if(title=="Asistente")add(group,"Herramientas y automatizaciones",()=>OpenPanel(WorkflowTab));
                foreach(var item in original.Where(x=>MenuSection((string)x.Header)==title))group.Items.Add(item);
            }
            var accessibility=new MenuItem{Header="Accesibilidad por voz",MinWidth=202,Icon=new TextBlock{Text="\uE720",FontSize=16,FontFamily=new FontFamily("Segoe MDL2 Assets")}};menu.Items.Add(accessibility);
            add(accessibility,settings.Intelligence.WakeByName?"Desactivar palabra Bali":"Activar palabra Bali",()=>{settings.Intelligence.WakeByName=!settings.Intelligence.WakeByName;if(!settings.Intelligence.WakeByName)StopWake();Save();});
            add(accessibility,settings.Intelligence.ContinuousVoice?"Desactivar conversación continua":"Activar conversación continua",()=>{settings.Intelligence.ContinuousVoice=!settings.Intelligence.ContinuousVoice;Save();});
            add(accessibility,"Iniciar dictado",()=>{if(!floatingActive && capture==null && transcription==null && !speaking && !busyConversation){floatingActive=true;dialogue.Begin("voz",null);BeginDictation();}});
            add(accessibility,"Dictado y permisos",()=>OpenPanel(ComputerTab));
            add(accessibility,"Mostrar números",()=>ShowNumbers(false));
            add(accessibility,"Control visual y permisos",()=>OpenPanel(VisionTab));
            add(accessibility,"Detener escucha y acciones",EmergencyVoiceStop);
            menu.Closed+=(s,e)=>{if(revealActions!=null)ScheduleFloatingActions();};
            menu.IsOpen=true;
        }
        void CompactSettings(Panel page)
        {
            Heading(page,"Conversación flotante");
            var modes=Choice(page,"Respuestas al escribir",new[]{"Solo texto","Solo voz, con texto disponible","Texto y voz"});
            modes.SelectedIndex=Math.Max(0,Math.Min(2,settings.Experience.CompactResponse));
            modes.SelectionChanged+=(s,e)=>{if(modes.SelectedIndex>=0){settings.Experience.CompactResponse=modes.SelectedIndex;Save();}};
            Toggle(page,"Mantener el chat por encima de otras ventanas",settings.Experience.ChatTop,n=>{settings.Experience.ChatTop=n;if(compactWindow!=null)compactWindow.Topmost=n;});
            ActionButton(page,"Abrir conversación flotante",OpenCompactChat);
            ActionButton(page,"Editar vocabulario técnico",()=>OpenPanel(AgendaTab+5));
        }
    }
}
