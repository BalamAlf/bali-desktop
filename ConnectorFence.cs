using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace BaliDesktop
{
    // Establish a tombstone before a file or a DPAPI secret may change.
    sealed class ConnectorFence
    {
        readonly Func<string,string> read;
        readonly Action<string,string> write;
        readonly HashSet<string> blocked=new HashSet<string>(StringComparer.Ordinal);
        public ConnectorFence(Func<string,string> read,Action<string,string> write){this.read=read;this.write=write;}
        public ConnectorFence(string folder)
        {
            string address;
            using(var sha=SHA256.Create())address=@"Software\BaliDesktop\ConnectorFence\"+
                Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(Path.GetFullPath(folder).ToUpperInvariant())))
                    .TrimEnd('=').Replace('/','_').Replace('+','-');
            read=id=>
            {
                using(var key=Registry.CurrentUser.OpenSubKey(address))
                {
                    if(key==null)return null;
                    var value=key.GetValue(id);
                    if(value!=null && !(value is string))throw new InvalidDataException();
                    return (string)value;
                }
            };
            write=(id,value)=>
            {
                using(var key=Registry.CurrentUser.CreateSubKey(address))
                {if(key==null)throw new IOException();key.SetValue(id,value,RegistryValueKind.String);key.Flush();}
            };
        }
        public bool Allows(string id,string generation)
        {
            if(blocked.Contains(id))return false;
            try
            {
                var recorded=read(id);
                return recorded==null?generation==null:
                    Regex.IsMatch(recorded,@"^[a-f0-9]{32}$") && String.Equals(recorded,generation,StringComparison.Ordinal);
            }
            catch(Exception){return false;}
        }
        public string Advance(string id)
        {
            blocked.Add(id);
            var generation=Guid.NewGuid().ToString("N");
            try
            {
                write(id,generation);
                if(!String.Equals(read(id),generation,StringComparison.Ordinal))return null;
                blocked.Remove(id);return generation;
            }
            catch(Exception){return null;}
        }
    }
}
