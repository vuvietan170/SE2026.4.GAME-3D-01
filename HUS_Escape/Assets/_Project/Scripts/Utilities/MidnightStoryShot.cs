using System;
using HUSEscape.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HUSEscape.World
{
    /// <summary>Short authored cuts on the scene camera. Gameplay stays frozen by its existing input gate.</summary>
    internal sealed class MidnightStoryShot : MonoBehaviour
    {
        private JourneySceneEntry entry;
        private Camera view;
        private PlayerHeldItem reading;
        private Vector3 originalPosition, focus, actor;
        private Quaternion originalRotation;
        private float originalFov, age, duration;
        private string first, second;
        private int direction;
        private bool playing;
        private Action onFinish;
        private Font font;
        private GUIStyle captions, note;
        private readonly RaycastHit[] hits = new RaycastHit[16];

        internal bool Begin(JourneySceneEntry area, Vector3 target, string firstLine, string secondLine,
            int side, float seconds, Action done, bool readRecord)
        {
            if (!area || !area.viewCamera || !area.Gate.Acquire(this)) return false;
            entry = area;
            view = area.viewCamera;
            originalPosition = view.transform.position;
            originalRotation = view.transform.rotation;
            originalFov = view.fieldOfView;
            actor = area.player.bounds.center + Vector3.up * .37f;
            focus = Vector3.Distance(actor, target) <= 12 ? target : actor;
            first = firstLine;
            second = secondLine;
            direction = side;
            duration = seconds;
            onFinish = done;
            var label = area.ui.Presentation ? area.ui.Presentation.GetComponentInChildren<Text>(true) : null;
            font = label ? label.font : null;
            if (readRecord)
            {
                reading = area.player.GetComponentInChildren<PlayerHeldItem>();
                if (reading) reading.Read(true);
            }
            playing = true;
            Debug.Log("[V44.7 story] Camera started.");
            return true;
        }

        private void Update()
        {
            if (!playing) return;
            if (!entry || !view || !entry.Gate.IsTopModal(this)) { End(false); return; }
            age += Time.unscaledDeltaTime;
            if (entry.Gate.ConsumeUi("Cancel", this) || Keyboard.current?.escapeKey.wasPressedThisFrame == true ||
                Gamepad.current?.startButton.wasPressedThisFrame == true)
            {
                Debug.Log("[V44.7 story] Camera skipped.");
                End(true);
            }
            else if (age >= duration)
            {
                Debug.Log("[V44.7 story] Camera completed.");
                End(true);
            }
        }

        private void LateUpdate()
        {
            if (!playing) return;
            float t = Mathf.Clamp01(age / duration);
            float blend = Mathf.SmoothStep(0, 1, Mathf.Min(age / .42f, (duration - age) / .52f));
            var facing = Vector3.ProjectOnPlane(originalRotation * Vector3.forward, Vector3.up).normalized;
            var right = Vector3.Cross(Vector3.up, facing);
            var subject = Vector3.Lerp(actor, focus, Mathf.Lerp(.24f, .80f, t));
            var wish = subject - facing * Mathf.Lerp(2.55f, 1.90f, t) +
                right * direction * Mathf.Lerp(.70f, .31f, t) + Vector3.up * Mathf.Lerp(.48f, .18f, t);
            Vector3 ray = wish - subject;
            int count = Physics.SphereCastNonAlloc(subject, .16f, ray.normalized, hits, ray.magnitude,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float range = ray.magnitude;
            for (int i = 0; i < count; i++)
                if (hits[i].collider && !hits[i].collider.transform.IsChildOf(entry.player.transform))
                    range = Mathf.Min(range, Mathf.Max(.20f, hits[i].distance - .13f));
            Vector3 shot = subject + ray.normalized * range;
            Quaternion aim = Quaternion.LookRotation(subject - shot, Vector3.up);
            view.transform.SetPositionAndRotation(Vector3.Lerp(originalPosition, shot, blend),
                Quaternion.Slerp(originalRotation, aim, blend));
            view.fieldOfView = Mathf.Lerp(originalFov, direction < 0 ? 49f : 43f, blend);
        }

        private void End(bool complete)
        {
            if (!playing) return;
            playing = false;
            if (view)
            {
                view.transform.SetPositionAndRotation(originalPosition, originalRotation);
                view.fieldOfView = originalFov;
            }
            if (reading) reading.Read(false);
            if (entry && entry.Gate) entry.Gate.Release(this);
            if (complete) onFinish?.Invoke();
            Destroy(this);
        }

        private void OnDisable() => End(false);

        private void OnGUI()
        {
            if (!playing || Event.current.type != EventType.Repaint) return;
            float scale = Screen.height / 1080f;
            float width = Screen.width / scale;
            var matrix = GUI.matrix;
            var color = GUI.color;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            captions ??= new GUIStyle(GUI.skin.label)
            {
                font = font, alignment = TextAnchor.MiddleCenter, fontSize = 29, wordWrap = true
            };
            note ??= new GUIStyle(captions) { fontSize = 18, alignment = TextAnchor.MiddleRight };
            GUI.color = Color.black;
            GUI.DrawTexture(new Rect(0, 0, width, 59), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0, 928, width, 152), Texture2D.whiteTexture);
            GUI.color = new Color(.96f, .93f, .87f);
            GUI.Label(new Rect(width*.14f, 939, width*.72f, 94), age < duration*.51f ? first : second, captions);
            GUI.Label(new Rect(34, 1038, width-68, 27), "Esc / Start · Bỏ qua", note);
            GUI.color = color;
            GUI.matrix = matrix;
        }
    }
}
