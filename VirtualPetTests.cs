using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace BaliDesktop
{
    static partial class Tests
    {
        public static int PetRules(string folder)
        {
            Directory.CreateDirectory(folder);
            using(var log=new StreamWriter(Path.Combine(folder,"reglas.txt")))
            try
            {
                var settings=new Settings();
                var pet=new BaliLifeEngine(settings,73);
                var utc=DateTime.UtcNow;
                Check(pet.PetProgress==null && !pet.TickPet(utc,false) &&
                    !pet.FeedPet(BaliLifeEngine.Foods[0],utc),"El perfil habitual anterior carga sin activar ni crear progreso",log);
                var memory=settings.Memory;
                pet.SetPetEnabled(true,utc);
                var p=pet.PetProgress;var energy=p.Energy;
                Check(pet.FeedPet(BaliLifeEngine.Foods[0],utc) && p.Food==94 && p.Energy>energy && p.Experience==2 &&
                    memory.Interactions==0,"Alimentación diferenciada sin cambios en la memoria del asistente",log);
                Check(BaliLifeEngine.Foods.Select(f=>f.Food+"|"+f.Energy+"|"+f.Fun).Distinct().Count()==5,
                    "Cinco alimentos con efectos distintos",log);
                pet.PetAction(PetActivity.Dormir,utc);
                p.Energy=20;p.Rest=25;
                Check(pet.TickPet(utc.AddMinutes(1),false) && p.Energy>20 && p.Rest>25 && p.Activity==PetActivity.Dormir,
                    "El descanso recupera energía y descanso virtuales",log);
                pet.SetPetPaused(true,utc.AddMinutes(1));
                double before=p.Energy;
                pet.RestorePet(utc.AddDays(2));
                Check(!pet.TickPet(utc.AddDays(2),false) && p.Energy==before &&
                    !pet.PetAction(PetActivity.Despertar,utc.AddDays(2)),"Pausa congela necesidades, actividad e interacciones",log);
                pet.SetPetPaused(false,utc.AddDays(2));
                p.Activity=PetActivity.Tranquilo;p.ActivityUntil=utc;
                Check(pet.TickPet(utc.AddDays(2).AddSeconds(25),true) && p.Activity==PetActivity.Dormir,
                    "El motor elige descanso cuando las condiciones virtuales lo justifican",log);
                p.Energy=80;p.Rest=80;p.Fun=40;p.Activity=PetActivity.Tranquilo;p.ActivityUntil=utc;
                Check(pet.TickPet(utc.AddDays(2).AddSeconds(50),false) && p.Activity==PetActivity.Jugar && p.Fun>40,
                    "El motor se entretiene si dispone de energía y tiene poca diversión",log);
                pet.StartPetGame(new Random(10),utc);
                var sequence=p.Sequence.ToArray();
                Check(pet.PlayPetSymbol((sequence[0]+1)%4,utc)==-1 && p.GameIndex==0 &&
                    p.Sequence.SequenceEqual(sequence),"Un error permite repetir sin perder puntos",log);
                foreach(var symbol in sequence)pet.PlayPetSymbol(symbol,utc);
                Check(p.GamesWon==1 && p.BestSequence==3 && p.Sequence==null && p.Experience>=8,
                    "Completar una secuencia da experiencia y diversión locales",log);
                p.GamesWon=10;
                Check(pet.StartPetGame(new Random(10),utc) && p.Sequence.Length==8,"La dificultad progresa hasta ocho símbolos",log);
                pet.CancelPetGame(utc);
                p.Activity=PetActivity.Dormir;p.Energy=20;p.Rest=20;
                p.Updated=utc;
                pet.RestorePet(utc.AddDays(50));
                Check(p.Energy==32 && p.Rest==35,"La recuperación fuera de línea se limita a 15 minutos sin castigar ausencias",log);
                pet.SetPetEnabled(false,utc.AddDays(50));
                var restored=LocalJson.Clone(settings);
                var after=new BaliLifeEngine(restored,73);
                Check(!after.PetRunning && restored.VirtualPet.Experience==p.Experience && !after.TickPet(utc.AddDays(51),false),
                    "Desactivar y recuperar el perfil conserva el progreso sin avanzar",log);
                Check(!InitiativePolicy.CanPresent(2,Mode.Concentrado,false,false,true,true,25,utc,0,0),
                    "Las iniciativas de juego respetan la política de Concentrado",log);
                return 0;
            }
            catch(Exception error){log.WriteLine(error);return 1;}
        }
    }

    sealed partial class BaliApp
    {
        string petValidation;
        int petTestStage;
        double petTestAt,petTestCpu;
        int testAnimationFrames;
        const double SampleFor=8;

        void PetMeasure(string label,double now)
        {
            using(var p=Process.GetCurrentProcess())
                WriteResult(String.Format("{0} · {1:0.0} s · CPU equipo {2:0.00}% · residente {3:0.0} MiB · privada {4:0.0} MiB",
                    label,now-petTestAt,100*(CurrentCpuTime()-petTestCpu)/(now-petTestAt)/Environment.ProcessorCount,
                    p.WorkingSet64/1048576d,p.PrivateMemorySize64/1048576d));
        }
        void PetSample(double now){petTestAt=now;petTestCpu=CurrentCpuTime();}
        static void PetClickTest(Button button){button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));}
        Button PetTestButton(Panel row,string label)
        {return row.Children.OfType<Button>().Single(b=>System.Windows.Automation.AutomationProperties.GetName(b)==label);}
        void PetValidationTick(double now)
        {
            try
            {
                if(now>47)throw new TimeoutException("Prueba de Bali Life.");
                if(petValidation=="--bali-life-restore")
                {
                    var saved=life.PetProgress;
                    SmartResult(saved!=null && saved.Enabled && saved.Paused && saved.GamesWon==1 && saved.GameIndex==1 &&
                        saved.Sequence.Length>=3 && !PetPanelVisible,"Reinicio WPF conserva progreso y una partida parcial sin abrir ni reactivar juego");
                    OpenPetLife();
                    SmartResult(PetPanelVisible && petActivity.Text.Contains("pausa"),"La vista muestra una partida pausada recuperada");
                    Shutdown(smartFailed?1:0);return;
                }
                switch(petTestStage)
                {
                    case 0:
                        if(now<2)return;
                        SmartResult(life.PetProgress==null && !PetPanelVisible,"Bali Life arranca desactivado y sin ventana adicional");
                        settings.Voice=false;settings.Experience.Theme=2;
                        PetSample(now);petTestStage++;break;
                    case 1:
                        if(now-petTestAt<SampleFor)return;
                        PetMeasure("Modo desactivado",now);
                        TogglePetLife(true);PetSample(now);petTestStage++;break;
                    case 2:
                        if(now-petTestAt<SampleFor)return;
                        PetMeasure("Modo activado, panel cerrado",now);
                        OpenPetLife();
                        SmartResult(petWindow.WindowStyle==WindowStyle.None && panel==null && petBars.Length==5 &&
                            petFoodRow.Children.Count==5,"WPF muestra panel compacto con necesidades y cinco alimentos");
                        var food=life.PetProgress.Food;
                        PetClickTest(PetTestButton(petFoodRow,"Manzana"));
                        SmartResult(life.PetProgress.Food>food && life.PetProgress.Activity==PetActivity.Comer,
                            "El botón WPF de alimento cambia el estado virtual");
                        PetSample(now);petTestStage++;break;
                    case 3:
                        if(face.SpeechMouth.HasValue && face.SpeechMouth.Value.Opening>.10)testAnimationFrames++;
                        if(now-petTestAt<1.5)return;
                        PetMeasure("Animación de comer",now);
                        SmartResult(testAnimationFrames>5,"El rostro de Bali anima una mordida mientras la voz está inactiva");
                        foreach(FaceStyle style in Enum.GetValues(typeof(FaceStyle)))ChangeAppearance(style);
                        SmartResult(PetPanelVisible && face.StyleVariant==FaceStyle.RetroPixel && petWindow.IsVisible,
                            "El mismo panel sigue abierto al recorrer las cuatro apariencias");
                        ChangeAppearance(FaceStyle.Minimalista);
                        SmartCapture("bali-life.png",face,petSurface);
                        PetClickTest(PetTestButton(petActionRow,"Descansar"));
                        SmartResult(life.PetProgress.Activity==PetActivity.Dormir,"El botón WPF de descanso actualiza la actividad");
                        PetClickTest(PetTestButton(petActionRow,"Despertar"));
                        PetClickTest(PetTestButton(petActionRow,"Acariciar"));
                        PetClickTest(petStartGame);
                        PetSample(now);petTestStage++;break;
                    case 4:
                        if(petPreviewAt>=0)return;
                        PetMeasure("Memoria visual, presentación de secuencia",now);
                        SmartCapture("bali-life-memoria-visual.png",face,petSurface);
                        foreach(int symbol in life.PetProgress.Sequence.ToArray())PetClickTest(petSymbols[symbol]);
                        SmartResult(life.PetProgress.GamesWon==1 && petGameHint.Text.Contains("completa"),"Secuencia WPF completa durando tres símbolos y concede puntos locales");
                        var score=life.PetProgress.Experience;
                        TogglePetLife(false);
                        SmartResult(!PetPanelVisible && life.PetProgress.Experience==score,"Desactivar oculta la vista y conserva el progreso");
                        TogglePetLife(true);OpenPetLife();PetClickTest(petStartGame);
                        PetSample(now);petTestStage++;break;
                    case 5:
                        if(petPreviewAt>=0)return;
                        PetClickTest(petSymbols[life.PetProgress.Sequence[0]]);
                        life.SetPetPaused(true,DateTime.UtcNow);
                        life.PetProgress.Food=life.PetProgress.Energy=19;
                        ChangeMode(Mode.Concentrado);
                        HidePetLife();OpenFloatingWriting();SendMemoryFixture("Qué pendientes tengo hoy");
                        SmartResult(compactWindow.IsVisible && lastSpoken.Length>0 && chatService==null && usageLedger.Rows.Count==0 &&
                            life.PetProgress.GameIndex==1,"Concentrado y necesidades bajas conservan la respuesta local, sin DeepSeek");
                        Save();Shutdown(smartFailed?1:0);break;
                }
            }
            catch(Exception ex){SmartResult(false,ex.ToString());Shutdown(1);}
        }
    }
}
