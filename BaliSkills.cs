using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.Serialization;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace BaliDesktop
{
    [DataContract] sealed class BaliSkill
    {
        [DataMember] public string Id, Name, Version, Author, Description;
        [DataMember(EmitDefaultValue=false)] public string Stamp;
        [DataMember] public string[] Steps;
        [DataMember] public bool Enabled;

        static readonly string[] Actions={"agenda","pendientes","memoria","obsidian","documentos","github-commits",
            "github-releases","github-incidencias","calendario","correo","cpu","ram","disco","finanzas"};

        public static bool Valid(BaliSkill skill)
        {
            return skill!=null && Regex.IsMatch(skill.Id??"", @"^[a-z][a-z0-9-]{1,38}$") &&
                Regex.IsMatch(skill.Version??"", @"^[0-9]{1,4}\.[0-9]{1,4}\.[0-9]{1,4}$") &&
                Text(skill.Name,65) && Text(skill.Author,65) && Text(skill.Description,350) &&
                skill.Steps!=null && skill.Steps.Length>=1 && skill.Steps.Length<=6 &&
                skill.Steps.Distinct().Count()==skill.Steps.Length && skill.Steps.All(Actions.Contains);
        }

        static bool Text(string text,int length)
        {return !String.IsNullOrWhiteSpace(text) && text.Length<=length && !text.Any(Char.IsControl) && !MemoryBook.LooksSensitive(text);}

        public static BaliSkill Import(string source)
        {
            string manifest;
            if(Directory.Exists(source))
            {
                if(!DesktopPaths.Local(source))throw new InvalidDataException("Carpeta no local.");
                var files=Directory.EnumerateFileSystemEntries(source).Take(4).ToArray();
                if(files.Any(x=>!AllowedFile(Path.GetFileName(x)) || !File.Exists(x) ||
                    !LocalNotesConnector.LocalContent(x) || new FileInfo(x).Length>16000))
                    throw new InvalidDataException("La carpeta solo admite bali-skill.json y SKILL.md.");
                manifest=File.ReadAllText(Path.Combine(source,"bali-skill.json"),Encoding.UTF8);
            }
            else
            {
                if(!source.EndsWith(".zip",StringComparison.OrdinalIgnoreCase) || !LocalNotesConnector.LocalContent(source) ||
                    new FileInfo(source).Length>64000)throw new InvalidDataException("Paquete local ZIP de hasta 64 KB.");
                using(var stream=File.OpenRead(source))
                using(var zip=new ZipArchive(stream,ZipArchiveMode.Read))
                {
                    if(zip.Entries.Count<1 || zip.Entries.Count>2 || zip.Entries.Any(x=>!AllowedFile(x.FullName) || x.Length>16000) ||
                        zip.Entries.Select(x=>x.FullName).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=zip.Entries.Count)
                        throw new InvalidDataException("El ZIP contiene rutas o archivos sin admitir.");
                    var item=zip.GetEntry("bali-skill.json");
                    if(item==null)throw new InvalidDataException("Falta bali-skill.json.");
                    using(var reader=new StreamReader(item.Open(),Encoding.UTF8,true))
                    {
                        var buffer=new char[16001];var count=reader.ReadBlock(buffer,0,buffer.Length);
                        if(count>=buffer.Length)throw new InvalidDataException("Manifiesto demasiado largo.");
                        manifest=new string(buffer,0,count);
                    }
                }
            }
            var document=new JavaScriptSerializer{MaxJsonLength=16000,RecursionLimit=6}.DeserializeObject(manifest) as IDictionary<string,object>;
            var fields=new[]{"id","name","version","author","description","steps"};
            if(document==null || document.Count!=fields.Length || fields.Any(x=>!document.ContainsKey(x)))
                throw new InvalidDataException("Campos de manifiesto inválidos.");
            var list=document["steps"] as object[];
            var result=new BaliSkill{Id=document["id"] as string,Name=document["name"] as string,Version=document["version"] as string,
                Author=document["author"] as string,Description=document["description"] as string,
                Steps=list==null?null:list.Select(x=>x as string).ToArray()};
            if(!Valid(result))throw new InvalidDataException("Metadatos o pasos de lectura inválidos.");
            return result;
        }

        static bool AllowedFile(string name){return name=="bali-skill.json" || name=="SKILL.md";}

        public static BaliSkill[] Examples()
        {
            return new[]{
                Example("daily-briefing","Resumen del día","Consulta agenda y pendientes. Incluye correo y calendario si están autorizados para el resumen.","agenda","pendientes","calendario","correo"),
                Example("project-recovery","Retomar proyecto","Recupera referencias locales a un proyecto por nombre.","memoria","obsidian","documentos"),
                Example("github-project-review","Revisión de GitHub","Consulta versiones, cambios e incidencias del repositorio autorizado.","github-releases","github-commits","github-incidencias"),
                Example("document-finder","Buscar documentos","Busca por nombre o contenido en carpetas autorizadas.","documentos"),
                Example("pc-maintenance-review","Estado del equipo","Consulta CPU, RAM y espacio con las herramientas existentes.","cpu","ram","disco"),
                Example("personal-finance-reader","Consulta financiera","Requiere configurar un conector financiero autorizado.","finanzas")
            };
        }

        static BaliSkill Example(string id,string name,string description,params string[] steps)
        {return new BaliSkill{Id=id,Name=name,Description=description,Author="Bali Desktop",Version="1.0.0",Steps=steps};}
    }
}
