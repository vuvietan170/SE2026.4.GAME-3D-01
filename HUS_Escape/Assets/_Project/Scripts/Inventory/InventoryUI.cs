
using System;
using System.Collections.Generic;
using UnityEngine;
using HUSEscape.Inventory;

[DefaultExecutionOrder(-9050)]
public class InventoryUI : MonoBehaviour, HUSEscape.Player.IGameplayPauseOwner
{
    [Serializable]
    public class ItemVisual
    {
        public string itemId;
        public string displayName;
        [TextArea] public string description;
        public Texture2D icon;
    }

    [Header("References")]
    [SerializeField] private PlayerInventory inventory;
    [SerializeField] private HUSEscape.UI.GameplayHUDView presentation;

    [Header("Item Display Data")]
    [SerializeField] private List<ItemVisual> itemVisuals = new();

    private bool isOpen;
    public bool IsOpen => isOpen;
    public bool IsPauseOpen => isOpen;
    /// <summary>Gets the explicitly bound scene view for presentation-only interaction adapters.</summary>
    public HUSEscape.UI.GameplayHUDView Presentation => presentation;
    private HUSEscape.Player.GameplayInputGate gate;
    private void BindGate()
    {
        var next = GetComponent<HUSEscape.Player.GameplayInputGate>();
        if (next == gate) return;
        if (gate != null) gate.Deactivated -= Close;
        gate = next;
        if (gate != null) gate.Deactivated += Close;
    }
    public bool SetOpen(bool open)
    {
        BindGate();
        if (open)
        {
            if (!isActiveAndEnabled || gate == null || !gate.CanOpenMenus || !gate.Acquire(this)) return false;
            isOpen = true;
        }
        else { isOpen = false; if (gate != null) gate.Release(this); }
        if (presentation != null) { RefreshPresentation(); presentation.SetInventory(isOpen, inventory != null ? inventory.ItemIds.Count : 0); }
        return true;
    }
    private void Close() => SetOpen(false);
    private void OnEnable() { if (presentation != null) presentation.InventoryCloseRequested += Close; }
    private void OnDisable()
    {
        if (presentation != null) presentation.InventoryCloseRequested -= Close;
        Close(); if (gate != null) gate.Deactivated -= Close; gate = null;
    }

    private const int Columns = 4;
    private const int Rows = 3;

    private void Awake()
    {
        if (inventory == null)
            inventory = GetComponent<PlayerInventory>();
    }

    private void Update()
    {
        BindGate(); if (gate == null) return;
        if (isOpen)
        {
            if (gate.ConsumeUi("Inventory", this) || gate.ConsumeUi("Cancel", this)) SetOpen(false);
        }
        else if (!gate.IsBlocked && gate.UiPressed("Inventory")) SetOpen(true);
    }

    private ItemVisual FindVisual(string itemId)
    {
        foreach (ItemVisual visual in itemVisuals)
        {
            if (visual.itemId == itemId)
                return visual;
        }

        return null;
    }

    private void LateUpdate() { if (isOpen) RefreshPresentation(); }
    private void RefreshPresentation()
    {
        if (presentation == null || inventory == null) return;
        for (int i = 0; i < Columns * Rows; i++)
        {
            var data = new HUSEscape.UI.InventorySlotData();
            if (i < inventory.ItemIds.Count)
            {
                data.Id = inventory.ItemIds[i]; var visual = FindVisual(data.Id);
                data.Name = visual != null && !string.IsNullOrWhiteSpace(visual.displayName) ? visual.displayName : data.Id;
                data.Description = visual != null ? visual.description : "";
                data.IconColor = data.Id == "Key_A102" ? new Color32(151, 186, 202, 255) : data.Id == "Key_Lab" ? new Color32(158, 190, 161, 255) : new Color32(183, 155, 101, 255);
            }
            presentation.SetSlot(i, data);
        }
        presentation.SetInventory(isOpen, inventory.ItemIds.Count);
    }

    private void OnGUI()
    {
        if (presentation != null) return;
        if (!isOpen || inventory == null)
            return;

        float width = Mathf.Min(520f, Screen.width - 24f);
        float height = 420f;
        float x = (Screen.width - width) / 2f;
        float y = Mathf.Max(8f, (Screen.height - height) / 2f);

        Rect panel = new Rect(x, y, width, height);

        Color previousColor = GUI.color;
        GUI.color = new Color(0.10f, 0.11f, 0.14f, 0.96f);
        GUI.DrawTexture(panel, Texture2D.whiteTexture);
        GUI.color = previousColor;

        GUI.Box(panel, "");

        GUIStyle titleStyle = new GUIStyle(GUI.skin.label);
        titleStyle.fontSize = 21;
        titleStyle.fontStyle = FontStyle.Bold;
        titleStyle.alignment = TextAnchor.MiddleCenter;

        GUI.Label(
            new Rect(x + 20f, y + 14f, width - 40f, 35f),
            "INVENTORY",
            titleStyle
        );

        GUI.Label(
            new Rect(x + 24f, y + 53f, width - 48f, 24f),
            $"Vat pham: {inventory.ItemIds.Count}/12"
        );

        float gap = 10f;
        float gridWidth = width - 48f;
        float slotWidth = (gridWidth - gap * 3f) / Columns;
        float slotHeight = 75f;
        float startX = x + 24f;
        float startY = y + 86f;

        string hoverName = "";
        string hoverDescription = "";

        for (int i = 0; i < Columns * Rows; i++)
        {
            int col = i % Columns;
            int row = i / Columns;

            Rect slot = new Rect(
                startX + col * (slotWidth + gap),
                startY + row * (slotHeight + gap),
                slotWidth,
                slotHeight
            );

            GUI.color = new Color(0.23f, 0.25f, 0.29f, 1f);
            GUI.Box(slot, "");
            GUI.color = previousColor;

            if (i >= inventory.ItemIds.Count)
                continue;

            string itemId = inventory.ItemIds[i];
            ItemVisual visual = FindVisual(itemId);

            string displayName =
                visual != null &&
                !string.IsNullOrWhiteSpace(visual.displayName)
                    ? visual.displayName
                    : itemId;

            string description =
                visual != null ? visual.description : "";

            if (visual != null && visual.icon != null)
            {
                Rect iconRect = new Rect(
                    slot.x + (slot.width - 36f) / 2f,
                    slot.y + 6f,
                    36f,
                    36f
                );

                GUI.DrawTexture(
                    iconRect,
                    visual.icon,
                    ScaleMode.ScaleToFit
                );
            }

            GUIStyle nameStyle = new GUIStyle(GUI.skin.label);
            nameStyle.alignment = TextAnchor.MiddleCenter;
            nameStyle.fontSize = 11;

            GUI.Label(
                new Rect(
                    slot.x + 2f,
                    slot.y + 46f,
                    slot.width - 4f,
                    22f
                ),
                displayName,
                nameStyle
            );

            if (slot.Contains(Event.current.mousePosition))
            {
                hoverName = displayName;
                hoverDescription = description;
            }
        }

        float detailsY = startY + Rows * (slotHeight + gap) + 2f;

        GUIStyle detailStyle = new GUIStyle(GUI.skin.label);
        detailStyle.wordWrap = true;
        detailStyle.fontSize = 12;

        string details = string.IsNullOrEmpty(hoverName)
            ? "Di chuot vao vat pham de xem thong tin."
            : hoverName + "\n" + hoverDescription;

        GUI.Label(
            new Rect(x + 24f, detailsY, width - 48f, 48f),
            details,
            detailStyle
        );

        GUI.Label(
            new Rect(x + 24f, y + height - 26f, width - 48f, 20f),
            "Nhan TAB de dong tui do."
        );
    }
}
