using UnityEngine;

namespace SakuraSlice
{
    public enum ChibiAction { None, Pickup, Serve, Clean, Celebrate }

    /// <summary>Distance-driven grounded foot cycle with layered upper-body action animation.</summary>
    public sealed class ChibiMotion : MonoBehaviour
    {
        private ChibiRig rig;
        private Animator animator;
        private Vector3 previousPosition;
        private float distanceCycle, speed, walkBlend, actionUntil, actionStart, blinkAt, blinkEnd;
        private ChibiAction action;
        private CustomerMood mood=CustomerMood.Happy;
        private string currentClip;
        private int stack, lastStack;
        private bool seated, reduced, initialized;
        private float seatBlend;
        private readonly float[] appear = new float[8];

        public float ActualSpeed { get { return speed; } }
        public Transform CarryAnchor { get { return rig.Carry; } }
        public bool IsSeated { get { return seated; } }

        public static ChibiMotion Create(ArtPalette art,Transform actor,CharacterDesign design,int visibleCarry)
        {
            ChibiMotion motion=actor.gameObject.AddComponent<ChibiMotion>();
            motion.rig=CharacterArt.Build(art,actor,design,visibleCarry);
            RuntimeAnimatorController controller=Resources.Load<RuntimeAnimatorController>("SakuraSlice/Animations/Chibi");
            if(controller!=null)
            {
                motion.animator=motion.rig.Model.gameObject.AddComponent<Animator>();
                motion.animator.runtimeAnimatorController=controller;
                motion.animator.applyRootMotion=false;
                motion.animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            }
            motion.previousPosition=actor.position;
            motion.blinkAt=Time.time+Random.Range(1.3f,3.5f);
            motion.initialized=true;
            return motion;
        }

        public void SetStack(int count) { stack=Mathf.Clamp(count,0,rig.Pizzas.Length); }
        public void SetMood(CustomerMood value) { mood=value; }
        public void SetSeated(bool value) { seated=value; }
        public void SetReducedMotion(bool value) { reduced=value; }
        public void Act(ChibiAction value,float duration)
        {
            if(action==value&&Time.time<actionUntil-.06f)return;
            action=value;actionStart=Time.time;actionUntil=Time.time+duration;
            if(animator!=null) currentClip=null;
        }

        private void LateUpdate()
        {
            if(!initialized)return;
            float dt=Time.deltaTime;
            if(dt<=0){previousPosition=transform.position;return;}
            Vector3 delta=transform.position-previousPosition;delta.y=0;
            previousPosition=transform.position;
            float travel=delta.magnitude;
            if(travel>1.5f)travel=0;
            speed=Mathf.Lerp(speed,travel/Mathf.Max(dt,.0001f),1-Mathf.Exp(-dt*16));
            float target=speed>.12f&&!seated?1:0;
            walkBlend=Mathf.MoveTowards(walkBlend,target,dt*8);
            float stride=Mathf.Lerp(.41f,.58f,Mathf.InverseLerp(2.5f,5.1f,speed));
            distanceCycle=Mathf.Repeat(distanceCycle+travel/Mathf.Max(.25f,stride*2),1);
            seatBlend=Mathf.MoveTowards(seatBlend,seated?1:0,dt*5.5f);
            rig.Model.localPosition=new Vector3(0,-.23f*seatBlend,0);
            if(Time.time>=actionUntil)action=ChibiAction.None;
            string clip=ChooseClip();
            if(animator!=null)
            {
                if(currentClip!=clip)
                {
                    animator.CrossFadeInFixedTime(clip,.12f,0,0);
                    currentClip=clip;
                }
                animator.speed=clip=="Walk"?Mathf.Clamp(speed/3.1f,.65f,1.65f):
                    clip=="Run"?Mathf.Clamp(speed/5f,.8f,1.5f):1;
            }
            else AnimateUpper(dt,stride);
            PoseLeg(rig.LeftLeg,rig.LeftFoot,-1,distanceCycle,stride);
            PoseLeg(rig.RightLeg,rig.RightFoot,1,Mathf.Repeat(distanceCycle+.5f,1),stride);
            AnimateFace(dt);
            AnimateStack(dt);
        }

        private string ChooseClip()
        {
            if(action!=ChibiAction.None)return action.ToString();
            if(seated)return "Sit";
            if(stack>0)return "Carry";
            if(walkBlend>.35f)return speed>4.1f?"Run":"Walk";
            return "Idle";
        }

        private void AnimateUpper(float dt,float stride)
        {
            float phase=distanceCycle*Mathf.PI*2;
            float bob=(Mathf.Abs(Mathf.Sin(phase))*.055f*walkBlend + Mathf.Sin(Time.time*2.2f)*.012f);
            float left=28f*Mathf.Sin(phase)*walkBlend,right=-left;
            float bodyY=reduced?0:bob;
            float headRoll=reduced?0:Mathf.Sin(phase)*2.8f*walkBlend;
            float headPitch=seated?8:0;
            if(stack>0){left=-68;right=-68;}
            if(action==ChibiAction.Pickup)
            {
                left=-83;right=-83;
                bodyY-=Mathf.Sin(Mathf.Clamp01((Time.time-actionStart)/.35f)*Mathf.PI)*.07f;
                headPitch=9;
            }
            else if(action==ChibiAction.Serve){left=-101;right=-96;headPitch=-4;}
            else if(action==ChibiAction.Clean)
            {
                left=-75+Mathf.Sin(Time.time*13)*22;right=-86-Mathf.Sin(Time.time*13)*26;
                headPitch=13;bodyY-=.03f;
            }
            else if(action==ChibiAction.Celebrate)
            {
                left=-150;right=-150;
                bodyY+=reduced?0:Mathf.Abs(Mathf.Sin((Time.time-actionStart)*12f))*.12f;
                headRoll=7*Mathf.Sin(Time.time*9f);
            }
            else if(seated){left=-65+Mathf.Sin(Time.time*4)*13;right=-53;}
            float blend=1-Mathf.Exp(-dt*15f);
            rig.Body.localPosition=Vector3.Lerp(rig.Body.localPosition,Vector3.up*bodyY,blend);
            rig.Body.localScale=Vector3.Lerp(rig.Body.localScale,new Vector3(1+bodyY*.08f,1-bodyY*.10f,1+bodyY*.08f),blend);
            rig.Head.localRotation=Quaternion.Slerp(rig.Head.localRotation,Quaternion.Euler(headPitch,0,headRoll),blend);
            rig.LeftArm.localRotation=Quaternion.Slerp(rig.LeftArm.localRotation,Quaternion.Euler(left,0,-13),blend);
            rig.RightArm.localRotation=Quaternion.Slerp(rig.RightArm.localRotation,Quaternion.Euler(right,0,13),blend);
        }

        private void PoseLeg(Transform leg,Transform foot,int side,float phase,float stride)
        {
            const float stance=.57f;
            float z,lift;
            if(phase<stance)
            {
                z=Mathf.Lerp(stride*.5f,-stride*.5f,phase/stance);
                lift=0;
            }
            else
            {
                float t=(phase-stance)/(1-stance);
                z=Mathf.SmoothStep(-stride*.5f,stride*.5f,t);
                lift=Mathf.Sin(t*Mathf.PI)*.17f;
            }
            z*=walkBlend;lift*=walkBlend;
            Vector3 standing=new Vector3(side*.17f,.115f+lift,z);
            Vector3 seat=new Vector3(side*.17f,.285f,.28f);
            foot.localPosition=Vector3.Lerp(standing,seat,seatBlend);
            foot.localRotation=Quaternion.Euler(0,side*3,0);
            Vector3 ankle=foot.localPosition+Vector3.up*.04f;
            Vector3 hip=new Vector3(side*.17f,.53f+rig.Body.localPosition.y,0);
            Vector3 segment=hip-ankle;
            leg.localPosition=(hip+ankle)*.5f;
            leg.localRotation=Quaternion.FromToRotation(Vector3.up,segment);
            leg.localScale=new Vector3(.19f,Mathf.Max(.11f,segment.magnitude+.10f),.21f);
        }

        private void AnimateFace(float dt)
        {
            if(Time.time>=blinkAt)
            {
                blinkEnd=Time.time+.14f;
                blinkAt=Time.time+Random.Range(2.2f,4.8f);
            }
            float blink=Time.time<blinkEnd?.09f:1;
            if(mood==CustomerMood.Satisfied)blink=Mathf.Min(blink,.82f);
            float eyeY=Mathf.Lerp(rig.LeftEye.localScale.y,blink,1-Mathf.Exp(-dt*30));
            rig.LeftEye.localScale=rig.RightEye.localScale=new Vector3(1,eyeY,1);
            float brow=mood==CustomerMood.Impatient?19:0;
            rig.LeftBrow.localRotation=Quaternion.Euler(0,0,-brow);
            rig.RightBrow.localRotation=Quaternion.Euler(0,0,brow);
            float height=mood==CustomerMood.Happy||mood==CustomerMood.Satisfied?.075f:.038f;
            if(seated)height=.05f+Mathf.Abs(Mathf.Sin(Time.time*5f))*.04f;
            rig.Mouth.localScale=new Vector3(.125f,height,.034f);
        }

        private void AnimateStack(float dt)
        {
            if(stack!=lastStack)
            {
                for(int i=0;i<rig.Pizzas.Length;i++)
                {
                    bool show=i<stack;
                    if(show&&!rig.Pizzas[i].gameObject.activeSelf)appear[i]=.10f;
                    rig.Pizzas[i].gameObject.SetActive(show);
                }
                lastStack=stack;
            }
            for(int i=0;i<stack;i++)
            {
                appear[i]=Mathf.MoveTowards(appear[i],1,dt*5);
                float stretch=reduced?1:Mathf.Lerp(.63f,1,appear[i])+.10f*Mathf.Sin(appear[i]*Mathf.PI);
                rig.Pizzas[i].localScale=Vector3.one*stretch;
                rig.Pizzas[i].localPosition=new Vector3(0,.115f*i+(reduced?0:(1-appear[i])*.16f),0);
            }
        }
    }
}
