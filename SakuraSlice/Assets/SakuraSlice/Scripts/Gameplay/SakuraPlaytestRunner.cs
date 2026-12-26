using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.UI;

namespace SakuraSlice
{
    /// <summary>Opt-in desktop QA. Activated only by the -sakura-qa/-sakura-reload command-line arguments.</summary>
    public sealed class SakuraPlaytestRunner : MonoBehaviour
    {
        private RestaurantManager restaurant;
        private string output;
        private bool reloadOnly,recording;
        private readonly List<float> frameTimes=new List<float>(12000);
        private readonly StringBuilder trace=new StringBuilder();
        private float began;

        public void Initialize(RestaurantManager manager,string directory,bool reload)
        {
            restaurant=manager;output=directory;reloadOnly=reload;
            StartCoroutine(Guarded(reload?VerifyReload():Playthrough()));
        }

        private void Update()
        {
            if(recording&&frameTimes.Count<12000)frameTimes.Add(Time.unscaledDeltaTime*1000);
        }

        private IEnumerator Guarded(IEnumerator root)
        {
            began=Time.realtimeSinceStartup;
            Stack<IEnumerator> stack=new Stack<IEnumerator>();stack.Push(root);
            string error=null;
            while(stack.Count>0)
            {
                IEnumerator current=stack.Peek();
                object yielded=null;
                bool more=false;
                try
                {
                    more=current.MoveNext();
                    if(more)yielded=current.Current;
                }
                catch(Exception exception){error=exception.ToString();}
                if(error!=null)break;
                if(!more){stack.Pop();continue;}
                IEnumerator nested=yielded as IEnumerator;
                if(nested!=null)stack.Push(nested);
                else yield return yielded;
            }
            restaurant.Player.ReleaseTestInput();
            recording=false;
            if(error!=null)
            {
                trace.AppendLine("FAIL "+error);
                restaurant.SetPaused(false);
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(Path.Combine(output,reloadOnly?"reload-failure.png":"playtest-failure.png"));
                yield return new WaitForSecondsRealtime(.5f);
            }
            else trace.AppendLine("PLAYTEST PASSED");
            string suffix=reloadOnly?"-reload":"";
            File.WriteAllText(Path.Combine(output,"playtest"+suffix+".txt"),trace.ToString());
            WritePerformance(suffix);
            Debug.Log("Sakura Slice QA "+(error==null?"passed":"failed")+"; "+output);
            Application.Quit(error==null?0:21);
        }

        private IEnumerator Playthrough()
        {
            RestaurantSimulation s=restaurant.Simulation;
            yield return new WaitForSecondsRealtime(1.5f);
            recording=true;
            Check(s.Economy.Coins==0&&s.PlayerInventory.Capacity==3,"fresh restaurant setup");
            Check(restaurant.ViewCamera.orthographic,"orthographic game camera");
            Check(restaurant.Audio.MusicPlaying,"music source is playing");
            Vector3 cameraStart=restaurant.ViewCamera.transform.position;
            yield return Capture("01-opening.png");

            yield return WalkTo(RestaurantLayout.OvenAccess[0]);
            yield return Until(delegate{return s.PlayerInventory.Count==3;},15,"oven pickup reaches carrying capacity");
            Check(s.PlayerInventory.Free==0,"three-pizza capacity enforced through proximity");
            Check(restaurant.Player.Motion.ActualSpeed<1.0f,"movement stops naturally at station");
            yield return Capture("02-pizza-stack.png");
            // Push toward the oven through the same CharacterController input path.
            float pushUntil=Time.time+.58f;
            while(Time.time<pushUntil)
            {
                DriveWorld(Vector3.forward,true);
                yield return null;
            }
            Stop();
            yield return new WaitForSeconds(.15f);
            float ovenFront=RestaurantLayout.OvenCenters[0].Z-RestaurantLayout.OvenObstacle(0).Depth*.5f;
            Check(restaurant.Player.transform.position.z<ovenFront+.04f,"oven collision stops the chef");
            yield return WalkTo(RestaurantLayout.CounterAccess[0]);
            yield return Until(delegate{return s.Economy.Served>=1;},18,"first customer accepts a pizza");
            Check(s.Economy.Register>=10,"first order earns ten or more coins");
            yield return Capture("03-serving.png");
            yield return WalkTo(RestaurantLayout.Register);
            yield return Until(delegate{return s.Economy.Coins>=10;},4,"proximity collects till coins");
            Check(s.Economy.Register==0,"till payment consumed once");
            yield return Until(delegate{return DirtyIndex()>=0;},15,"first diner eats and leaves dirty table");
            int dirty=DirtyIndex();
            yield return WalkTo(RestaurantLayout.CleanAccess(dirty));
            yield return Until(delegate{return s.Orders.Tables[dirty].Phase==TablePhase.Clean;},5,"proximity cleaning restores dining table");
            Check(Vector3.Distance(cameraStart,restaurant.ViewCamera.transform.position)>.08f,"camera follows the moving chef");

            yield return Earn(25);
            restaurant.UI.OpenUpgrades();
            yield return null;
            Button cook=GameObject.Find("Buy A toastier oven").GetComponent<Button>();
            Check(cook.interactable,"upgrade menu has an enabled affordable purchase");
            cook.onClick.Invoke();
            yield return null;
            Check(s.Upgrades.Has(UpgradeId.CookSpeed),"normal upgrade button purchases cooking speed");
            yield return Capture("04-upgrade-menu.png");
            restaurant.UI.HandlePause();
            yield return null;
            Check(!restaurant.Paused,"closing shop resumes play");

            yield return Earn(55);
            restaurant.UI.OpenTeam();
            yield return null;
            Button hire=GameObject.Find("Buy Hire Momo").GetComponent<Button>();
            Check(hire.interactable,"staff menu enables the chef purchase");
            hire.onClick.Invoke();
            yield return null;
            Check(s.Upgrades.Has(UpgradeId.Chef)&&restaurant.EmployeeCount==1,"normal hire button spawns chef employee");
            restaurant.UI.HandlePause();
            yield return null;
            if(s.Orders.FreeStock(0)==0)
            {
                int prior=s.Economy.Served;
                int table=DirtyIndex();
                if(table>=0){yield return WalkTo(RestaurantLayout.CleanAccess(table));yield return new WaitForSeconds(1.4f);}
                yield return WalkTo(RestaurantLayout.CounterAccess[0]);
                yield return Until(delegate{return s.Economy.Served>prior;},16,"free a pizza slot for chef");
            }
            yield return WalkTo(new FloorPoint(2.4f,-3.15f));
            int initial=s.Orders.Stock(0);
            if(initial<s.Rules.counterCapacity)
                yield return Until(delegate{return s.Orders.Stock(0)>initial;},20,"hired chef navigates and stocks counter without player");
            else Check(restaurant.EmployeeStatus(UpgradeId.Chef)!="Available to hire","staff active after counter stocks fill");
            yield return Capture("05-hired-chef.png");
            restaurant.SaveNow(false);
            yield return new WaitForSecondsRealtime(.1f);
            ProgressData data=JsonUtility.FromJson<ProgressData>(File.ReadAllText(restaurant.SavePath));
            Check(data.upgrades[(int)UpgradeId.Chef]>0&&data.upgrades[(int)UpgradeId.CookSpeed]>0&&data.served>=5,
                "actual autosave contains earned progression and hire");
            Check(restaurant.Audio.PlayedEffects>5,"multiple game sound triggers reached audio sources");
            trace.AppendLine("Served="+s.Economy.Served+" coins="+s.Economy.Coins+" employees="+restaurant.EmployeeCount+
                " register="+s.Economy.Register);
        }

        private IEnumerator VerifyReload()
        {
            yield return new WaitForSecondsRealtime(1.2f);
            recording=true;
            RestaurantSimulation s=restaurant.Simulation;
            Check(s.Upgrades.Has(UpgradeId.CookSpeed)&&s.Upgrades.Has(UpgradeId.Chef)&&restaurant.EmployeeCount>=1,
                "relaunch restores purchased upgrades and visible staff");
            Check(s.Economy.Served>=5,"relaunch restores customer progression");
            yield return Capture("06-reopened-save.png");
        }

        private IEnumerator Earn(int targetCoins)
        {
            RestaurantSimulation s=restaurant.Simulation;
            int cycles=0;
            while(s.Economy.Coins<targetCoins)
            {
                if(cycles++>20)throw new InvalidOperationException("Could not earn "+targetCoins+" coins through play.");
                for(int i=0;i<s.Orders.Tables.Length;i++)
                {
                    if(s.Orders.Tables[i].Phase!=TablePhase.Dirty)continue;
                    yield return WalkTo(RestaurantLayout.CleanAccess(i));
                    int table=i;
                    yield return Until(delegate{return s.Orders.Tables[table].Phase==TablePhase.Clean;},5,"cleaning table during progression");
                }
                if(s.PlayerInventory.Count==0&&s.Orders.Stock(0)<2)
                {
                    yield return WalkTo(RestaurantLayout.OvenAccess[0]);
                    yield return Until(delegate{return s.PlayerInventory.Count>=Mathf.Min(3,s.PlayerInventory.Capacity);},15,"restock pizza");
                }
                yield return WalkTo(RestaurantLayout.CounterAccess[0]);
                float end=Time.time+4.5f;
                while(Time.time<end&&(s.Orders.HasCleanTable||s.PlayerInventory.Count>0)&&s.Economy.Register<targetCoins-s.Economy.Coins)
                    yield return null;
                if(s.Economy.Register>0)
                {
                    yield return WalkTo(RestaurantLayout.Register);
                    yield return Until(delegate{return s.Economy.Register==0;},4,"collect earned money");
                }
                else yield return new WaitForSeconds(.5f);
            }
            Check(s.Economy.Coins>=targetCoins,"earned "+targetCoins+" coins using movement-based loop");
        }

        private int DirtyIndex()
        {
            foreach(TableSlot t in restaurant.Simulation.Orders.Tables)if(t.Phase==TablePhase.Dirty)return t.Index;
            return -1;
        }

        private IEnumerator WalkTo(FloorPoint destination)
        {
            Vector3 at=restaurant.Player.transform.position;
            List<FloorPoint> path=restaurant.Grid.FindPath(new FloorPoint(at.x,at.z),destination);
            if(path.Count==0)throw new Exception("No QA route to "+destination);
            float deadline=Time.time+23;
            foreach(FloorPoint waypoint in path)
            {
                Vector3 goal=ArtPalette.World(waypoint);
                while(true)
                {
                    Vector3 delta=goal-restaurant.Player.transform.position;delta.y=0;
                    if(delta.magnitude<.18f)break;
                    if(Time.time>deadline)throw new Exception("Player could not navigate to "+destination+"; current "+restaurant.Player.transform.position);
                    DriveWorld(delta.normalized*Mathf.Min(1,delta.magnitude*2.25f),delta.magnitude>1.3f);
                    yield return null;
                }
            }
            Stop();
            yield return new WaitForSeconds(.16f);
        }

        private void DriveWorld(Vector3 world,bool sprint)
        {
            Vector3 forward=restaurant.ViewCamera.transform.forward;forward.y=0;forward.Normalize();
            Vector3 right=restaurant.ViewCamera.transform.right;right.y=0;right.Normalize();
            restaurant.Player.SetTestInput(new Vector2(Vector3.Dot(world,right),Vector3.Dot(world,forward)),sprint);
        }
        private void Stop(){restaurant.Player.SetTestInput(Vector2.zero,false);}

        private IEnumerator Until(Func<bool> condition,float seconds,string label)
        {
            float end=Time.time+seconds;
            while(!condition())
            {
                if(Time.time>end)throw new Exception("Timed out: "+label);
                yield return null;
            }
            Check(true,label);
        }

        private IEnumerator Capture(string filename)
        {
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(output,filename));
            yield return new WaitForSecondsRealtime(.35f);
            trace.AppendLine("CAPTURE "+filename);
        }

        private void Check(bool condition,string label)
        {
            if(!condition)throw new InvalidOperationException(label);
            trace.AppendLine("PASS "+label);
            Debug.Log("Sakura QA: "+label);
        }

        private void WritePerformance(string suffix)
        {
            frameTimes.Sort();
            int n=frameTimes.Count;
            float median=n==0?0:frameTimes[n/2];
            float p95=n==0?0:frameTimes[Mathf.Min(n-1,Mathf.FloorToInt(n*.95f))];
            string json="{\n  \"sampledFrames\": "+n+
                ",\n  \"medianFrameMs\": "+median.ToString("F2",System.Globalization.CultureInfo.InvariantCulture)+
                ",\n  \"p95FrameMs\": "+p95.ToString("F2",System.Globalization.CultureInfo.InvariantCulture)+
                ",\n  \"totalAllocatedBytes\": "+Profiler.GetTotalAllocatedMemoryLong()+
                ",\n  \"managedHeapBytes\": "+GC.GetTotalMemory(false)+
                ",\n  \"width\": "+Screen.width+",\n  \"height\": "+Screen.height+
                ",\n  \"graphicsDevice\": \""+SystemInfo.graphicsDeviceName.Replace("\"","'")+"\""+
                ",\n  \"elapsedSeconds\": "+(Time.realtimeSinceStartup-began).ToString("F2",System.Globalization.CultureInfo.InvariantCulture)+"\n}";
            File.WriteAllText(Path.Combine(output,"performance"+suffix+".json"),json);
        }
    }
}
