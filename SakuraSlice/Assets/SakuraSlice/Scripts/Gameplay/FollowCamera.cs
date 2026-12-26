using UnityEngine;
using Unity.Cinemachine;

namespace SakuraSlice
{
    public sealed class FollowCamera : MonoBehaviour
    {
        private RestaurantManager restaurant;
        private Camera output;
        private CinemachineCamera virtualCamera;
        private Vector3 center,velocity;
        private float zoomVelocity;
        private readonly Vector3 offset=new Vector3(11.4f,19.2f,-17.8f);
        private bool ready;

        public void Initialize(RestaurantManager manager,Camera view)
        {
            restaurant=manager;output=view;
            output.orthographic=true;
            output.orthographicSize=8.65f;
            output.nearClipPlane=.10f;output.farClipPlane=100;
            output.backgroundColor=ArtPalette.ColorOf("#E1EDE6");
            output.clearFlags=CameraClearFlags.SolidColor;
            center=new Vector3(.15f,.70f,.35f);
            output.transform.SetPositionAndRotation(center+offset,Quaternion.LookRotation(-offset,Vector3.up));
            // Cinemachine's brain presents the virtual camera. The fixed-tilt
            // diorama follow is deliberately customized for the expanding floor.
            var brain=output.gameObject.AddComponent<CinemachineBrain>();
            CinemachineBrain.LensModeOverrideSettings overrideSettings=brain.LensModeOverride;
            overrideSettings.Enabled=true;
            overrideSettings.DefaultMode=LensSettings.OverrideModes.Orthographic;
            brain.LensModeOverride=overrideSettings;
            GameObject vcamObject=new GameObject("Sakura orthographic Cinemachine camera");
            vcamObject.transform.SetParent(transform,false);
            virtualCamera=vcamObject.AddComponent<CinemachineCamera>();
            LensSettings lens=virtualCamera.Lens;
            lens.ModeOverride=LensSettings.OverrideModes.Orthographic;
            lens.OrthographicSize=output.orthographicSize;
            lens.NearClipPlane=.1f;lens.FarClipPlane=100;
            virtualCamera.Lens=lens;
            virtualCamera.transform.SetPositionAndRotation(output.transform.position,output.transform.rotation);
            ready=brain!=null;
        }

        private void LateUpdate()
        {
            if(!ready||restaurant.Player==null)return;
            float dt=Time.unscaledDeltaTime;
            bool expanded=restaurant.Simulation.Upgrades.Has(UpgradeId.Expansion);
            Vector3 player=restaurant.Player.transform.position;
            float origin=expanded?2.35f:.15f;
            Vector3 desired=new Vector3(origin+Mathf.Clamp((player.x-origin)*.20f,-1.18f,1.38f),.68f,
                .35f+Mathf.Clamp(player.z*.18f,-.82f,.82f));
            if(restaurant.Paused)desired=center;
            center=Vector3.SmoothDamp(center,desired,ref velocity,.29f,Mathf.Infinity,dt);
            float targetSize=Mathf.Max(expanded?9.35f:8.65f,(expanded?13.4f:11.25f)/Mathf.Max(.6f,output.aspect));
            LensSettings lens=virtualCamera.Lens;
            lens.OrthographicSize=Mathf.SmoothDamp(lens.OrthographicSize,targetSize,ref zoomVelocity,.35f,Mathf.Infinity,dt);
            virtualCamera.Lens=lens;
            virtualCamera.transform.SetPositionAndRotation(center+offset,Quaternion.LookRotation(-offset,Vector3.up));
        }
    }
}
