using UnityEngine;

namespace Driftlight
{
    [DefaultExecutionOrder(-50)]
    [RequireComponent(typeof(ShipController))]
    public sealed class ShipAutopilot : MonoBehaviour
    {
        ShipController ship;
        Blaster blaster;
        EnemyDrone target;
        float nextReport;
        void Awake()
        {
            ship=GetComponent<ShipController>();
            blaster=GetComponent<Blaster>();
        }

        void Update()
        {
            blaster.triggerHeld=false;
            if (!ship.ControlsEnabled || Campaign.Blocked) return;
            if (!target || !target.Targetable || (target.transform.position-transform.position).sqrMagnitude>400*400)
                target=EnemyDrone.Nearest(transform.position);
            ship.boost=false;
            ship.thrust=ship.strafe=ship.lift=ship.roll=0;
            if (!target) { ship.steer=Vector2.zero; return; }
            Vector3 to=target.transform.position-transform.position;
            float distance=to.magnitude;
            var aim=to+target.Velocity*(distance/blaster.projectilePrefab.speed);
            Vector3 local=transform.InverseTransformDirection(aim.normalized);
            var steer=new Vector2(Mathf.Clamp(local.x*2.8f,-1,1),Mathf.Clamp(local.y*2.8f,-1,1));
            if (local.z<0) steer.x=local.x>=0?1:-1;
            ship.steer=Vector2.Lerp(ship.steer,steer,1-Mathf.Exp(-8*Time.deltaTime));
            ship.roll=Mathf.Clamp(transform.right.y*2,-1,1)*.5f;
            ship.thrust=distance>165?1f:distance<60?-.75f:.2f;
            ship.boost=distance>320;
            ship.strafe=.75f*Mathf.Sin(Time.time*1.45f);
            ship.lift=.55f*Mathf.Cos(Time.time*1.8f);
            var cam=Camera.main;
            blaster.triggerHeld=distance<300 && Vector3.Angle(cam.transform.forward,aim)<10;
            if (Time.time>nextReport)
            {
                nextReport=Time.time+15;
                Debug.Log($"[PILOT] wave={GameState.Current.cleared+1} kills={GameState.Current.kills} enemies={EnemyDrone.Active.Count} hull={ship.GetComponent<Health>().Hull:0}");
            }
        }
    }
}
