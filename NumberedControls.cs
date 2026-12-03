using System;
using System.Linq;
using System.Drawing;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Automation;
using Forms=System.Windows.Forms;

namespace BaliDesktop
{
    sealed class NumberOverlay : Forms.Form
    {
        readonly VisualElement[] items;
        public NumberOverlay(VisualWindow target,VisualElement[] elements)
        {
            items=elements;FormBorderStyle=Forms.FormBorderStyle.None;StartPosition=Forms.FormStartPosition.Manual;
            AutoScaleMode=Forms.AutoScaleMode.None;Bounds=target.Bounds;ShowInTaskbar=false;TopMost=true;
            BackColor=Color.Magenta;TransparencyKey=BackColor;DoubleBuffered=true;
        }
        protected override bool ShowWithoutActivation{get{return true;}}
        protected override Forms.CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x08000000|0x20|0x80;return p;}}
        protected override void OnPaint(Forms.PaintEventArgs e)
        {
            base.OnPaint(e);
            for(int i=0;i<items.Length;i++){
                var point=PointToClient(new Point((int)items[i].Bounds.Left,(int)items[i].Bounds.Top));
                e.Graphics.FillRectangle(Brushes.MidnightBlue,point.X,point.Y,23,19);
                e.Graphics.DrawString((i+1).ToString(),SystemFonts.MenuFont,Brushes.White,point.X+3,point.Y+2);
            }
        }
    }
    sealed partial class BaliApp
    {
        NumberOverlay numberOverlay;
        VisualWindow numberedWindow;
        VisualElement[] numberedItems;
        int numberGeneration;
        AutomationElement observedNumberRoot;
        StructureChangedEventHandler structureChanged;
        AutomationEventHandler textChanged;
        void WatchNumberChanges(VisualWindow window,int generation)
        {
            observedNumberRoot=AutomationElement.FromHandle(window.Handle);
            Action invalidate=()=>Dispatcher.BeginInvoke(new Action(()=>{if(generation==numberGeneration)HideNumbers();}));
            structureChanged=(s,e)=>invalidate();textChanged=(s,e)=>invalidate();
            Automation.AddStructureChangedEventHandler(observedNumberRoot,TreeScope.Subtree,structureChanged);
            Automation.AddAutomationEventHandler(TextPattern.TextChangedEvent,observedNumberRoot,TreeScope.Subtree,textChanged);
        }
        bool checkingNumbers;
        double numbersExpire,nextNumberCheck;
        bool NumbersAllowed {get{return visualSettings.Enabled && visualSettings.Identify && visualSettings.Accessible && toolsRouter.Allowed("vision-local") && ComputerAllows("control-semantico");}}
        void HideNumbers()
        {
            numberGeneration++;
            if(observedNumberRoot!=null){
                try{Automation.RemoveStructureChangedEventHandler(observedNumberRoot,structureChanged);}catch(Exception){}
                try{Automation.RemoveAutomationEventHandler(TextPattern.TextChangedEvent,observedNumberRoot,textChanged);}catch(Exception){}
                observedNumberRoot=null;structureChanged=null;textChanged=null;
            }
            if(numberOverlay!=null){numberOverlay.Dispose();numberOverlay=null;}
            numberedItems=null;numberedWindow=null;
        }
        internal static VisualElement[] NumberChoices(VisualWindow window)
        {
            var read=VisualAccessibility.Read(window,CancellationToken.None);
            if(read.Incomplete || read.Password || read.Modal || VisualText.HasSensitiveContent(read.Text))return new VisualElement[0];
            return read.Elements.Where(x=>x.Enabled && x.Source=="UI Automation" && !String.IsNullOrWhiteSpace(x.Runtime) &&
                (x.CanSelect || x.CanExpand) &&
                !Regex.IsMatch(DesktopCatalog.Normalize(x.Name),@"\b(autoriza|autorizar|acepta|aceptar|concede|aprobar|enviar|pagar|comprar|eliminar|instalar|ejecutar|publicar|terminal|consola|approve|send|delete|pay|install|run)\b") && !x.Bounds.IsEmpty &&
                x.Bounds.Width>0 && x.Bounds.Height>0).OrderBy(x=>x.Bounds.Top).ThenBy(x=>x.Bounds.Left).Take(20).ToArray();
        }
        static bool SameNumbers(VisualElement[] a,VisualElement[] b)
        {return a!=null && b!=null && a.Length==b.Length && a.Zip(b,(l,r)=>l.Runtime==r.Runtime && l.AutomationId==r.AutomationId &&
            l.Name==r.Name && l.Bounds==r.Bounds && l.Kind==r.Kind && l.State==r.State).All(x=>x);}
        bool NumberTargetValid(VisualWindow target)
        {
            if(target==null || !NumbersAllowed || VisualWindows.GetForegroundWindow()!=target.Handle)return false;
            var live=VisualWindows.Inspect(target.Handle);
            return target.Same(live) && target.Bounds==live.Bounds && !ComputerActions.Restricted(live) && !VisualWindows.Excluded(live,visualSettings.Exclusions);
        }
        async void ShowNumbers(bool voiceOrigin)
        {
            HideNumbers();int generation=numberGeneration;var target=ComputerTarget();
            if(!NumberTargetValid(target)){ReportComputer("Necesito una ventana enfocada y permisos de visión y control semántico.",voiceOrigin);return;}
            try{
                var items=await Task.Run(()=>NumberChoices(target));
                if(generation!=numberGeneration || !NumberTargetValid(target))return;
                if(items.Length==0){ReportComputer("No encontré pestañas o menús seguros que numerar.",voiceOrigin);return;}
                numberedWindow=target;numberedItems=items;numberOverlay=new NumberOverlay(target,items);numberOverlay.Show();WatchNumberChanges(target,generation);
                numbersExpire=clock.Elapsed.TotalSeconds+35;nextNumberCheck=0;
                ReportComputer(items.Length+" opciones numeradas.",voiceOrigin);
            }catch(Exception){if(generation==numberGeneration){HideNumbers();ReportComputer("La ventana dejó de estar disponible.",voiceOrigin);}}
        }
        async void NumbersTick(double now)
        {
            if(numberOverlay==null)return;
            if(now>numbersExpire || !NumberTargetValid(numberedWindow)){HideNumbers();return;}
            if(checkingNumbers || now<nextNumberCheck)return;
            nextNumberCheck=now+1;checkingNumbers=true;int generation=numberGeneration;var target=numberedWindow;
            try{var live=await Task.Run(()=>NumberChoices(target));if(generation==numberGeneration && !SameNumbers(numberedItems,live))HideNumbers();}
            catch(Exception){if(generation==numberGeneration)HideNumbers();}finally{checkingNumbers=false;}
        }
        bool RouteNumbers(string key,bool spoken)
        {
            if(key=="oculta los numeros" || key=="oculta numeros"){HideNumbers();ReportComputer("Números ocultos.",spoken);return true;}
            if(key=="muestra numeros" || key=="muestra los numeros" || key=="actualiza los numeros"){ShowNumbers(spoken);return true;}
            var match=Regex.Match(key,@"^(?:selecciona|abre) (?:el )?numero (\w+)$");if(!match.Success)return false;
            var word=match.Groups[1].Value;int n;
            if(!Int32.TryParse(word,out n))n=Array.IndexOf(new[]{"uno","dos","tres","cuatro","cinco","seis","siete","ocho","nueve","diez","once","doce","trece","catorce","quince","dieciseis","diecisiete","dieciocho","diecinueve","veinte"},word)+1;
            if(!NumberTargetValid(numberedWindow) || n<1 || n>numberedItems.Length || (spoken && sttNeedsReview))
            {ReportComputer("Necesito una referencia vigente y clara. Di muestra números.",spoken);return true;}
            var window=numberedWindow;var items=numberedItems;var selected=items[n-1];var ex=visualSettings.Exclusions.ToArray();HideNumbers();
            RunComputer("control-semantico",spoken?"voz":TypedOrigin,"numero|"+selected.Runtime,t=>
                SameNumbers(items,NumberChoices(window))?ComputerActions.Control(window,selected,selected.Kind=="TabItem"?ComputerVerb.Select:ComputerVerb.Expand,ex,t):
                    ComputerResult.Block("La lista de controles cambió."));return true;
        }
    }
}