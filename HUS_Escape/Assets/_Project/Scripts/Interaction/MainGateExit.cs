using HUSEscape.AI;
using HUSEscape.World;
using UnityEngine;

/// <summary>The Phase 16 northwest exit, using the shared journey victory transaction.</summary>
public sealed class MainGateExit : MonoBehaviour
{
    public JourneySceneEntry entry;
    public BoxCollider exitZone, controlZone;
    public bool IsNear => entry != null && entry.player != null && exitZone != null &&
        exitZone.enabled && exitZone.gameObject.activeInHierarchy && exitZone.bounds.Contains(entry.player.bounds.center);
    /// <summary>Missing security configuration fails closed. Retains the accepted Phase 16 policy.</summary>
    public bool IsThreatened
    {
        get
        {
            if (entry == null || entry.guards == null || entry.guards.Length == 0 || controlZone == null ||
                !controlZone.enabled || !controlZone.gameObject.activeInHierarchy) return true;
            foreach (var npc in entry.guards)
            {
                if (npc == null) return true;
                if (npc.isActiveAndEnabled && npc.IsPursuing &&
                    (controlZone.bounds.Contains(npc.transform.position) || npc.HasLineOfSight)) return true;
            }
            return false;
        }
    }
    private bool Available => IsNear && entry.Session != null && !entry.Session.IsLoading && !entry.Gate.IsBlocked;
    /// <summary>Authoritative progress, threat and outcome checks stay in JourneySession.</summary>
    public bool TryUse() => entry != null && entry.Session != null && entry.Session.TryEscape(this);
    private void Update()
    {
        if (!Available || !entry.Gate.PlayerPressed("Interact")) return;
        if (!TryUse()) entry.ui.ShowInformation("CỔNG CHÍNH", entry.Session.LastMessage);
    }
    private void OnGUI()
    {
        if (!Available) return;
        string prompt = IsThreatened ? "Đang bị phát hiện tại cổng — hãy khuất tầm nhìn và chờ mất dấu." :
            "E — Cổng chính Tây Bắc / Hoàn thành hành trình (cần đủ tiến độ Floor, Campus và Office)";
        if (UIInteractionPrompt.Show(this, prompt, entry.ui.Presentation, entry.player.transform)) return;
        GUI.Box(new Rect(Screen.width * .18f, Screen.height * .82f, Screen.width * .64f, 65), prompt);
    }
}
