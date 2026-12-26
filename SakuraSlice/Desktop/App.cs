using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace SakuraSlice
{
    internal static class App
    {
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
        [STAThread]
        public static int Main(string[] args)
        {
            bool review=args.Length==2&&args[0]=="--qa";
            try
            {
                SetProcessDPIAware();
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                if(review)
                {
                    Directory.CreateDirectory(args[1]);
                    return CheckPlay.Run(args[1]);
                }
                bool first;
                using(var single=new Mutex(true,@"Local\SakuraSlice.Desktop.Cafe.2026",out first))
                {
                    if(!first)
                    {
                        MessageBox.Show("Sakura Slice is already open. Use Alt + Tab to return to your café.","Sakura Slice");
                        return 0;
                    }
                    string save=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                        "SakuraSlice","Cafe","restaurant-v1.json");
                    using(var window=new CafeWindow(save,false))Application.Run(window);
                }
                return 0;
            }
            catch(Exception error)
            {
                if(review){File.WriteAllText(Path.Combine(args[1],"qa-failed.txt"),error.ToString());return 3;}
                MessageBox.Show("Unable to open the café.\n\n"+error.Message,"Sakura Slice",MessageBoxButtons.OK,MessageBoxIcon.Error);
                return 1;
            }
        }
    }

    public sealed class CafeWindow:Form
    {
        public Cafe Cafe;
        public CafeScene Scene;
        public Interface ControlsUI;
        internal SoundDesk Audio;
        private readonly string save;
        private readonly bool verify;
        private readonly Bitmap splash=Media.Icon("chef");
        private readonly Stopwatch watch=new Stopwatch();
        private readonly System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer();
        private double last;
        private bool large,ready,started,closing,pressed,focusLost;
        private Rectangle before;
        private FormWindowState oldState;
        public CafeWindow(string path,bool qa)
        {
            save=path;verify=qa;
            Text="Sakura Slice";
            Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            BackColor=Color.FromArgb(255,244,229);
            AutoScaleMode=AutoScaleMode.None;
            SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);
            StartPosition=FormStartPosition.CenterScreen;
            KeyPreview=true;
            Size desktop=Screen.FromPoint(Cursor.Position).WorkingArea.Size;
            float scale=Math.Min(1,Math.Min((desktop.Width-65f)/CafeScene.W,(desktop.Height-78f)/CafeScene.H));
            MinimumSize=new Size(764,500);
            ClientSize=new Size((int)(CafeScene.W*scale),(int)(CafeScene.H*scale));
            timer.Interval=15;
            timer.Tick+=Advance;
        }
        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if(!verify)BeginInvoke((MethodInvoker)InitializeRestaurant);
        }
        public void InitializeRestaurant()
        {
            if(ready||started)return;
            started=true;
            Cafe=new Cafe(save,verify);
            Scene=new CafeScene(Cafe);
            ControlsUI=new Interface(Cafe,Scene);
            Audio=new SoundDesk(Cafe);
            ready=true;
            ControlsUI.Render();
            watch.Start();last=watch.Elapsed.TotalSeconds;
            if(!verify)timer.Start();
            Invalidate();
        }
        private RectangleF Viewport
        {
            get
            {
                float scale=Math.Min(ClientSize.Width/(float)CafeScene.W,ClientSize.Height/(float)CafeScene.H);
                return new RectangleF((ClientSize.Width-CafeScene.W*scale)*.5f,(ClientSize.Height-CafeScene.H*scale)*.5f,
                    CafeScene.W*scale,CafeScene.H*scale);
            }
        }
        private PointF GamePoint(int mx,int my)
        {
            RectangleF bounds=Viewport;
            return new PointF((mx-bounds.X)*CafeScene.W/bounds.Width,(my-bounds.Y)*CafeScene.H/bounds.Height);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g=e.Graphics;
            if(!ready)
            {
                float x=ClientSize.Width*.5f,y=ClientSize.Height*.5f;
                g.Clear(BackColor);
                g.DrawImage(splash,x-77,y-126,154,154);
                using(Font f=new Font("Segoe UI",29,FontStyle.Bold,GraphicsUnit.Pixel))
                using(SolidBrush ink=new SolidBrush(Color.FromArgb(175,60,96)))
                using(StringFormat sf=new StringFormat{Alignment=StringAlignment.Center})
                    g.DrawString("Opening Sakura Slice…",f,ink,x,y+43,sf);
                return;
            }
            RectangleF dest=Viewport;
            if(dest.Left>.1f||dest.Top>.1f)g.Clear(Color.FromArgb(82,48,61));
            if(Math.Abs(dest.Width-CafeScene.W)<.1f)g.DrawImageUnscaled(Scene.Frame.Surface,(int)dest.X,(int)dest.Y);
            else
            {
                g.InterpolationMode=InterpolationMode.Bilinear;
                g.PixelOffsetMode=PixelOffsetMode.Half;
                g.DrawImage(Scene.Frame.Surface,dest);
            }
        }
        private void Advance(object sender,EventArgs e)
        {
            double current=watch.Elapsed.TotalSeconds;
            float dt=(float)Math.Min(.15,current-last);last=current;
            if(closing||!ready||WindowState==FormWindowState.Minimized)return;
            if(ControlsUI.Exiting){Close();return;}
            if(ControlsUI.FullscreenRequested)
            {ControlsUI.FullscreenRequested=false;ToggleFullscreen();}
            // Cap the frame step and split the movement so long frames cannot tunnel through solid furniture.
            int steps=Math.Max(1,(int)Math.Ceiling(dt/.025f));
            for(int i=0;i<steps;i++)ControlsUI.Step(dt/steps);
            if(ControlsUI.Menu==ScreenMode.Play||ControlsUI.ShouldRepaint||current-lastPaint>.10)
            {
                ControlsUI.Render();lastPaint=current;
                Invalidate();
            }
        }
        double lastPaint;
        protected override void OnResize(EventArgs e){base.OnResize(e);Invalidate();}
        private void ToggleFullscreen()
        {
            if(!large)
            {
                Rectangle bounds=Screen.FromControl(this).Bounds;
                before=RestoreBounds;oldState=WindowState;
                if(WindowState==FormWindowState.Normal)before=Bounds;
                WindowState=FormWindowState.Normal;FormBorderStyle=FormBorderStyle.None;Bounds=bounds;
            }
            else
            {
                FormBorderStyle=FormBorderStyle.Sizable;Bounds=before;WindowState=oldState;
            }
            large=!large;
        }
        protected override bool IsInputKey(Keys key)
        {
            switch(key&Keys.KeyCode)
            {
                case Keys.Left:case Keys.Right:case Keys.Up:case Keys.Down:case Keys.Space:case Keys.Escape:return true;
                default:return base.IsInputKey(key);
            }
        }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);if(!ready)return;
            if(e.Alt&&e.KeyCode==Keys.F4){Close();return;}
            if(e.KeyCode==Keys.F2)
            {if(Cafe.Save())Cafe.Message("Saved!");}
            else ControlsUI.KeyPress(e.KeyCode);
            e.Handled=true;e.SuppressKeyPress=true;
        }
        protected override void OnKeyUp(KeyEventArgs e)
        {base.OnKeyUp(e);if(ready)ControlsUI.KeyRelease(e.KeyCode);}
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);if(!ready||e.Button!=MouseButtons.Left)return;
            PointF at=GamePoint(e.X,e.Y);Capture=true;pressed=true;
            ControlsUI.Down(at.X,at.Y);
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);if(!ready||e.Button!=MouseButtons.Left)return;
            pressed=false;ControlsUI.Up();Capture=false;
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);if(!ready)return;
            PointF at=GamePoint(e.X,e.Y);ControlsUI.Drag(at.X,at.Y);
            Cursor=ControlsUI.HandCursor()?Cursors.Hand:Cursors.Default;
            if(pressed)ControlsUI.ShouldRepaint=true;
        }
        protected override void OnMouseWheel(MouseEventArgs e)
        {base.OnMouseWheel(e);if(ready){ControlsUI.Scroll(e.Delta);ControlsUI.ShouldRepaint=true;}}
        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            if(!ready||verify||closing)return;
            ControlsUI.ClearInputs();
            pressed=false;
            if(ControlsUI.Menu==ScreenMode.Play&&Cafe.Started)
            {Cafe.Save();ControlsUI.Show(ScreenMode.Break);focusLost=true;}
        }
        protected override void OnActivated(EventArgs e)
        {
            base.OnActivated(e);
            if(ready&&focusLost){focusLost=false;ControlsUI.ShouldRepaint=true;}
        }
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if(ready&&!verify&&!closing&&!Cafe.Save()&&e.CloseReason==CloseReason.UserClosing)
            {
                DialogResult result=MessageBox.Show(this,"Windows could not save the current session. Exit without saving?",
                    "Sakura Slice",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2);
                if(result!=DialogResult.Yes){e.Cancel=true;ControlsUI.Exiting=false;return;}
            }
            closing=true;timer.Stop();base.OnFormClosing(e);
        }
        protected override void Dispose(bool disposing)
        {
            if(disposing)
            {
                timer.Dispose();splash.Dispose();
                if(Audio!=null){Audio.Dispose();Audio=null;}
                if(ControlsUI!=null){ControlsUI.Dispose();ControlsUI=null;}
                if(Scene!=null){Scene.Dispose();Scene=null;}
            }
            base.Dispose(disposing);
        }
    }
}
