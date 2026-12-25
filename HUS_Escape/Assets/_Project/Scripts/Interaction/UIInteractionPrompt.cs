using HUSEscape.UI;
using UnityEngine;

/// <summary>Stateless presentation adapter. Existing components still decide eligibility and execute E/F.</summary>
internal static class UIInteractionPrompt
{
    internal static bool Show(Component source, string message, GameplayHUDView view, Transform actor)
    {
        message = message.Replace("Cua da khoa! Can tim chia khoa.", "Cửa đã khóa! Cần tìm chìa khóa.")
            .Replace("Da mo khoa cua!", "Đã mở khóa cửa!").Replace("Loi: chua co kho do!", "Chưa tìm thấy túi đồ của nhân vật.")
            .Replace("Chia khoa", "Chìa khóa");
        if (view == null || source.gameObject.scene != view.gameObject.scene) return false;
        float distance = actor != null ? (source.transform.position - actor.position).sqrMagnitude : float.MaxValue;
        view.OfferPrompt(source, message, distance, message.StartsWith("F — Nhặt", System.StringComparison.Ordinal));
        return true;
    }
}
