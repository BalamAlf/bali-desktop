using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Windows.Automation;

namespace BaliDesktop
{
    static class BrowserDraft
    {
        public static readonly string Page=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Borrador.html");
        public static bool Intact(){
            using(var expected=Assembly.GetExecutingAssembly().GetManifestResourceStream("Borrador.html"))
            using(var sha=SHA256.Create())
            {if(expected==null || !File.Exists(Page))return false;using(var actual=File.OpenRead(Page))return sha.ComputeHash(expected).SequenceEqual(sha.ComputeHash(actual));}
        }
        internal static bool SupportedPath(string path)
        {
            if(String.IsNullOrEmpty(path))return false;
            foreach(var root in new[]{Environment.SpecialFolder.ProgramFiles,Environment.SpecialFolder.ProgramFilesX86})
                foreach(var sub in new[]{@"Microsoft\Edge\Application\msedge.exe",@"Google\Chrome\Application\chrome.exe"})
                    if(String.Equals(path,Path.Combine(Environment.GetFolderPath(root),sub),StringComparison.OrdinalIgnoreCase))return true;
            return false;
        }
        internal static bool Browser(VisualWindow w)
        {
            if(w==null || !(w.App.Equals("msedge",StringComparison.OrdinalIgnoreCase) || w.App.Equals("chrome",StringComparison.OrdinalIgnoreCase)))return false;
            try{using(var p=Process.GetProcessById(w.ProcessId)){
                return SupportedPath(p.MainModule.FileName);
            }}catch(System.ComponentModel.Win32Exception){return false;}catch(InvalidOperationException){return false;}catch(ArgumentException){return false;}
        }
        internal static bool LocalField(VisualWindow window,AutomationElement field)
        {
            if(field.Current.AutomationId!="bali-draft" || field.Current.ControlType!=ControlType.Edit || !Intact())return false;
            var parent=field;bool verified=false;
            for(int i=0;i<48 && parent!=null;i++,parent=TreeWalker.RawViewWalker.GetParent(parent)){
                if(new IntPtr(parent.Current.NativeWindowHandle)==window.Handle)return verified;
                if(parent.Current.ControlType!=ControlType.Document)continue;
                if(verified)return false;
                object value;Uri url;
                verified=parent.Current.ProcessId==window.ProcessId && parent.Current.AutomationId=="RootWebArea" &&
                    parent.TryGetCurrentPattern(ValuePattern.Pattern,out value) && ((ValuePattern)value).Current.IsReadOnly &&
                    Uri.TryCreate(((ValuePattern)value).Current.Value,UriKind.Absolute,out url) && url.IsFile && !url.IsUnc &&
                    String.Equals(url.LocalPath,Page,StringComparison.OrdinalIgnoreCase);
                if(!verified)return false;
            }
            return false;
        }
    }
}