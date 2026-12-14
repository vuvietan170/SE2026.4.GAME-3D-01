using UnityEngine;

namespace HUSEscape.World
{
    /// <summary>Presentation-only inertial banking, rotors and treads; the AI root remains authoritative.</summary>
    public sealed class T3MechanicalPose : MonoBehaviour
    {
        public T3Scanner scanner;
        public Transform movingBody;
        public Transform[] wheelsOrRotors;
        public Transform sensor;
        private Quaternion neutralBody, neutralSensor;
        private Vector3 last;
        private float lastYaw, spin, speed, turn, jam;

        private void OnEnable()
        {
            neutralBody = movingBody.localRotation;
            if (sensor) neutralSensor = sensor.localRotation;
            last = transform.position;
            lastYaw = transform.eulerAngles.y;
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0 || !movingBody.gameObject.activeInHierarchy) return;
            Vector3 delta = (transform.position-last)/dt;
            last = transform.position;
            float yaw = transform.eulerAngles.y;
            turn = Mathf.Lerp(turn, Mathf.Clamp(Mathf.DeltaAngle(lastYaw, yaw)/dt,-170,170), 1-Mathf.Exp(-dt*8));
            lastYaw = yaw;
            speed = Mathf.Lerp(speed, Vector3.ProjectOnPlane(delta,Vector3.up).magnitude, 1-Mathf.Exp(-dt*7));
            if (scanner)
            {
                bool disabled = scanner.expansion.IsJammed(transform.position);
                jam = Mathf.MoveTowards(jam,disabled ? 1 : 0,dt*3);
                spin = Mathf.MoveTowards(spin,disabled ? 0 : 1460 + 85*speed,dt*4000);
                movingBody.localRotation = neutralBody * Quaternion.Euler(4.8f*speed-7*jam,0,
                    -turn*.11f+Mathf.Sin(Time.time*27)*jam*4);
                for(int i=0;i<wheelsOrRotors.Length;i++)
                    wheelsOrRotors[i].Rotate(Vector3.up, (i%2==0 ? spin : -spin)*dt, Space.Self);
            }
            else
            {
                movingBody.localRotation = neutralBody * Quaternion.Euler(Mathf.Sin(Time.time*19)*Mathf.Min(1.4f,speed*.6f),0,-turn*.032f);
                for(int i=0;i<wheelsOrRotors.Length;i++)
                    wheelsOrRotors[i].Rotate(Vector3.up,(speed*250+(i<wheelsOrRotors.Length*.5f?turn:-turn))*dt,Space.Self);
                if (sensor) sensor.localRotation = neutralSensor * Quaternion.Euler(0,Mathf.Sin(Time.time*2.5f)*23*Mathf.Clamp01(1-speed*.25f),0);
            }
        }
    }
}
