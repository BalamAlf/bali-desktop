using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace BaliDesktop
{
    sealed class LocalNotesConnector : IConnectorProvider
    {
        static readonly string[] formats={".md",".txt",".csv",".pdf",".docx"};
        readonly Dictionary<string,IndexEntry> index=new Dictionary<string,IndexEntry>(StringComparer.OrdinalIgnoreCase);
        readonly bool markdown;
        public ConnectorManifest Manifest {get;private set;}

        sealed class IndexEntry
        {
            public DateTime Modified;
            public long Length;
            public Reading Content;
        }

        public LocalNotesConnector(bool markdown)
        {
            this.markdown=markdown;
            Manifest=new ConnectorManifest(markdown?"obsidian":"onedrive",markdown?"Obsidian":"Documentos locales / OneDrive",
                "Carpetas locales autorizadas",true);
        }

        static string[] Roots(string scope)
        {return (scope??"").Split('|').Select(x=>x.Trim().TrimEnd('\\')).Where(x=>x.Length>0).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();}

        public bool ValidScope(string scope)
        {
            var roots=Roots(scope);
            return roots.Length>=1 && roots.Length<=5 && roots.All(root=>root.Length>3 && Directory.Exists(root) && DesktopPaths.Local(root)) &&
                !roots.Any(root=>roots.Any(other=>other!=root && DesktopPaths.Under(root,other)));
        }

        public Task<ConnectorReply> Read(ConnectorGrant grant,string input,string secret,CancellationToken token)
        {return Task.Run(()=>Search(grant,input,token),token);}

        internal static bool LocalContent(string path)
        {
            // Offline, RecallOnOpen and RecallOnDataAccess attributes are inspected before opening content.
            try{return DesktopPaths.Local(path) && ((int)File.GetAttributes(path)&(0x1000|0x40000|0x400000))==0;}
            catch(IOException){return false;}catch(UnauthorizedAccessException){return false;}
        }

        Reading ReadIndexed(FileInfo file,CancellationToken token)
        {
            IndexEntry saved;
            if(index.TryGetValue(file.FullName,out saved) && saved.Modified==file.LastWriteTimeUtc && saved.Length==file.Length)
                return saved.Content;
            var full=PersonalDocuments.Load(file.FullName,token);
            var compact=new Reading{Name=full.Name};
            foreach(var part in full.Parts.Take(30))compact.Add(part.Key,part.Value.Substring(0,Math.Min(600,part.Value.Length)));
            if(index.Count>=160)index.Remove(index.Keys.First());
            index[file.FullName]=new IndexEntry{Length=file.Length,Modified=file.LastWriteTimeUtc,Content=compact};
            return compact;
        }

        ConnectorReply Search(ConnectorGrant grant,string input,CancellationToken token)
        {
            if(!ValidScope(grant.Scope))return ConnectorReply.Denied("La carpeta autorizada no está disponible.");
            var query=(input??"").Trim();
            string extension=null;
            var extensionMatch=Regex.Match(query,@"(?:^|\s)ext:([a-zA-Z0-9]{1,5})(?=\s|$)");
            if(extensionMatch.Success){extension="."+extensionMatch.Groups[1].Value.ToLowerInvariant();query=query.Remove(extensionMatch.Index,extensionMatch.Length);}
            var dateMatch=Regex.Match(query,@"(?:^|\s)desde:(\d{4}-\d{2}-\d{2})(?=\s|$)");
            DateTime since;
            if(dateMatch.Success){
                if(!DateTime.TryParseExact(dateMatch.Groups[1].Value,"yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None,out since))return ConnectorReply.Denied("Fecha inválida. Usa desde:AAAA-MM-DD.");
                query=query.Remove(dateMatch.Index,dateMatch.Length);
            }else since=DateTime.MinValue;
            var terms=Regex.Split(query.Trim(),@"\s+").Where(x=>x.Length>=2).Take(7).ToArray();
            var excluded=(grant.Exclusions??"").Split('|').Select(x=>x.Trim().Replace('/','\\').Trim('\\')).Where(x=>x.Length>0).ToArray();
            var roots=Roots(grant.Scope);
            var matches=new List<Tuple<string,string,DateTime>>();
            var eligible=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int scanned=0,opened=0,unavailable=0,visited=0;
            foreach(string root in roots)
            {
                var pending=new Queue<Tuple<string,int>>();pending.Enqueue(Tuple.Create(root,0));
                while(pending.Count>0 && scanned<500 && visited++<100)
                {
                    token.ThrowIfCancellationRequested();
                    var current=pending.Dequeue();
                    if(!LocalContent(current.Item1))continue;
                    try
                    {
                        foreach(string file in Directory.EnumerateFiles(current.Item1))
                        {
                            token.ThrowIfCancellationRequested();
                            if(++scanned>500)break;
                            string relative=file.Substring(root.Length+1);
                            if(Excluded(relative,excluded))continue;
                            var ext=Path.GetExtension(file).ToLowerInvariant();
                            if(!formats.Contains(ext) || (markdown && ext!=".md") || (extension!=null && extension!=ext))continue;
                            if(!LocalContent(file)){unavailable++;continue;}
                            var info=new FileInfo(file);
                            if(info.LastWriteTime<since)continue;
                            eligible.Add(file);
                            bool filename=terms.All(x=>Has(relative,x));
                            var useful=default(KeyValuePair<string,string>);
                            if(terms.Length>0 && opened<60 && info.Length<=512*1024)
                            {
                                try{
                                    opened++;
                                    var doc=ReadIndexed(info,token);
                                    useful=doc.Parts.Where(p=>terms.Any(x=>Has(p.Key+" "+p.Value,x)) &&
                                        !VisualText.HasSensitiveContent(p.Value) && !MemoryBook.LooksSensitive(p.Value))
                                        .OrderByDescending(p=>terms.Count(x=>Has(p.Key+" "+p.Value,x))).FirstOrDefault();
                                    if(!filename)filename=terms.All(x=>Has(relative,x)||doc.Parts.Any(p=>Has(p.Key+" "+p.Value,x)));
                                }catch(IOException){}catch(UnauthorizedAccessException){}catch(InvalidOperationException){}
                            }
                            if(!filename)continue;
                            string source=Path.GetFileName(root)+" / "+relative+" · "+info.LastWriteTime.ToString("g");
                            if(useful.Value!=null)
                                source+=" · "+useful.Key+"\n"+useful.Value.Substring(0,Math.Min(200,useful.Value.Length)).Trim();
                            matches.Add(Tuple.Create(file,VisualText.LocalDisplay(source),info.LastWriteTimeUtc));
                        }
                        if(current.Item2<5)
                            foreach(string dir in Directory.EnumerateDirectories(current.Item1).Take(100))
                                if(pending.Count<100 && !Path.GetFileName(dir).StartsWith(".",StringComparison.Ordinal) &&
                                    !Excluded(dir.Substring(root.Length+1),excluded) && LocalContent(dir))
                                    pending.Enqueue(Tuple.Create(dir,current.Item2+1));
                    }catch(IOException){}catch(UnauthorizedAccessException){}
                }
            }
            foreach(var stale in index.Keys.Where(x=>!eligible.Contains(x)).ToArray())index.Remove(stale);
            var best=matches.OrderByDescending(x=>x.Item3).Take(6).ToArray();
            return new ConnectorReply{Success=true,Text=(best.Length==0?"No encontré coincidencias en las carpetas autorizadas.":
                String.Join("\n\n",best.Select(x=>x.Item2)))+
                (unavailable>0?"\nArchivos online o no disponibles localmente omitidos: "+unavailable+".":"")+
                (scanned>=500 || opened>=60 || visited>=100?"\nBúsqueda acotada. Usa un filtro más específico.":""),
                Source=Manifest.Name+" · "+roots.Length+" carpeta(s) · lectura local",NotePath=best.Length==1?best[0].Item1:null};
        }

        internal bool CanOpen(ConnectorGrant grant,string file)
        {
            return LocalContent(file) && Roots(grant.Scope).Any(root=>DesktopPaths.Under(root,file) &&
                !Excluded(file.Substring(root.Length+1),(grant.Exclusions??"").Split('|')));
        }

        static bool Excluded(string relative,IEnumerable<string> prefixes)
        {return prefixes.Any(x=>x.Length>0 && (relative.Equals(x,StringComparison.OrdinalIgnoreCase) ||
            relative.StartsWith(x+"\\",StringComparison.OrdinalIgnoreCase)));}
        static bool Has(string value,string term){return value.IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0;}
    }
}
