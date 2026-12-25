using HUSEscape.AI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HUSEscape.World
{
    /// <summary>Scene-local story beats. The active beat belongs to the existing T3 checkpoint.</summary>
    public sealed class MidnightPrologue : MonoBehaviour
    {
        public T3Expansion expansion;
        public MidnightCinematic cinematic;
        public Transform seat, guardMark, workDesk, exitInside, exitOutside;
        public PatrolGuard dayGuard;
        public Light daylight, monitorLight;
        public TextMesh screen;
        public AudioSource dayRoom, pa;
        public AudioClip tone, chair;
        private bool cached, showingDay;
        private Vector3 guardHome;
        private Quaternion guardRotation;
        private Color ambient;
        private float intensity, monitorBase;
        public Transform Spawn => seat;

        public string Objective => "Rời khỏi trường.";

        private bool Day => expansion.Intro >= 1 && expansion.Intro <= 3;

        public void Restore()
        {
            if (!cached)
            {
                cached = true;
                ambient = RenderSettings.ambientLight;
                intensity = RenderSettings.ambientIntensity;
                monitorBase = monitorLight.intensity;
                if (dayGuard)
                {
                    guardHome = dayGuard.transform.position;
                    guardRotation = dayGuard.transform.rotation;
                }
            }
            bool day = Day;
            if (day != showingDay)
            {
                showingDay = day;
                if (dayGuard)
                {
                    var motor = dayGuard.GetComponent<CharacterController>();
                    if (motor) motor.enabled = false;
                    dayGuard.enabled = !day;
                    dayGuard.transform.SetPositionAndRotation(day ? guardMark.position : guardHome,
                        day ? guardMark.rotation : guardRotation);
                    if (motor) motor.enabled = !day;
                }
            }
            daylight.enabled = day;
            RenderSettings.ambientLight = day ? new Color(.49f, .52f, .52f) : ambient;
            RenderSettings.ambientIntensity = day ? 1.25f : intensity;
            if (day && !dayRoom.isPlaying) dayRoom.Play();
            if (!day && dayRoom.isPlaying) dayRoom.Stop();
            bool visible = expansion.InPrologue;
            screen.gameObject.SetActive(visible);
            monitorLight.enabled = visible;
            monitorLight.intensity = monitorBase;
            screen.text = day ? "LAB • ĐỒ ÁN TỐT NGHIỆP\nHạn nộp: 08:00" :
                "LAB • PHIÊN LÀM VIỆC ĐÃ KHÓA";
        }

        private void Update()
        {
            if (!expansion.entry || !expansion.entry.Session || cinematic && cinematic.Playing) return;
            if (!expansion.AllowsInput) return;
            if (Keyboard.current?.pKey.wasPressedThisFrame == true)
            {
                expansion.entry.ui.ShowInformation("ĐIỆN THOẠI • TIN NHẮN",
                    SecurityRoute.Active ? "Tin nhắn cũ của Linh: Nếu trực đêm, hãy đọc ghi chú mình để lại ở A101." : "Linh • 18:12: Tớ về trước nhé. Nhớ gửi đồ án trước 08:00.");
                return;
            }
            if (SecurityRoute.Active || expansion.Intro != 5) return;
            var entry = expansion.entry;
            if (Vector3.Distance(entry.player.bounds.center, exitInside.position) > 2.3f) return;
            UIInteractionPrompt.Show(this, "E — Mở chốt khẩn từ bên trong", entry.ui.Presentation, entry.player.transform);
            if (!entry.Gate.PlayerPressed("Interact") || !entry.floorSave.TryPlacePrologueActor(exitOutside)) return;
            expansion.SetIntro(6);
            Restore();
            entry.Session.RequestStoryShot(MidnightCase.Lab, exitInside.position + Vector3.up * .65f);
            Debug.Log("[V36 story] LAB inside release opened; Floor01 objective resumes.");
        }
    }
}
