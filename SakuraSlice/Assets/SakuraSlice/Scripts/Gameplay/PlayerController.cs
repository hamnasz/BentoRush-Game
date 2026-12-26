using UnityEngine;
using UnityEngine.InputSystem;

namespace SakuraSlice
{
    public sealed class PlayerController : MonoBehaviour
    {
        private CharacterController controller;
        private RestaurantManager restaurant;
        private InputActionAsset actions;
        private InputAction move,run,pause;
        private Vector3 velocity;
        private float stepClock;
        private bool testInput;
        private Vector2 testIntent;
        private bool testRun;
        public ChibiMotion Motion { get; private set; }
        public bool Running { get; private set; }
        public Vector2 CurrentInput { get; private set; }
        public CharacterController CollisionBody { get { return controller; } }

        public void Initialize(RestaurantManager manager,ArtPalette art)
        {
            restaurant=manager;
            controller=gameObject.AddComponent<CharacterController>();
            controller.radius=.29f;controller.height=1.66f;controller.center=new Vector3(0,.86f,0);
            controller.skinWidth=.032f;controller.stepOffset=.12f;controller.slopeLimit=48;
            Motion=ChibiMotion.Create(art,transform,CharacterDesign.Player(),6);
            InputActionAsset asset=Resources.Load<InputActionAsset>("SakuraSlice/Controls");
            if(asset!=null)
            {
                actions=Instantiate(asset);
                move=actions.FindAction("Gameplay/Move",true);
                run=actions.FindAction("Gameplay/Run",true);
                pause=actions.FindAction("Gameplay/Pause",true);
                actions.Enable();
            }
            else
            {
                move=new InputAction("Move",InputActionType.Value);
                move.AddCompositeBinding("2DVector").With("Up","<Keyboard>/w").With("Down","<Keyboard>/s")
                    .With("Left","<Keyboard>/a").With("Right","<Keyboard>/d");
                move.AddCompositeBinding("2DVector").With("Up","<Keyboard>/upArrow").With("Down","<Keyboard>/downArrow")
                    .With("Left","<Keyboard>/leftArrow").With("Right","<Keyboard>/rightArrow");
                move.AddBinding("<Gamepad>/leftStick");move.Enable();
                run=new InputAction("Run",InputActionType.Button,"<Keyboard>/leftShift");run.Enable();
                pause=new InputAction("Pause",InputActionType.Button,"<Keyboard>/escape");pause.Enable();
            }
            transform.rotation=Quaternion.Euler(0,152,0);
        }

        public bool PausePressed(){return pause!=null&&pause.WasPressedThisFrame();}

        public void Tick(float dt)
        {
            if(dt<=0)return;
            Vector2 keyboard=testInput?testIntent:move.ReadValue<Vector2>();
            Vector2 touch=testInput?Vector2.zero:restaurant.UI.JoystickInput;
            Vector2 input=Vector2.ClampMagnitude(touch.sqrMagnitude>.012f?touch:keyboard,1);
            if(input.magnitude<.12f)input=Vector2.zero;
            CurrentInput=input;
            Running=testInput?testRun:(run.IsPressed()||touch.magnitude>.93f);
            float rate=Running?restaurant.Simulation.Rules.runSpeed:restaurant.Simulation.Rules.walkSpeed;
            rate*=restaurant.Simulation.Rules.MovementMultiplier(restaurant.Simulation.Upgrades.Level(UpgradeId.Movement));
            Camera camera=restaurant.ViewCamera;
            Vector3 forward=camera.transform.forward;forward.y=0;forward.Normalize();
            Vector3 right=camera.transform.right;right.y=0;right.Normalize();
            Vector3 direction=Vector3.ClampMagnitude(right*input.x+forward*input.y,1);
            Vector3 desired=direction*rate;
            velocity=Vector3.MoveTowards(velocity,desired,dt*(input.sqrMagnitude>.01f?21f:27f));
            Vector3 movement=velocity*dt;
            float maxX=restaurant.Simulation.Upgrades.Has(UpgradeId.Expansion)?RestaurantLayout.ExpandedMaxX:RestaurantLayout.OriginalMaxX;
            Vector3 at=transform.position;
            movement.x=Mathf.Clamp(at.x+movement.x,RestaurantLayout.MinX+.33f,maxX-.33f)-at.x;
            movement.z=Mathf.Clamp(at.z+movement.z,RestaurantLayout.MinZ+.33f,RestaurantLayout.MaxZ-.33f)-at.z;
            movement.y=-2.5f*dt;
            controller.Move(movement);
            if(direction.sqrMagnitude>.02f)
                transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(direction),1-Mathf.Exp(-dt*15f));
            Vector3 actual=transform.position-at;actual.y=0;
            stepClock+=actual.magnitude;
            if(stepClock>(Running?.55f:.40f))
            {
                restaurant.Audio.Step();stepClock=0;
            }
            Motion.SetStack(restaurant.Simulation.PlayerInventory.Count);
        }

        // The automated playtest drives the same movement and collision path as ordinary controls.
        public void SetTestInput(Vector2 input,bool sprint)
        { testInput=true;testIntent=Vector2.ClampMagnitude(input,1);testRun=sprint; }
        public void ReleaseTestInput(){testInput=false;testIntent=Vector2.zero;testRun=false;}

        public void ResolveNewFurniture(GridNavigator grid)
        {
            FloorPoint point=new FloorPoint(transform.position.x,transform.position.z);
            if(grid.IsClear(point))return;
            Vector3 destination=transform.position;
            float best=float.MaxValue;
            for(int i=0;i<24;i++)
                for(int j=1;j<=8;j++)
                {
                    float angle=i*Mathf.PI*2/24;
                    Vector3 candidate=transform.position+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*(j*.28f);
                    if(!grid.IsClear(new FloorPoint(candidate.x,candidate.z)))continue;
                    float distance=(candidate-transform.position).sqrMagnitude;
                    if(distance<best){best=distance;destination=candidate;}
                }
            controller.enabled=false;transform.position=destination;controller.enabled=true;velocity=Vector3.zero;
        }

        private void OnDestroy()
        {
            if(actions!=null){actions.Disable();Destroy(actions);}
            else
            {
                if(move!=null)move.Dispose();
                if(run!=null)run.Dispose();
                if(pause!=null)pause.Dispose();
            }
        }
    }
}
