using System;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace SakuraSlice.Editor
{
    public static class AnimationAssets
    {
        private const string Folder="Assets/Resources/SakuraSlice/Animations";
        private static readonly string[] Names={"Idle","Walk","Run","Carry","Pickup","Serve","Clean","Celebrate","Sit"};
        private static readonly float[] Durations={1.6f,.71f,.49f,.76f,.36f,.46f,1.15f,.96f,1.25f};

        public static void Ensure()
        {
            string controllerPath=Folder+"/Chibi.controller";
            if(AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath)!=null)return;
            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();
            AnimatorController controller=AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            AnimatorStateMachine machine=controller.layers[0].stateMachine;
            for(int i=0;i<Names.Length;i++)
            {
                string name=Names[i];
                string path=Folder+"/"+name+".anim";
                AnimationClip clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                if(clip==null)
                {
                    clip=CreateClip(name,Durations[i]);
                    AssetDatabase.CreateAsset(clip,path);
                }
                AnimatorState state=machine.AddState(name,new Vector3(240+(i%3)*200,45+(i/3)*65,0));
                state.motion=clip;
                if(i==0)machine.defaultState=state;
            }
            AssetDatabase.SaveAssets();
        }

        private static AnimationClip CreateClip(string name,float duration)
        {
            AnimationClip clip=new AnimationClip{name=name,frameRate=30,legacy=false};
            bool loop=name=="Idle"||name=="Walk"||name=="Run"||name=="Carry"||name=="Clean"||name=="Sit";
            int samples=Mathf.Max(10,Mathf.CeilToInt(duration*30));
            Keyframe[] body=new Keyframe[samples+1],headX=new Keyframe[samples+1],headZ=new Keyframe[samples+1],
                left=new Keyframe[samples+1],right=new Keyframe[samples+1];
            for(int i=0;i<=samples;i++)
            {
                float t=i/(float)samples, phase=t*Mathf.PI*2, y=0, hx=0,hz=0,l=0,r=0;
                switch(name)
                {
                    case "Idle":y=.014f*Mathf.Sin(phase);l=3f*Mathf.Sin(phase);r=-l;hz=Mathf.Sin(phase)*1.5f;break;
                    case "Walk":y=.052f*Mathf.Abs(Mathf.Sin(phase));l=29*Mathf.Sin(phase);r=-l;hz=3*Mathf.Sin(phase);break;
                    case "Run":y=.083f*Mathf.Abs(Mathf.Sin(phase));l=42*Mathf.Sin(phase);r=-l;hx=5;hz=4*Mathf.Sin(phase);break;
                    case "Carry":y=.025f*Mathf.Abs(Mathf.Sin(phase));l=r=-68;hz=1.5f*Mathf.Sin(phase);break;
                    case "Pickup":y=-.075f*Mathf.Sin(t*Mathf.PI);l=r=-67-27*Mathf.Sin(t*Mathf.PI);hx=9*Mathf.Sin(t*Mathf.PI);break;
                    case "Serve":l=-67-36*Mathf.Sin(t*Mathf.PI);r=-67-26*Mathf.Sin(t*Mathf.PI);hx=-4*Mathf.Sin(t*Mathf.PI);break;
                    case "Clean":y=-.035f+.014f*Mathf.Sin(phase*2);l=-78+25*Mathf.Sin(phase*2);r=-78-25*Mathf.Sin(phase*2);hx=13;break;
                    case "Celebrate":y=.12f*Mathf.Abs(Mathf.Sin(phase));l=r=-150*Mathf.Sin(t*Mathf.PI);hz=7*Mathf.Sin(phase);break;
                    case "Sit":l=-63+14*Mathf.Sin(phase);r=-52-9*Mathf.Sin(phase);hx=7;break;
                }
                float at=t*duration;
                body[i]=new Keyframe(at,y);headX[i]=new Keyframe(at,hx);headZ[i]=new Keyframe(at,hz);
                left[i]=new Keyframe(at,l);right[i]=new Keyframe(at,r);
            }
            Set(clip,"Body","m_LocalPosition.y",body);
            Set(clip,"Body/Head","localEulerAnglesRaw.x",headX);
            Set(clip,"Body/Head","localEulerAnglesRaw.z",headZ);
            Set(clip,"Body/ArmL","localEulerAnglesRaw.x",left);
            Set(clip,"Body/ArmR","localEulerAnglesRaw.x",right);
            Set(clip,"Body/ArmL","localEulerAnglesRaw.z",new[]{new Keyframe(0,-13),new Keyframe(duration,-13)});
            Set(clip,"Body/ArmR","localEulerAnglesRaw.z",new[]{new Keyframe(0,13),new Keyframe(duration,13)});
            AnimationClipSettings settings=AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime=loop;
            AnimationUtility.SetAnimationClipSettings(clip,settings);
            clip.EnsureQuaternionContinuity();
            return clip;
        }

        private static void Set(AnimationClip clip,string path,string property,Keyframe[] keys)
        {
            AnimationCurve curve=new AnimationCurve(keys);
            for(int i=0;i<keys.Length;i++)
            {
                AnimationUtility.SetKeyLeftTangentMode(curve,i,AnimationUtility.TangentMode.ClampedAuto);
                AnimationUtility.SetKeyRightTangentMode(curve,i,AnimationUtility.TangentMode.ClampedAuto);
            }
            AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve(path,typeof(Transform),property),curve);
        }
    }
}
