using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace SakuraSlice
{
    /// <summary>Unity navigation with a deterministic, geometry-aware fallback if an agent cannot reach a target.</summary>
    public sealed class NavigationMover
    {
        private readonly Transform actor;
        private readonly RestaurantManager restaurant;
        private readonly float speed;
        private readonly int priority;
        private NavMeshAgent agent;
        private List<FloorPoint> path;
        private int waypoint;
        private FloorPoint target;
        private bool hasTarget,arrived,usingMesh;
        private float stalled;
        private Vector3 lastPosition;

        public NavigationMover(Transform actor,RestaurantManager restaurant,float speed,int priority)
        {
            this.actor=actor;this.restaurant=restaurant;this.speed=speed;this.priority=priority;
            lastPosition=actor.position;
            EnableAgent();
        }

        private void EnableAgent()
        {
            NavMeshHit hit;
            if(!NavMesh.SamplePosition(actor.position,out hit,.68f,NavMesh.AllAreas))return;
            actor.position=hit.position;
            if(agent==null)
            {
                agent=actor.gameObject.AddComponent<NavMeshAgent>();
                agent.radius=.28f;agent.height=1.6f;agent.baseOffset=0;agent.speed=speed;
                agent.angularSpeed=720;agent.acceleration=15;agent.stoppingDistance=.085f;
                agent.avoidancePriority=priority;agent.updateRotation=false;
                agent.obstacleAvoidanceType=ObstacleAvoidanceType.MedQualityObstacleAvoidance;
            }
            else agent.enabled=true;
            if(agent.isOnNavMesh)agent.Warp(hit.position);
        }

        public void SetTarget(FloorPoint point,bool force=false)
        {
            if(hasTarget&&!force&&FloorPoint.Distance(point,target)<.035f)return;
            target=point;hasTarget=true;arrived=false;stalled=0;waypoint=0;
            if(agent==null||!agent.enabled||!agent.isOnNavMesh)EnableAgent();
            NavMeshHit hit;
            if(agent!=null&&agent.enabled&&agent.isOnNavMesh&&NavMesh.SamplePosition(ArtPalette.World(point),out hit,.66f,NavMesh.AllAreas))
            {
                NavMeshPath probe=new NavMeshPath();
                if(agent.CalculatePath(hit.position,probe)&&probe.status==NavMeshPathStatus.PathComplete)
                {
                    agent.isStopped=false;
                    usingMesh=agent.SetPath(probe);
                    if(usingMesh)return;
                }
            }
            UseGrid();
        }

        public void Repath()
        {
            if(hasTarget&&!arrived)SetTarget(target,true);
            else if(agent!=null&&agent.enabled&&!agent.isOnNavMesh)EnableAgent();
        }

        private void UseGrid()
        {
            if(agent!=null&&agent.enabled)agent.enabled=false;
            usingMesh=false;
            path=restaurant.Grid.FindPath(new FloorPoint(actor.position.x,actor.position.z),target);
            waypoint=0;stalled=0;
        }

        public bool Tick(float dt)
        {
            if(!hasTarget||arrived)return arrived;
            Vector3 before=actor.position;
            if(usingMesh)
            {
                if(agent==null||!agent.enabled||!agent.isOnNavMesh){UseGrid();return false;}
                if(!agent.pathPending&&agent.remainingDistance<=agent.stoppingDistance+.12f)
                {
                    StopAtTarget();return true;
                }
                Vector3 motion=actor.position-lastPosition;
                if(motion.sqrMagnitude<.000012f)stalled+=dt;else stalled=0;
                if(stalled>2.6f||(!agent.pathPending&&agent.pathStatus!=NavMeshPathStatus.PathComplete))UseGrid();
                FaceMotion(motion,dt);
            }
            else
            {
                if(path==null||path.Count==0)
                {
                    stalled+=dt;
                    if(stalled>.6f){path=restaurant.Grid.FindPath(new FloorPoint(actor.position.x,actor.position.z),target);waypoint=0;stalled=0;}
                    return false;
                }
                if(waypoint>=path.Count){StopAtTarget();return true;}
                Vector3 end=ArtPalette.World(path[waypoint]);end.y=actor.position.y;
                actor.position=Vector3.MoveTowards(actor.position,end,speed*dt);
                if((actor.position-end).sqrMagnitude<.012f)
                {
                    waypoint++;
                    if(waypoint>=path.Count){StopAtTarget();return true;}
                }
                FaceMotion(actor.position-before,dt);
            }
            lastPosition=actor.position;
            return false;
        }

        private void StopAtTarget()
        {
            arrived=true;
            if(agent!=null&&agent.enabled&&agent.isOnNavMesh){agent.isStopped=true;agent.ResetPath();}
        }
        public void Stop()
        {
            hasTarget=false;arrived=true;
            if(agent!=null&&agent.enabled&&agent.isOnNavMesh){agent.isStopped=true;agent.ResetPath();}
        }
        public void Face(Vector3 forward,float dt)
        {
            forward.y=0;
            if(forward.sqrMagnitude>.001f)
                actor.rotation=Quaternion.Slerp(actor.rotation,Quaternion.LookRotation(forward),1-Mathf.Exp(-dt*13));
        }
        private void FaceMotion(Vector3 motion,float dt){Face(motion,dt);}
    }
}
