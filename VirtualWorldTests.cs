using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Controls;

namespace BaliDesktop
{
    static partial class Tests
    {
        static void WorldRules(TextWriter log)
        {
            var settings=new Settings{VirtualPet=new VirtualPetProgress{Enabled=true,Experience=22,Contacts=9,
                Food=88,Rest=91,Energy=90,Fun=95,Activity=PetActivity.ObservarVentana,Zone=RoomZone.Window}};
            var pet=new BaliLifeEngine(settings,27);
            var progress=pet.PetProgress;
            var utc=DateTime.UtcNow;
            var items=BaliLifeEngine.WorldCatalog;
            Check(progress.World==null && progress.Experience==22 && progress.Contacts==9 &&
                progress.Activity==PetActivity.ObservarVentana && progress.Zone==RoomZone.Window,
                "La migración mantiene los datos virtuales anteriores",log);
            Check(items.Select(x=>x.Id).Distinct().Count()==items.Length && items.Select(x=>x.Shelf).Distinct().Count()==6
                && items.All(x=>x.Symbol.Length>0 && x.Name.Length>0),"Los objetos tienen identidad, símbolo y seis categorías",log);
            var apple=items.Single(x=>x.Id=="apple");
            Check(pet.StockFor(apple)==3 && pet.UseWorldItem(apple,utc) && pet.StockFor(apple)==2,
                "Consumir un alimento descuenta una unidad de la despensa",log);
            var draft=pet.World.Design.Copy();draft.Shell=1;draft.Gear[(int)GearSlot.Crown]="phones";
            draft.Gear[(int)GearSlot.Eyes]="visor";draft.Room[(int)RoomSlot.Cuadro]=1;
            draft.Room[(int)RoomSlot.Alfombra]=1;
            Check(pet.World.Design.Shell==0 && pet.SaveWorldDesign(draft,utc) &&
                pet.World.Design.Has(GearSlot.Crown,"phones") && !pet.World.Design.Has(GearSlot.Eyes,"visor") &&
                pet.World.Design.At(RoomSlot.Cuadro)==0 && pet.World.Design.At(RoomSlot.Alfombra)==1,
                "La vista previa está aislada y los objetos bloqueados no se pueden equipar",log);
            draft=pet.World.Design.Copy();draft.Room[(int)RoomSlot.Plantas]=2;pet.SaveWorldDesign(draft,utc);
            Check(!pet.PetAction(PetActivity.CuidarPlanta,utc) && pet.World.Design.At(RoomSlot.Plantas)==2,
                "Retirar plantas libera su sitio y evita iniciar el cuidado manual",log);
            progress.Updated=utc;progress.Activity=PetActivity.Leer;progress.ActivityUntil=utc.AddSeconds(1);
            pet.World.Autonomous=true;int xp=progress.Experience;
            pet.TickPet(utc.AddSeconds(25),false);pet.TickPet(utc.AddSeconds(46),false);
            Check(progress.Experience==xp+2 && pet.Interest(PetActivity.Leer)==1 && !pet.World.Autonomous
                && pet.World.Journal.Any(x=>x.Text.Contains("iniciativa propia")),
                "Finalizar una actividad autónoma otorga experiencia una vez y alimenta una afición ficticia",log);
            progress.Experience=39;pet.PetAction(PetActivity.Cariño,utc.AddMinutes(2));
            Check(pet.World.Journal.Any(x=>x.Text.Contains("Estación de porcelana")) &&
                pet.World.Journal.Any(x=>x.Text.Contains("nivel 2")), "Cruzar un umbral desbloquea un mueble y registra el nuevo nivel",log);
            for(int i=0;i<30;i++)
            {
                draft=pet.World.Design.Copy();draft.Shell=(draft.Shell+1)%3;
                pet.SaveWorldDesign(draft,utc.AddHours(i+1));
            }
            var replica=new BaliLifeEngine(LocalJson.Clone(settings),27);
            Check(replica.World.Journal.Count==24 && replica.World.Design.At(RoomSlot.Plantas)==2 &&
                replica.World.Design.Has(GearSlot.Crown,"phones") && replica.StockFor(apple)==2 &&
                replica.Interest(PetActivity.Leer)==1 && settings.Memory.Interactions==0,
                "Persisten diseño, despensa, aficiones y diario acotado, separados de la memoria del asistente",log);
        }
    }

    sealed partial class BaliApp
    {
        double worldTestStarted,continuityCpu;
        long continuityRam;
        bool worldSawMovement,worldCaughtAutonomy;
        PetActivity worldObservedActivity;
        int worldXpBefore,worldStockBefore;

        void BeginWorldValidation(double now)
        {
            life.PetProgress.Experience=70;
            nextRoomClock=now+180;
            SetRoomLighting(RoomLight.Morning,now,true);
            PetClickTest(worldTabs[(int)WorldPage.Personalizacion]);
            ClickWorldChoice("Cobre");ClickWorldChoice("Ámbar");ClickWorldChoice("Mate");
            ClickWorldChoice("Auriculares");ClickWorldChoice("Rostro");ClickWorldChoice("Gafas digitales");
            ClickWorldChoice("Espalda");ClickWorldChoice("Mochila de herramientas");
            ClickWorldChoice("Pecho");ClickWorldChoice("Insignia de taller");
            ClickWorldChoice("Muñeca");ClickWorldChoice("Pulsera luminosa");
            SmartResult(worldDraft.Shell==1 && worldDraft.Gear.Count(x=>x!=null)==5 && life.World.Design.Shell==0,
                "WPF muestra cinco accesorios y acabados en la vista previa sin guardarlos aún");
            Capture(petWindow,"preview4-personalizacion.png");
            ClickWorldChoice("Guardar");
            SmartResult(life.World.Design.Shell==1 && life.World.Design.Has(GearSlot.Eyes,"glasses") && worldDraft==null,
                "Guardar aplica el equipamiento a la misma habitación");
            PetClickTest(worldTabs[(int)WorldPage.Decoracion]);
            ClickWorldChoice("Colcha verde de lino");ClickWorldChoice("Alfombra");ClickWorldChoice("Alfombra granate");
            ClickWorldChoice("Lámpara");ClickWorldChoice("Lámpara verde de taller");ClickWorldChoice("Vista de noche");
            SmartResult(roomLight==RoomLight.Night && life.World.Design.At(RoomSlot.Alfombra)==0 && worldDraft.At(RoomSlot.Alfombra)==1,
                "El cuarto muestra de noche una decoración todavía sin aplicar");
            Capture(petWindow,"preview4-decoracion-noche.png");
            ClickWorldChoice("Cancelar");
            SmartResult(worldDraft==null && life.World.Design.At(RoomSlot.Alfombra)==0 && !decorLight.HasValue,
                "Cancelar descarta la decoración y restaura la iluminación del reloj local");
            PetClickTest(worldTabs[(int)WorldPage.Decoracion]);
            ClickWorldChoice("Cama");ClickWorldChoice("Colcha verde de lino");ClickWorldChoice("Alfombra");ClickWorldChoice("Alfombra granate");
            ClickWorldChoice("Plantas");ClickWorldChoice("Helechos de repisa");ClickWorldChoice("Lámpara");ClickWorldChoice("Lámpara verde de taller");
            ClickWorldChoice("Cuadro");ClickWorldChoice("Grabado de la órbita");ClickWorldChoice("Guardar");
            SetRoomLighting(RoomLight.Afternoon,now,true);
            SmartResult(life.World.Design.At(RoomSlot.Alfombra)==1 && life.World.Design.At(RoomSlot.Cuadro)==1,
                "Aplicar conserva las variantes y los puntos de interacción de la escena");
            Capture(petWindow,"preview4-habitacion.png");
            var p=life.PetProgress;
            p.Food=98;p.Rest=98;p.Energy=96;p.Fun=92;
            nextRoomClock=now+180;
            worldTestStarted=now;continuityCpu=CurrentCpuTime();
            using(var proc=System.Diagnostics.Process.GetCurrentProcess())continuityRam=proc.WorkingSet64;
            PetClickTest(worldTabs[(int)WorldPage.Decoracion]);ClickWorldChoice("Vista de día");
            PetSample(now);petTestStage=60;
        }

        void ClickWorldChoice(string name)
        {
            var button=worldPanel.Children.OfType<Panel>().SelectMany(x=>x.Children.OfType<Button>())
                .Single(x=>(string)x.Content==name);
            if(!button.IsEnabled)throw new InvalidOperationException("Control desactivado: "+name);
            PetClickTest(button);
        }

        void WorldValidationTick(double now)
        {
            var p=life.PetProgress;
            switch(petTestStage)
            {
                case 60:
                    if(now-petTestAt<SampleFor)return;
                    PetMeasure("Modo decoración, vista previa",now);
                    ClickWorldChoice("Cancelar");
                    PetClickTest(worldTabs[(int)WorldPage.Inventario]);
                    ClickWorldChoice("Alimentos");
                    var apple=BaliLifeEngine.WorldCatalog.Single(x=>x.Id=="apple");
                    worldStockBefore=life.StockFor(apple);
                    ClickWorldChoice(apple.Symbol+"  "+apple.Name+" · "+worldStockBefore);
                    petTestStage=63;break;
                case 63:
                    if(roomArrival!=null)return;
                    var food=BaliLifeEngine.WorldCatalog.Single(x=>x.Id=="apple");
                    SmartResult(life.StockFor(food)==worldStockBefore-1 && p.Activity==PetActivity.Comer,
                        "El inventario WPF utiliza alimentos y refleja la cantidad restante");
                    ClickWorldChoice("Accesorios");
                    Capture(petWindow,"preview4-inventario.png");
                    PetSample(now);petTestStage=61;break;
                case 61:
                    if(now-petTestAt<SampleFor)return;
                    PetMeasure("Inventario abierto",now);
                    PetClickTest(worldTabs[(int)WorldPage.Habitacion]);
                    p.Food=97;p.Rest=96;p.Fun=93;p.Energy=95;
                    p.Activity=PetActivity.Tranquilo;p.ActivityUntil=DateTime.UtcNow;
                    p.Updated=DateTime.UtcNow.AddSeconds(-20);
                    life.World.Autonomous=false;
                    WorldTestLightTheme();
                    worldXpBefore=p.Experience;
                    PetSample(now);petTestStage=62;break;
                case 62:
                    if(roomTravelAt>=0)worldSawMovement=true;
                    if(!worldCaughtAutonomy && life.World.Autonomous && BaliLifeEngine.Hobbies.Contains(p.Activity) && roomTravelAt<0 &&
                        roomDestination==p.Zone && roomRobot.Stance==StanceFor(p.Activity) && now-roomPoseAt>.5)
                    {
                        worldCaughtAutonomy=true;worldObservedActivity=p.Activity;
                        Capture(petWindow,"preview4-autonomia.png");
                        PetMeasure("Autonomía iniciada y movimiento",now);
                    }
                    if(!worldCaughtAutonomy || p.Experience==worldXpBefore || now-worldTestStarted<100)return;
                    SmartResult(worldSawMovement && worldObservedActivity!=PetActivity.Tranquilo && p.Experience>worldXpBefore &&
                        life.World.Journal.Any(x=>x.Text.Contains("iniciativa propia")),
                        "La rutina normal elige, representa y completa una actividad autónoma con experiencia y diario");
                    PetClickTest(worldTabs[(int)WorldPage.Diario]);Capture(petWindow,"preview4-diario.png");
                    PetClickTest(worldTabs[(int)WorldPage.Estado]);
                    SmartResult(worldPanel.Children.OfType<TextBlock>().Any(x=>x.Text.Contains(BaliLifeEngine.Hobby(worldObservedActivity))),
                        "Estado muestra la afición ficticia adquirida");
                    PetClickTest(worldTabs[(int)WorldPage.Habitacion]);
                    using(var proc=System.Diagnostics.Process.GetCurrentProcess())
                        WriteResult(String.Format("Continuidad WPF · {0:0.0} s · CPU equipo {1:0.00}% · residente inicio {2:0.0} MiB · fin {3:0.0} MiB",
                            now-worldTestStarted,100*(CurrentCpuTime()-continuityCpu)/(now-worldTestStarted)/Environment.ProcessorCount,
                            continuityRam/1048576d,proc.WorkingSet64/1048576d));
                    PetClickTest(petStartGame);PetSample(now);petTestStage=5;break;
            }
        }

        void WorldTestLightTheme()
        {
            var previous=settings.Experience.Theme;
            settings.Experience.Theme=1;StylePetLife();
            PetClickTest(worldTabs[(int)WorldPage.Inventario]);ClickWorldChoice("Juguetes");
            Capture(petWindow,"preview4-tema-claro.png");
            PetClickTest(worldTabs[(int)WorldPage.Habitacion]);
            settings.Experience.Theme=previous;StylePetLife();
        }

        void WorldLayoutCheck(double now)
        {
            settings.Voice=false;settings.Experience.Theme=2;
            TogglePetLife(true);OpenPetLife();BeginWorldValidation(now);
            ClickWorldChoice("Cancelar");
            PetClickTest(worldTabs[(int)WorldPage.Personalizacion]);
            ClickWorldChoice("Acero");ClickWorldChoice("Muñeca");
            petWindow.UpdateLayout();
            var save=worldPanel.Children.OfType<Panel>().SelectMany(x=>x.Children.OfType<Button>()).Single(x=>(string)x.Content=="Guardar");
            var bottom=save.TransformToAncestor(petSurface).Transform(new System.Windows.Point(0,save.ActualHeight));
            SmartResult(bottom.Y<=petSurface.ActualHeight && bottom.Y>0 && petScroll.VerticalOffset==0,
                "Personalización muestra Guardar y Cancelar sin desplazar el cuarto en la pantalla de prueba");
            Capture(petWindow,"preview4-personalizacion-compacta.png");
            ClickWorldChoice("Cancelar");
            SmartResult(life.World.Design.Shell==1,"Cancelar el cambio de acabado conserva la carcasa guardada");
            Shutdown(smartFailed?1:0);
        }

        void WorldRestoreCheck()
        {
            var w=life.World;
            SmartResult(w.Design.Shell==1 && w.Design.Has(GearSlot.Eyes,"glasses") &&
                w.Design.Has(GearSlot.Back,"pack") && w.Design.At(RoomSlot.Alfombra)==1 &&
                life.StockFor(BaliLifeEngine.WorldCatalog.Single(x=>x.Id=="apple"))<3 &&
                w.Journal.Any(x=>x.Text.Contains("iniciativa propia")) && w.Interests.Count>0,
                "Reinicio WPF conserva los accesorios, variantes, consumibles, aficiones y diario");
        }
    }
}

