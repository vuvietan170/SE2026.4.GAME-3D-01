using UnityEngine;

namespace HUSEscape.World
{
    internal sealed class SecurityCameraWatch : MonoBehaviour
    {
        private JourneySceneEntry entry;
        private Light scanner;
        private float exposure, nextAlarm;
        private Quaternion forward;
        internal void Bind(JourneySceneEntry area)
        {
            entry=area;
            scanner=new GameObject("Vùng quét camera an ninh").AddComponent<Light>();
            scanner.transform.SetParent(transform,false);
            scanner.transform.localPosition = Vector3.zero;
            scanner.type=LightType.Spot; scanner.spotAngle=35;
            scanner.range=10; scanner.shadows=LightShadows.None;
            forward=Quaternion.LookRotation(new Vector3(-21f,6.4f,67.2f)-transform.position);
        }

        private void Update()
        {
            if (!entry || !entry.Gadgets || !scanner) return;
            bool online=!entry.Gadgets.CamerasOffline;
            scanner.enabled=online;
            if (!online || !entry.Gadgets.AllowsInput) return;
            scanner.transform.rotation=Quaternion.AngleAxis(Mathf.Sin(Time.time*.8f)*31,Vector3.up)*forward;
            scanner.color=exposure>.25f ? new Color(1,.17f,.08f) : new Color(.71f,.85f,.94f);
            scanner.intensity=exposure>.25f ? 5f : 2.4f;
            var target=entry.player.bounds.center;
            var ray=target-transform.position;
            bool seen=ray.sqrMagnitude<100 && ray.sqrMagnitude>.01f &&
                Vector3.Dot(ray.normalized,scanner.transform.forward)>.956f &&
                Physics.Raycast(transform.position+ray.normalized*.16f,ray.normalized,out var hit,ray.magnitude,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) && hit.collider==entry.player;
            exposure=Mathf.MoveTowards(exposure,seen ? 1f : 0f,Time.deltaTime*(seen ? 1.25f : 2f));
            if (exposure<.85f || Time.time<nextAlarm) return;
            nextAlarm=Time.time+4f;
            entry.Gadgets.Feedback("Camera đã phát hiện chuyển động. Hãy khuất tầm nhìn.");
            foreach (var guard in entry.guards)
                if (guard && (guard.transform.position-target).sqrMagnitude<225f)
                    guard.ReceiveAlarm(target);
        }
    }
}
