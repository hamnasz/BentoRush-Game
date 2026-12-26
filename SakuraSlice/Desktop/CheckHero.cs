using System;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Collections.Generic;
using System.Windows.Forms;

namespace SakuraSlice
{
    /// <summary>Continuous motion check for the playable character. Runs only with --qa.</summary>
    public static class CheckHero
    {
        private const int CropW=170,CropH=200;
        public static void Run(string folder,CafeWindow window,StringBuilder report)
        {
            Interface ui=window.ControlsUI;Cafe cafe=window.Cafe;CafeScene scene=window.Scene;HeroGirl hero=scene.Hero;
            ui.ClearInputs();
            Capture(folder,"hero-walk-right",ui,cafe,scene,new[]{Keys.D},new FloorPoint(-4.2f,-1.9f),1.1f,null,report);
            Capture(folder,"hero-walk-front",ui,cafe,scene,new[]{Keys.S},new FloorPoint(-3.6f,2.2f),1.0f,null,report);
            Capture(folder,"hero-run-left",ui,cafe,scene,new[]{Keys.A,Keys.ShiftKey},new FloorPoint(2.4f,-1.6f),1.0f,null,report);
            Capture(folder,"hero-run-away",ui,cafe,scene,new[]{Keys.W,Keys.ShiftKey},new FloorPoint(-1.4f,-4.6f),.8f,null,report);
            Capture(folder,"hero-idle",ui,cafe,scene,new Keys[0],new FloorPoint(-3.7f,1),1.2f,null,report);
            Capture(folder,"hero-wipe",ui,cafe,scene,new Keys[0],new FloorPoint(-3.7f,1),1.2f,"wipe",report);
            Capture(folder,"hero-reach",ui,cafe,scene,new Keys[0],new FloorPoint(-3.7f,1),.6f,"reach",report);
            Capture(folder,"hero-cheer",ui,cafe,scene,new Keys[0],new FloorPoint(-3.7f,1),.93f,"cheer",report);
            cafe.Sim.PlayerInventory.Remove(cafe.Sim.PlayerInventory.Count);cafe.Sim.PlayerInventory.Add(3);
            Capture(folder,"hero-carry-front",ui,cafe,scene,new[]{Keys.S},new FloorPoint(-3.6f,2.2f),1.0f,null,report);
            Capture(folder,"hero-carry-right",ui,cafe,scene,new[]{Keys.D},new FloorPoint(-4.2f,-1.9f),1.0f,null,report);
            cafe.Sim.PlayerInventory.Remove(3);
            Stopwatch room=Stopwatch.StartNew();for(int i=0;i<90;i++){ui.Step(1/60f);scene.Render();}
            report.AppendLine("Ninety scene frames, "+(cafe.Guests.Count+cafe.Team.Count)+" guests and staff: "+(room.Elapsed.TotalMilliseconds/90).ToString("0.0")+" ms each");
            Stopwatch sw=Stopwatch.StartNew();const int n=120;
            for(int i=0;i<n;i++){hero.PoseNow(cafe.Player,false,cafe.Clock+i*.016f);hero.Draw(scene.Frame);}
            report.AppendLine("Room bake after a purchase: "+scene.BakeMilliseconds+" ms");
            report.AppendLine("Player character alone: "+(sw.Elapsed.TotalMilliseconds/n).ToString("0.00")+" ms a frame");
        }
        private static void Capture(string folder,string name,Interface ui,Cafe cafe,CafeScene scene,Keys[] keys,FloorPoint from,float seconds,string action,StringBuilder report)
        {
            const float dt=1/60f;const int cells=8;
            HeroGirl hero=scene.Hero;Walker p=cafe.Player;
            ui.ClearInputs();p.Stop();p.Pos=from;p.Yaw=action==null&&keys.Length==0?161:p.Yaw;if(action!=null)p.Yaw=150;
            for(int i=0;i<40;i++){ui.Step(dt);p.Pos=from;if(action!=null)p.Yaw=150;scene.Render();} // settle
            foreach(Keys k in keys)ui.KeyPress(k);
            if(keys.Length>0)for(int i=0;i<24;i++){ui.Step(dt);scene.Render();}
            int total=(int)(seconds*60);
            float worst=0,low=9,sum=0;int steps=0;string[] toes={"LeftToes","RightToes"};Vector3[] first=new Vector3[2],last=new Vector3[2];bool[] down=new bool[2];int[] held=new int[2];
            if(action!=null)p.PoseAction(action,seconds);
            using(Bitmap sheet=new Bitmap(CropW*cells,CropH,PixelFormat.Format32bppPArgb))
            {
                using(Graphics g=Graphics.FromImage(sheet))
                for(int i=0;i<total;i++)
                {
                    FloorPoint was=p.Pos;ui.Step(dt);if(action!=null)p.Yaw=150;scene.Render();sum+=FloorPoint.Distance(was,p.Pos);
                    for(int f=0;f<2;f++)
                    {
                        Vector3 t=hero.JointAt(toes[f]);low=Math.Min(low,t.y);
                        bool planted=t.y<.066f;
                        if(planted){if(!down[f])first[f]=t;held[f]++;last[f]=t;}
                        else if(down[f]&&held[f]>3){Vector3 d=last[f]-first[f];worst=Math.Max(worst,(float)Math.Sqrt(d.x*d.x+d.z*d.z));steps++;}
                        if(!planted)held[f]=0;
                        down[f]=planted;
                    }
                    if(i*cells/total!=(i-1)*cells/total||i==0)
                    {
                        PointF c=scene.Frame.Screen(p.Pos,1.0f);
                        g.DrawImage(scene.Frame.Surface,new Rectangle(i*cells/total*CropW,0,CropW,CropH),new Rectangle((int)c.X-CropW/2,(int)c.Y-CropH/2-6,CropW,CropH),GraphicsUnit.Pixel);
                    }
                }
                sheet.Save(Path.Combine(folder,name+".png"),ImageFormat.Png);
            }
            ui.ClearInputs();
            if(keys.Length>0)report.AppendLine(name+": "+(sum/seconds).ToString("0.00")+" m/s, "+steps+" full steps, planted foot slides "+(worst*100).ToString("0.0")+" cm at most, lowest toe joint "+(low*100).ToString("0.0")+" cm");
        }
    }
}
