using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace BaliDesktop
{
    static class WordDictation
    {
        [StructLayout(LayoutKind.Sequential)] struct GuiInfo{
            public int size,flags;public IntPtr active,focus,capture,menu,move,caret;public int left,top,right,bottom;
        }
        [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr hwnd,out uint process);
        [DllImport("user32.dll")]static extern bool GetGUIThreadInfo(uint thread,ref GuiInfo info);
        [DllImport("user32.dll")]static extern bool IsChild(IntPtr parent,IntPtr child);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetClassName(IntPtr hwnd,StringBuilder name,int size);
        [DllImport("oleacc.dll")]static extern int AccessibleObjectFromWindow(IntPtr hwnd,uint id,ref Guid iid,[MarshalAs(UnmanagedType.IDispatch)]out object window);
        internal static bool Trusted(VisualWindow w){
            if(w==null || !String.Equals(w.App,"WINWORD",StringComparison.OrdinalIgnoreCase))return false;
            try{using(var process=Process.GetProcessById(w.ProcessId)){
                string path=process.MainModule.FileName;
                foreach(var folder in new[]{Environment.SpecialFolder.ProgramFiles,Environment.SpecialFolder.ProgramFilesX86})
                    if(String.Equals(path,Path.Combine(Environment.GetFolderPath(folder),@"Microsoft Office\root\Office16\WINWORD.EXE"),StringComparison.OrdinalIgnoreCase))return true;
            }}catch(System.ComponentModel.Win32Exception){return false;}catch(InvalidOperationException){return false;}catch(ArgumentException){return false;}
            return false;
        }
        internal static bool SameFocus(DictationTarget target){
            uint pid;uint thread=GetWindowThreadProcessId(target.Window.Handle,out pid);
            var info=new GuiInfo{size=Marshal.SizeOf(typeof(GuiInfo))};
            return pid==target.Window.ProcessId && GetGUIThreadInfo(thread,ref info) && info.focus==new IntPtr(target.NativeHandle);
        }
        internal static DictationTarget Prepare(VisualWindow w,string[] excludes,string text=null,DictationTarget expected=null,CancellationToken token=default(CancellationToken))
        {
            if(!Trusted(w) || !VisualWindows.Interactive() || VisualWindows.GetForegroundWindow()!=w.Handle)return null;
            var live=VisualWindows.Inspect(w.Handle);
            if(!w.Same(live) || VisualWindows.Excluded(live,excludes) || ComputerActions.Restricted(live))return null;
            uint pid;uint thread=GetWindowThreadProcessId(w.Handle,out pid);
            var info=new GuiInfo{size=Marshal.SizeOf(typeof(GuiInfo))};
            if(pid!=w.ProcessId || !GetGUIThreadInfo(thread,ref info) || !IsChild(w.Handle,info.focus))return null;
            var name=new StringBuilder(64);GetClassName(info.focus,name,64);
            if(name.ToString()!="_WwG")return null;
            Guid dispatch=new Guid("00020400-0000-0000-C000-000000000046");object obj;
            if(AccessibleObjectFromWindow(info.focus,0xFFFFFFF0,ref dispatch,out obj)!=0 || obj==null)return null;
            dynamic wordWindow=obj,doc=null,range=null;
            try{
                doc=wordWindow.Document;
                if((string)doc.Path!="" || (bool)doc.ReadOnly || (int)doc.ProtectionType!=-1)return null;
                range=doc.Content;
                if((int)range.End>24001)return null;
                string original=(string)range.Text;
                var target=new DictationTarget{Window=w,NativeHandle=info.focus.ToInt32(),Runtime="Word:"+doc.Name,Original=original};
                if(text==null)return target;
                if(expected==null || original!="\r" || expected.Original!=original || expected.NativeHandle!=target.NativeHandle ||
                    expected.Runtime!=target.Runtime || VisualWindows.GetForegroundWindow()!=w.Handle)return null;
                var last=new GuiInfo{size=info.size};if(!GetGUIThreadInfo(thread,ref last) || last.focus!=info.focus)return null;
                token.ThrowIfCancellationRequested();
                range.SetRange(0,0);range.InsertAfter(text.Replace("\r\n","\n").Replace("\n","\r"));
                return target;
            }finally{
                if(range!=null)Marshal.ReleaseComObject(range);
                if(doc!=null)Marshal.ReleaseComObject(doc);
                Marshal.ReleaseComObject(obj);
            }
        }
    }
}