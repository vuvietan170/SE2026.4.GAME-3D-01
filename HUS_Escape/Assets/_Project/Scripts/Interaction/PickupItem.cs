
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using HUSEscape.Inventory;
using HUSEscape.Player;

public class PickupItem : MonoBehaviour
{
    [Header("Item")]
    [SerializeField] private string itemId = "Key01";
    [SerializeField] private string itemName = "Chia khoa";

    [Header("References")]
    [SerializeField] private Transform player;
    [SerializeField] private Animator playerAnimator;

    [Header("Pickup Settings")]
    [SerializeField] private float interactionDistance = 1.5f;
    [SerializeField] private float pickupDelay = 0.6f;

    private PlayerInventory inventory;
    private bool isPickingUp;
    private bool collected;
    private PlayerHeldItem contact;
    private readonly List<Renderer> heldVisuals = new();
    public string ItemId => itemId;
    public bool IsCollected => collected;
    public bool IsBusy => isPickingUp && !collected;

    /// <summary>Restores a validated pickup flag without triggering animation or adding inventory items.</summary>
    public void RestoreState(bool wasCollected, bool available)
    {
        StopAllCoroutines();
        if (contact) contact.CancelAction();
        contact = null;
        RestoreVisuals();
        collected = wasCollected; isPickingUp = false;
        gameObject.SetActive(available && !collected);
    }

    private void Start()
    {
        ResolvePlayer();
    }

    private void Update()
    {
        if (contact && !contact.IsBusy)
        {
            contact = null;
            isPickingUp = false;
            RestoreVisuals();
        }
        if (IsSelectedTarget() && InteractionSelection.Pressed(player, "Pickup")
            && !collected && !isPickingUp)
        {
            var held = playerAnimator ? playerAnimator.GetComponent<PlayerHeldItem>() : null;
            if (held && held.Available)
            {
                if (player.TryGetComponent<CharacterController>(out var controller) && !controller.isGrounded) return;
                var mesh = GetComponentInChildren<Renderer>();
                Vector3 target = mesh ? mesh.bounds.center : transform.position;
                bool kneeling = held.CanUseKneelingPickup(target);
                if (!held.Perform(HeldProp.Key, kneeling ? 1.76f : Mathf.Max(.88f, pickupDelay + .22f),
                    kneeling ? 1.02f : pickupDelay,
                    _ => CommitHeldPickup(), target, BeginGrip)) return;
                contact = held;
                isPickingUp = true;
                if (kneeling) held.BeginKneelingPickup();
                else if (!held.UsesInteractionPickup) playerAnimator.SetTrigger("GrabTorch");
            }
            else StartCoroutine(Pickup());
        }
    }

    private bool BeginGrip()
    {
        if (!isActiveAndEnabled || !IsNearPlayer()) return false;
        foreach (var visiblePart in GetComponentsInChildren<Renderer>())
        {
            if (!visiblePart.enabled) continue;
            heldVisuals.Add(visiblePart);
            visiblePart.enabled = false;
        }
        return true;
    }

    private void RestoreVisuals()
    {
        foreach (var visiblePart in heldVisuals) if (visiblePart) visiblePart.enabled = true;
        heldVisuals.Clear();
    }

    private bool CommitHeldPickup()
    {
        contact = null;
        if (!isActiveAndEnabled || !inventory || !IsNearPlayer() || !inventory.AddItem(itemId))
        { isPickingUp = false; RestoreVisuals(); return false; }
        collected = true;
        Debug.Log("Đã thêm vào kho: " + itemName);
        gameObject.SetActive(false);
        return true;
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        if (contact) contact.CancelAction();
        contact = null;
        isPickingUp = false;
        RestoreVisuals();
    }

    private bool ResolvePlayer() => InteractionSelection.Resolve(this, ref player, ref playerAnimator, out inventory);

    private bool IsSelectedTarget()
    {
        if (!ResolvePlayer() || !IsNearPlayer()) { return false; }
        return InteractionSelection.IsNearest(this, player,
            item => !item.collected && item.ResolvePlayer() && item.player == player && item.IsNearPlayer(), false);
    }

    private bool IsNearPlayer()
    {
        Vector3 distance = player.position - transform.position;

        return distance.sqrMagnitude <=
            interactionDistance * interactionDistance;
    }

    private IEnumerator Pickup()
    {
        if (inventory == null)
        {
            Debug.LogError(
                "PlayerInventory chưa được gắn vào Player.");
            yield break;
        }

        isPickingUp = true;

        if (playerAnimator != null)
            playerAnimator.SetTrigger("GrabTorch");

        yield return new WaitForSeconds(pickupDelay);

        if (inventory.AddItem(itemId))
        {
            collected = true;
            Debug.Log("Đã thêm vào kho: " + itemName);
            gameObject.SetActive(false);
        }
        else
        {
            Debug.LogWarning(
                "Vật phẩm đã có trong kho: " + itemId);
            isPickingUp = false;
        }
    }

    private void OnGUI()
    {
        if (collected || isPickingUp || !IsSelectedTarget())
            return;

        if (UIInteractionPrompt.Show(this, "F — Nhặt: " + itemName, player.GetComponentInParent<InventoryUI>()?.Presentation, player)) return;
        GUI.Box(
            new Rect(
                Screen.width / 2f - 120f,
                Screen.height - 160f,
                240f,
                45f
            ),
            "Nhan F de nhat: " + itemName
        );
    }
}
