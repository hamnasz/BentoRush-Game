using System;
using System.IO;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Text;

namespace SakuraSlice
{
    // Optional automated desktop verification for a dedicated working directory.
    // The default double-click launch always uses the player's normal local save.
    public static class CheckPlay
    {
        private static readonly StringBuilder report=new StringBuilder();
        private static string folder;
        private static Interface ui;
        private static Cafe cafe;
        private static CafeWindow window;
        private static void Require(bool condition,string result)
        {
            if(!condition)throw new InvalidOperationException("Failed — "+result+" at "+cafe.Player.Pos);
            report.AppendLine("PASS  "+result);
        }
        private static void Snap(string key)
        {
            ui.Render();
            using(Bitmap frame=new Bitmap(CafeScene.W,CafeScene.H,PixelFormat.Format32bppPArgb))
            {
                window.DrawToBitmap(frame,new Rectangle(0,0,frame.Width,frame.Height));
                window.Scene.Frame.Surface.Save(Path.Combine(folder,key+".png"),ImageFormat.Png);
            }
        }
        private static void Advance(float seconds)
        {
            int frames=Math.Max(1,(int)Math.Ceiling(seconds*60));
            for(int i=0;i<frames;i++)ui.Step(seconds/frames);
        }
        public static int Run(string dir)
        {
            folder=dir;
            string path=Path.Combine(dir,"test.json");
            Stopwatch sw=Stopwatch.StartNew();
            using(window=new CafeWindow(path,true))
            {
                var handle=window.Handle;
                window.InitializeRestaurant();
                ui=window.ControlsUI;cafe=window.Cafe;
                report.AppendLine("Startup ms "+sw.ElapsedMilliseconds);
                Advance(4.5f);Snap("01-cafe");
                Require(cafe.Sim.Economy.Coins==0&&cafe.Sim.PlayerInventory.Capacity==3,"New café with empty till and three carry slots");
                ui.ClickNamed("guide");Advance(3.3f);Snap("02-bake");
                Require(cafe.Sim.PlayerInventory.Count>0,"Click a station and pick up a freshly baked pizza");
                ui.ClickNamed("guide");Advance(3.6f);Snap("03-counter");
                Require(cafe.Sim.Economy.Served>=1,"Serve a real queued diner");
                ui.ClickNamed("guide");Advance(1.8f);Snap("04-till");
                Require(cafe.Sim.Economy.Coins>=10,"Collect a payment");
                ui.ClickNamed("shop");Snap("05-shop");
                ui.ClickNamed("staff");Snap("06-team");
                ui.ClickNamed("finish");
                ui.ClickNamed("pause");Snap("07-pause");
                ui.ClickNamed("prefs");Snap("08-settings");
                ui.ClickNamed("close");ui.ClickNamed("resume");Advance(.2f);
                Require(ui.Menu==ScreenMode.Play,"Open both shops, settings, pause and resume");
                Snap("09-active");
                int washed=0,rushes=0;
                cafe.Sim.Orders.TableCleaned+=delegate(int i){washed++;};
                cafe.Sim.Economy.RushStarted+=delegate{rushes++;};
                for(int round=0;round<12&&cafe.Sim.Economy.Coins<85;round++)
                {
                    Advance(7f);
                    foreach(TableSlot t in cafe.Sim.Orders.Tables)
                        if(t.Phase==TablePhase.Dirty){ui.ClickNamed("Clean"+t.Index);Advance(4.6f);}
                    ui.ClickNamed("Oven0");Advance(4.2f);
                    ui.ClickNamed("Counter0");Advance(4.4f);
                    ui.ClickNamed("Till0");Advance(2f);
                }
                Require(washed>0,"Wash a used table");
                Require(rushes>0,"Start a Cherry Blossom Rush");
                ui.ClickNamed("shop");ui.ClickNamed("item0");ui.ClickNamed("finish");
                Require(cafe.Sim.Upgrades.Has(UpgradeId.CookSpeed),"Upgrade the oven");
                ui.ClickNamed("team");ui.ClickNamed("item0");ui.ClickNamed("finish");
                Require(cafe.Team.Count==1,"Hire first worker");
                Advance(6f);Snap("10-teamplay");
                Require(cafe.Save(),"Write café progress");
                var restored=new Cafe(path,false);
                Require(restored.Team.Count==1&&restored.Sim.Economy.Coins==cafe.Sim.Economy.Coins
                    &&restored.Sim.Upgrades.Has(UpgradeId.CookSpeed),"Restore coins, worker and oven");
                CheckHero.Run(dir,window,report);
                sw.Restart();
                for(int i=0;i<30;i++){ui.Step(1/60f);ui.Render();}
                report.AppendLine("Thirty native frames incl. HUD: "+sw.Elapsed.TotalSeconds+"s");
                report.AppendLine("Sound: "+window.Audio.Status+"; queued "+window.Audio.QueuedBuffers);
                File.WriteAllText(Path.Combine(dir,"playtest.txt"),report.ToString());
            }
            return 0;
        }
    }
}
