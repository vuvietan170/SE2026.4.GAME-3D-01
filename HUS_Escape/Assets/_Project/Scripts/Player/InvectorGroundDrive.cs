using System;
using UnityEngine;

namespace HUSEscape.Player
{
    /// <summary>Connects the optional licensed motor to the player without introducing a Rigidbody.</summary>
    public interface IInvectorGroundDrive
    {
        Vector3 GetVelocity(Vector3 direction, bool sprint);
        void ResetMovement();
        void Present(bool grounded, bool launched, bool blocked, float groundClearance);
    }

    /// <summary>Preserves ground speed when handing locomotion back from a moving crouch.</summary>
    public interface IInvectorGroundHandoff
    {
        void ResumeFromCrouch(Vector3 direction, float speed);
    }

    /// <summary>Registers the local Invector implementation before scene players initialize.</summary>
    public static class InvectorGroundDrive
    {
        public const string ControllerResource = "HUSV12/Locomotion";
        public const string AuthoredActionResource = "HUSV13/Locomotion";
        public const string InteractionResource = "HUSV14/Locomotion";
        public const string MovementPolishResource = "HUSV15/Locomotion";
        public const string StealthPolishResource = "HUSV16/Locomotion";
        private static Func<GameObject, Animator, IInvectorGroundDrive> create;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => create = null;

        public static void Register(Func<GameObject, Animator, IInvectorGroundDrive> factory) =>
            create = factory ?? throw new ArgumentNullException(nameof(factory));

        internal static IInvectorGroundDrive TryAttach(GameObject owner, Animator rig)
        {
            var controller = Resources.Load<RuntimeAnimatorController>(StealthPolishResource);
            if (!controller) controller = Resources.Load<RuntimeAnimatorController>(MovementPolishResource);
            if (!controller) controller = Resources.Load<RuntimeAnimatorController>(InteractionResource);
            if (!controller) controller = Resources.Load<RuntimeAnimatorController>(AuthoredActionResource);
            if (!controller) controller = Resources.Load<RuntimeAnimatorController>(ControllerResource);
            if (!rig.isHuman || !controller || create == null) return null;
            rig.runtimeAnimatorController = controller;
            return create(owner, rig);
        }
    }
}
