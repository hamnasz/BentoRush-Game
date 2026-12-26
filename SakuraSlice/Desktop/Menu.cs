using System;
using System.Drawing;
using System.Windows.Forms;
using System.Drawing.Drawing2D;
using System.Collections.Generic;

namespace SakuraSlice
{
    public sealed partial class Interface
    {
        private string shopFeedback="";
        private float feedbackUntil;
        private void DrawModal()
        {
            g.FillRectangle(Fill(Alpha(148,Dark)),0,0,1280,800);
            bool catalog=Menu==ScreenMode.Upgrades||Menu==ScreenMode.Team;
            float width=catalog?678:535,height=catalog?680:548;
            float left=(1280-width)/2,top=(800-height)/2;
            using(LinearGradientBrush veil=new LinearGradientBrush(new RectangleF(left,top,width,height),Cream,ColorHex(0xFFEBE3),90))
            using(GraphicsPath baseShape=Outline(left,top,width,height,42))
            {
                Box(left+3,top+11,width,height,42,Alpha(100,Ink));
                g.FillPath(veil,baseShape);
                using(Pen stroke=new Pen(White,4))g.DrawPath(stroke,baseShape);
            }
            string title=Menu==ScreenMode.Upgrades?"Upgrades":Menu==ScreenMode.Team?"Meet the team":
                Menu==ScreenMode.Help?"How to play":Menu==ScreenMode.Sound?"Settings":"Tea break";
            string icon=Menu==ScreenMode.Upgrades?"upgrade":Menu==ScreenMode.Team?"people":
                Menu==ScreenMode.Help?"chef":Menu==ScreenMode.Sound?"settings":"flower";
            Icon(icon,left+56,top+50,65);
            Write(title,left+98,top+46,30,Wine,-1);
            RoundButton("close","×","",left+width-75,top+25,47,47,Peony,Ink,Back);
            if(catalog)DrawCatalog(left,top,Menu==ScreenMode.Team);
            else if(Menu==ScreenMode.Break)
            {
                Icon("chef",640,263,91);
                Write("The ovens are taking a break, too.",640,333,18,Muted,0,false);
                RoundButton("resume","Resume game","",462,373,356,56,Pink,White,delegate{Show(ScreenMode.Play);});
                RoundButton("how","How to play","pizza",462,443,356,52,Paper,Ink,delegate{Show(ScreenMode.Help);});
                RoundButton("prefs","Music & settings","sound",462,509,356,52,Paper,Ink,delegate{Show(ScreenMode.Sound);});
                RoundButton("saveexit","Save & quit","",462,581,356,50,Green,Ink,delegate{if(Game.Save())Exiting=true;else Feedback(Game.Banner);});
                Write("Esc   Resume       F11   Full screen",640,649,15,Muted);
            }
            else if(Menu==ScreenMode.Sound)
            {
                Slider("Music",Game.Music,264,2);
                Slider("Sound effects",Game.Effects,333,3);
                RoundButton("motion",Game.Still?"Reduced motion   ON":"Reduced motion   OFF","flower",
                    430,395,420,54,Game.Still?Green:Paper,Ink,delegate{Game.Still=!Game.Still;Game.Started=true;Game.Save();});
                RoundButton("screen","Toggle full screen","",430,465,420,51,Paper,Ink,delegate{FullscreenRequested=true;});
                RoundButton("save","Save now","heart",430,532,420,51,Peony,Ink,
                    delegate{Game.Started=true;Feedback(Game.Save()?"Game saved":Game.Banner);});
                RoundButton("back","Back","",430,599,420,47,Pink,White,Back);
            }
            else
            {
                string[] captions={"Bake","Serve","Till","Clean"};
                string[] icons={"oven","tray","coin","sparkle"};
                string[] tasks={"Wait near an oven to stack pizzas.","Bring pizza to the serving counter.","Collect payments from the till.","Visit dirty tables to make room."};
                for(int i=0;i<4;i++)
                {
                    int y=247+64*i;
                    Icon(icons[i],433,y,49);
                    Write(captions[i],471,y-1,18,Wine,-1);
                    Write(tasks[i],545,y,16,Ink,-1,false);
                }
                Write("Click a station or move with WASD or arrows.",640,513,17,Ink);
                Write("Shift to run   ·   Space to follow the next task",640,544,16,Muted,0,false);
                Write("Serve five happy guests in a row for bonus tips.",640,575,16,Muted,0,false);
                RoundButton("back","Got it","",474,604,332,49,Pink,White,Back);
            }
            if(feedbackUntil>elapsed)Toast(shopFeedback,704);
        }

        void Feedback(string s){feedbackUntil=elapsed+1.65f;shopFeedback=s;}
        private void Slider(string label,float number,float y,int control)
        {
            Write(label,424,y,18,Ink,-1);
            Progress(573,y-6,263,13,number,ColorHex(0xEDD2D1),Pink);
            Circle(573+263*number,y+2,14,Peony);Circle(573+263*number,y,13,White);Circle(573+263*number,y,9,Pink);
            Write(Math.Round(number*100)+"%",875,y,15,Wine,1);
            Hitbox("volume"+control,551,y-23,300,46,delegate{drag=control;Drag(MouseX,MouseY);});
        }
        private void DrawCatalog(float left,float top,bool employees)
        {
            var u=Game.Sim.Upgrades;
            Icon("coin",left+465,top+48,46);
            Write(Game.Sim.Economy.Coins.ToString("N0"),left+498,top+46,24,Ink,-1);
            if(!employees)
            {
                RoundButton("kitchen","Kitchen & dining","oven",left+30,top+91,303,44,Page==0?Pink:White,Page==0?White:Ink,delegate{Page=0;});
                RoundButton("expand","Space & decor","flower",left+345,top+91,303,44,Page==1?Pink:White,Page==1?White:Ink,delegate{Page=1;});
            }
            else Write("Your staff work while the restaurant is open.",left+40,top+111,18,Muted,-1,false);
            int index=0;
            foreach(UpgradeDefinition entry in UpgradeManager.Catalog)
            {
                if(entry.IsEmployee!=employees)continue;
                if(!employees&&(((int)entry.Id>=8?1:0)!=Page))continue;
                int tier=u.Level(entry.Id),cost=u.Cost(entry.Id);
                bool done=u.Maxed(entry.Id),available=u.CanBuy(entry.Id);
                float y=top+157+index*111;
                float x=left+28;
                Framed(x,y,622,101,25,Paper,ColorHex(0xF7DACC));
                Circle(x+50,y+51,35,employees?ColorHex(0xEAF4EC):ColorHex(0xFFEAE5));
                Icon(entry.Icon,x+50,y+51,62);
                string title=entry.Name;
                if(!employees&&entry.Prices.Length>1)title+="   "+tier+" / "+entry.Prices.Length;
                Write(title,x+101,y+29,20,Ink,-1);
                string description=entry.Description;
                if(employees&&done)
                {
                    foreach(Teammate worker in Game.Team)
                        if(worker.Role==entry.Id)description=worker.Activity;
                }
                Write(description,x+101,y+65,15,Muted,-1,false);
                int row=index;
                UpgradeId item=entry.Id;
                if(done)RoundButton("item"+row,employees?"On duty":"Maxed","",x+482,y+25,125,50,Green,Forest,null);
                else
                {
                    RoundButton("item"+row,cost.ToString(),"coin",x+482,y+25,125,50,
                        available?Pink:ColorHex(0xF1E2DC),available?White:Muted,delegate{Purchase(item);});
                }
                index++;
            }
            RoundButton(employees?"more":"staff",employees?"View upgrades":"View team",employees?"upgrade":"people",
                left+28,top+609,200,48,Cream,Ink,delegate{Show(employees?ScreenMode.Upgrades:ScreenMode.Team);});
            RoundButton("finish","Back to the café","",left+363,top+608,282,50,Pink,White,delegate{Show(ScreenMode.Play);});
        }
        private void Purchase(UpgradeId item)
        {
            var u=Game.Sim.Upgrades;
            if(!u.TryBuy(item))
            {Feedback("Earn "+(u.Cost(item)-Game.Sim.Economy.Coins)+" more coins");return;}
            Feedback(Game.Banner);
            if(Game.WorldChanged)
            {
                // An upgrade can move an obstruction. Rebuild and revalidate the walk routes before the following turn.
                Game.CancelWalk();
            }
        }
    }
}
