using UnityEngine;

namespace HUSEscape.World
{
    [DefaultExecutionOrder(1050)]
    public sealed class MidnightBatonGrip : MonoBehaviour
    {
        private Transform wrist, index, little;

        internal void Bind(Animator rig)
        {
            wrist = rig.GetBoneTransform(HumanBodyBones.RightHand);
            index = rig.GetBoneTransform(HumanBodyBones.RightIndexProximal);
            little = rig.GetBoneTransform(HumanBodyBones.RightLittleProximal);
            LateUpdate();
        }

        private void LateUpdate()
        {
            if (!wrist) return;
            if (!index || !little)
            {
                transform.SetPositionAndRotation(wrist.position + wrist.forward * .045f, wrist.rotation);
                return;
            }
            Vector3 knuckles = (index.position + little.position) * .5f;
            Vector3 shaft = (index.position - little.position).normalized;
            Vector3 fingers = Vector3.ProjectOnPlane(knuckles - wrist.position, shaft).normalized;
            if (shaft.sqrMagnitude < .1f || fingers.sqrMagnitude < .1f) return;
            Vector3 palm = Vector3.Lerp(wrist.position, knuckles, SecurityRoute.Revised ? .88f : .77f);
            Vector3 inward = Vector3.Cross(fingers, shaft);
            transform.SetPositionAndRotation(palm + inward * (SecurityRoute.Revised ? .026f : .018f), Quaternion.LookRotation(fingers, shaft));
        }
    }
}
