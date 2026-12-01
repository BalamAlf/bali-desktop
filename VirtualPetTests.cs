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
                pet.SetPetEnabled(true,utc.AddDays(51));p.Rest=95;p.Energy=85;p.Food=45;
                Check(pet.ChooseRoomActivity(10,false)==PetActivity.Comer,"La estación tiene prioridad si baja la alimentación",log);
                p.Food=92;p.Energy=48;
                Check(pet.ChooseRoomActivity(15,false)==PetActivity.Recargar,"La recarga responde a energía virtual baja",log);
                p.Energy=85;
                pet.PetAction(PetActivity.Computadora,utc);
                Check(p.Zone==RoomZone.Desk && LocalJson.Clone(settings).VirtualPet.Zone==RoomZone.Desk,
                    "Una actividad de escritorio guarda su zona y conserva los indicadores",log);
                Check(LivingRoomArt.AtHour(6)==RoomLight.Morning && LivingRoomArt.AtHour(12)==RoomLight.Afternoon &&
                    LivingRoomArt.AtHour(19)==RoomLight.Night && LivingRoomArt.AtHour(5)==RoomLight.Night,
                    "El ciclo local distingue mañana, tarde y noche",log);
                var zones=Enum.GetValues(typeof(RoomZone)).Cast<RoomZone>().Where(z=>z!=RoomZone.Unknown).ToArray();
                var obstacles=new[]{new Rect(.12,.56,.29,.31),new Rect(.43,.15,.30,.16),new Rect(.81,.48,.15,.23),
                    new Rect(.60,.78,.15,.075),new Rect(.56,.345,.092,.09),new Rect(.19,.057,.18,.08),new Rect(.79,.08,.13,.18)};
                bool clear=true;
                foreach(var from in zones)foreach(var to in zones.Where(z=>z!=from))
                {
                    var tiles=RoomRoute.Tiles(from,to).ToArray();
                    for(int i=1;i<tiles.Length;i++)
                        for(int sample=0;sample<=20;sample++)
                        {
                            var point=tiles[i-1]+(tiles[i]-tiles[i-1])*(sample/20d);
                            clear&=!obstacles.Any(r=>r.Contains(point));
                        }
                    var path=new RoomRoute(from,to);
                    double heading;
                    clear&=path.Distance>0 && (path.At(path.Distance,out heading)-RoomRoute.Foot(to)).Length<.001;
                }
                Check(clear,"Las rutas de los pies conectan las zonas y evitan las huellas de los muebles",log);
                WorldRules(log);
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
        bool witnessedTravel,capturedWalking;
        const double SampleFor=8;

        void PetMeasure(string label,double now)
        {
            using(var p=Process.GetCurrentProcess())
                WriteResult(String.Format("{0} · {1:0.0} s · CPU equipo {2:0.00}% · residente {3:0.0} MiB · privada {4:0.0} MiB",
                    label,now-petTestAt,100*(CurrentCpuTime()-petTestCpu)/(now-petTestAt)/Environment.ProcessorCount,
                    p.WorkingSet64/1048576d,p.PrivateMemorySize64/1048576d));
        }
        int measuredRoomUpdates;
        double foodBeforeRoomTest;
        void PetSample(double now){measuredRoomUpdates=0;petTestAt=now;petTestCpu=CurrentCpuTime();}
        static void PetClickTest(Button button){button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));}
        Button PetTestButton(Panel row,string label)
        {return row.Children.OfType<Button>().Single(b=>System.Windows.Automation.AutomationProperties.GetName(b)==label);}
        void PetValidationTick(double now)
        {
            try
            {
                if(petValidation=="--room-mouse-check"){
                    if(now>=2 && petTestStage==0){
                        petTestStage=1;TogglePetLife(true);OpenPetLife();
                        life.PetProgress.Experience=70;life.PetProgress.Energy=45;life.PetProgress.Food=50;
                        petWindow.AddHandler(UIElement.PreviewMouseDownEvent,new System.Windows.Input.MouseButtonEventHandler((s,e)=>
                            WriteResult("MOUSE "+e.GetPosition(roomCanvas)+" "+e.OriginalSource.GetType().Name)),true);
                        WriteResult("READY "+roomStudy);
                    }
                    if(petTestStage!=0 && now>=petTestAt){
                        petTestAt=now+.25;
                        var p=life.PetProgress;
                        WriteResult(p.Activity+" "+roomStance+" "+p.Contacts+" "+p.Experience+" "+p.Food+" "+p.Energy+" "+worldPage+" "+careOpen+" "+foodMenuOpen+" "+(p.Sequence==null?"-":String.Join(",",p.Sequence))+" "+p.GamesWon);
                    }
                    if(now>140 || System.IO.File.Exists(System.IO.Path.Combine(testFolder,"done")))Shutdown(0);
                    return;
                }
                if(petValidation=="--room-study-check"){
                    if(now<2)return;
                    if(petTestStage==0){
                        TogglePetLife(true);OpenPetLife();SetRoomLighting(RoomLight.Morning,now,true);
                        petWindow.UpdateLayout();PetSample(now);petTestStage++;return;
                    }
                    if(now-petTestAt<5)return;
                    if(petTestStage==1){
                        PetMeasure("Escena en reposo",now);Capture(petWindow,"estudio.png");
                        SmartResult(petScroll.ScrollableHeight<1,"La habitación cabe sin barra lateral");
                        var bed=sceneSpots[RoomObject.Bed];var shape=(System.Windows.Media.Geometry)bed.Tag;
                        SmartResult(bed.InputHitTest(new Point(.1,.1))==null && bed.InputHitTest(shape.Bounds.Location+(new Vector(shape.Bounds.Width*.5,shape.Bounds.Height*.55)))!=null,"La silueta de la cama acepta el interior y excluye su esquina");
                        bed.Focus();SmartResult(bed.IsKeyboardFocused,"La cama recibe foco de teclado");PetClickTest(bed);
                        PetSample(now);petTestStage++;return;
                    }
                    PetMeasure("Desplazamiento y reposo sobre cama",now);
                    SmartResult(roomRobot.Recline>.95 && roomPosition==RoomAnchor(RoomZone.Bed),"Bali llega a la cama y termina de acostarse");
                    Capture(petWindow,"descanso.png");Shutdown(smartFailed?1:0);return;
                }
                if(now>205)throw new TimeoutException("Prueba de Bali Life.");
                if(petValidation=="--bali-life-layout")
                {
                    if(now>=2)WorldLayoutCheck(now);
                    return;
                }
                if(petValidation=="--bali-life-restore")
                {
                    var saved=life.PetProgress;
                    SmartResult(saved!=null && saved.Enabled && saved.Paused && saved.GamesWon==1 && saved.GameIndex==1 &&
                        saved.Sequence.Length>=3 && saved.Zone==RoomZone.Game && !PetPanelVisible,"Reinicio WPF conserva progreso, zona y partida parcial sin abrir ni reactivar juego");
                    WorldRestoreCheck();
                    OpenPetLife();
                    SmartResult(PetPanelVisible && petActivity.Text.Contains("pausa") && roomPosition==RoomAnchor(RoomZone.Game),
                        "La habitación recupera la posición de la partida pausada");
                    Shutdown(smartFailed?1:0);return;
                }
                if(petTestStage>=60){WorldValidationTick(now);return;}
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
                        var opening=Stopwatch.StartNew();
                        OpenPetLife();petWindow.UpdateLayout();
                        WriteResult("Apertura hasta layout (ms): "+opening.ElapsedMilliseconds);
                        SetRoomLighting(RoomLight.Morning,now,true);nextRoomClock=now+90;
                        SmartResult(petWindow.WindowStyle==WindowStyle.None && panel==null && petBars.Length==5 &&
                            roomArt.IsVisible && roomFace.IsVisible && roomRobot.IsVisible && roomRobot.Stance==RoomStance.Stand,
                            "WPF dibuja el cuerpo completo de pie con el rostro compartido");
                        PetSample(now);petTestStage=22;break;
                    case 22:
                        if(now-petTestAt<5)return;
                        PetMeasure("Habitación abierta, de pie",now);
                        Capture(petWindow,"bali-cuerpo-de-pie.png");
                        foodBeforeRoomTest=life.PetProgress.Food;
                        PetClickTest(PetTestButton(roomCanvas,"Estación de alimentación y recarga"));
                        SmartResult(petFoodRow.IsVisible && petFoodRow.Children.Count==5,"El objeto de alimentación revela sus cinco opciones");
                        PetClickTest(PetTestButton(petFoodRow,"Manzana"));
                        SmartResult(life.PetProgress.Food==foodBeforeRoomTest && roomArrival!=null,"El alimento se aplica al llegar");
                        PetSample(now);petTestStage=3;break;
                    case 3:
                        if(face.SpeechMouth.HasValue && face.SpeechMouth.Value.Opening>.10)testAnimationFrames++;
                        if(roomTravelAt>=0 && roomPosition!=roomFrom && roomPosition!=roomTo)witnessedTravel=true;
                        if(!capturedWalking && roomRobot.Stance==RoomStance.Walk && Math.Abs(roomRobot.Gait)>.55)
                        {Capture(petWindow,"bali-caminando.png");capturedWalking=true;}
                        if(roomArrival!=null || now-petBiteAt<1.65)return;
                        SmartResult(life.PetProgress.Food>foodBeforeRoomTest && life.PetProgress.Activity==PetActivity.Comer,"Alimentar al llegar cambia el estado virtual");
                        PetMeasure("Habitación visible con movimiento",now);
                        WriteResult(String.Format("Actualizaciones de habitación durante movimiento: {0:0.0}/s",measuredRoomUpdates/(now-petTestAt)));
                        SmartResult(testAnimationFrames>5,"El rostro de Bali anima una mordida mientras la voz está inactiva");
                        SmartResult(capturedWalking && witnessedTravel && roomPosition==RoomAnchor(RoomZone.Station),
                            "La marcha articula el cuerpo durante la ruta y llega a la estación");
                        var styles=Enum.GetValues(typeof(FaceStyle)).Cast<FaceStyle>().ToArray();
                        bool all=true;
                        foreach(var style in styles){ChangeAppearance(style);all&=face.StyleVariant==style && roomFace.StyleVariant==style;}
                        SmartResult(all && PetPanelVisible,"La representación de la habitación sigue las cuatro apariencias de Bali");
                        ChangeAppearance(FaceStyle.Minimalista);
                        PetClickTest(PetTestButton(roomCanvas,"Computadora virtual"));
                        SmartResult(roomArrival!=null && requestedRoomZone==RoomZone.Desk &&
                            chatService==null,"La computadora de la habitación activa una actividad local");
                        petTestStage=31;break;
                    case 31:
                        if(roomTravelAt>=0 || roomRobot.Stance!=RoomStance.Sit || now-roomPoseAt<.48)return;
                        SmartResult(roomPosition==RoomAnchor(RoomZone.Desk),"Bali llega al escritorio y se sienta");
                        Capture(petWindow,"bali-escritorio.png");
                        PetClickTest(PetTestButton(roomCanvas,"Ventana · observar"));
                        SmartResult(roomArrival!=null && requestedRoomZone==RoomZone.Window,"La ventana inicia la observación virtual");
                        PetClickTest(PetTestButton(roomCanvas,"Cama · descansar"));
                        SmartResult(roomArrival!=null && requestedRoomZone==RoomZone.Bed,"La cama inicia el descanso");
                        PetSample(now);petTestStage=32;break;
                    case 32:
                        if(roomTravelAt>=0 || roomRobot.Stance!=RoomStance.Sleep || now-roomPoseAt<.5)return;
                        SmartResult(roomPosition==RoomAnchor(RoomZone.Bed) && roomRobot.Recline>.95 && roomRobot.Head.Opacity==1,
                            "Bali adopta una postura horizontal con la pantalla opaca al llegar a la cama");
                        PetSample(now);petTestStage=33;break;
                    case 33:
                        if(now-petTestAt<2.5)return;
                        PetMeasure("Habitación abierta, descansando",now);
                        Capture(petWindow,"bali-durmiendo.png");
                        PetClickTest(PetTestButton(petActionRow,"Despertar"));
                        PetClickTest(roomPet);
                        SmartResult(life.PetProgress.Activity==PetActivity.Cariño,"Acariciar al personaje en la escena conserva su zona");
                        SetRoomLighting(RoomLight.Night,now);
                        PetClickTest(PetTestButton(roomCanvas,"Zona de juegos · memoria visual"));
                        PetSample(now);petTestStage=4;break;
                    case 4:
                        if(roomArrival!=null || petPreviewAt>=0 || roomLightAt>=0)return;
                        PetMeasure("Habitación y minijuego durante transición lumínica",now);
                        SmartResult(roomLight==RoomLight.Night && roomPeriod.Text=="Noche","El escenario completa la transición gradual a la noche");
                        Capture(petWindow,"bali-habitacion-nocturna.png");
                        Capture(petWindow,"bali-minijuego.png");
                        foreach(int symbol in life.PetProgress.Sequence.ToArray())PetClickTest(petSymbols[symbol]);
                        SmartResult(life.PetProgress.GamesWon==1 && petGameHint.Text.Contains("completa"),"Secuencia WPF completa durando tres símbolos y concede puntos locales");
                        var score=life.PetProgress.Experience;
                        TogglePetLife(false);
                        SmartResult(!PetPanelVisible && life.PetProgress.Experience==score,"Desactivar oculta la vista y conserva el progreso");
                        TogglePetLife(true);OpenPetLife();
                        BeginWorldValidation(now);break;
                    case 5:
                        if(roomArrival!=null || petPreviewAt>=0)return;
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
