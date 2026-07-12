using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 玩家拾取：按 E 拾取附近物体；空手拾取，有物品则与目标交换位置。
/// </summary>
[RequireComponent(typeof(PlayerController))]
public class PlayerPickup : MonoBehaviour
{
    [SerializeField] Transform holdPoint;
    [Tooltip("玩家搜索附近可拾取物的最大范围，实际能否拾取由各物体自己的 Interact Radius 决定。")]
    [SerializeField] float searchRadius = 3f;
    [SerializeField] LayerMask pickupLayer = ~0;

    readonly HashSet<Pickupable> nearbyPickupables = new HashSet<Pickupable>();

    public Pickupable HeldItem { get; private set; }

    void Awake()
    {
        if (holdPoint == null)
        {
            var holdObject = new GameObject("HoldPoint");
            holdObject.transform.SetParent(transform);
            holdObject.transform.localPosition = new Vector3(0f, 0.75f, 0f);
            holdPoint = holdObject.transform;
        }
    }

    void Update()
    {
        if (!PlayerInput.InteractPressed)
            return;
        
        var target = GetNearestPickupable();
        if (target == null)
            return;

        if (HeldItem == null)
            PickUp(target);
        else
            SwapWith(target);
    }

    public void RegisterNearby(Pickupable pickupable)
    {
        if (pickupable != null && !pickupable.IsHeld)
            nearbyPickupables.Add(pickupable);
    }

    public void UnregisterNearby(Pickupable pickupable)
    {
        if (pickupable != null)
            nearbyPickupables.Remove(pickupable);
    }

    public void OnMapFlipped(bool flipped)
    {
        if (holdPoint == null)
            return;

        var local = holdPoint.localPosition;
        holdPoint.localPosition = new Vector3(local.x, Mathf.Abs(local.y) * (flipped ? -1f : 1f), local.z);
    }

    public void ReleaseHeldAt(Vector2 worldPosition)
    {
        if (HeldItem == null)
            return;

        var item = HeldItem;
        HeldItem = null;
        item.PlaceAt(worldPosition);
    }

    public void ClearHeld()
    {
        if (HeldItem == null)
            return;

        var item = HeldItem;
        HeldItem = null;
        item.PlaceAt(holdPoint.position);
    }

    Pickupable GetNearestPickupable()
    {
        Pickupable nearest = null;
        float nearestSqrDistance = float.MaxValue;
        var playerPosition = (Vector2)transform.position;

        nearbyPickupables.RemoveWhere(item => item == null || item.IsHeld);

        foreach (var pickupable in nearbyPickupables)
        {
            if (!pickupable.IsWithinInteractRange(playerPosition))
                continue;

            float sqrDistance = ((Vector2)pickupable.transform.position - playerPosition).sqrMagnitude;
            if (sqrDistance >= nearestSqrDistance)
                continue;

            nearestSqrDistance = sqrDistance;
            nearest = pickupable;
        }

        if (nearest != null)
            return nearest;

        var hits = Physics2D.OverlapCircleAll(playerPosition, searchRadius, pickupLayer);
        foreach (var hit in hits)
        {
            var pickupable = hit.GetComponent<Pickupable>();
            if (pickupable == null || pickupable.IsHeld)
                continue;

            if (!pickupable.IsWithinInteractRange(playerPosition))
                continue;

            float sqrDistance = ((Vector2)pickupable.transform.position - playerPosition).sqrMagnitude;
            if (sqrDistance >= nearestSqrDistance)
                continue;

            nearestSqrDistance = sqrDistance;
            nearest = pickupable;
        }

        return nearest;
    }

    void PickUp(Pickupable pickupable)
    {
        HeldItem = pickupable;
        pickupable.AttachTo(this, holdPoint);
    }

    void SwapWith(Pickupable target)
    {
        var swapPosition = target.transform.position;
        var previousHeld = HeldItem;

        HeldItem = null;
        previousHeld.PlaceAt(swapPosition);
        PickUp(target);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.95f, 0.75f, 0.2f, 0.35f);
        Gizmos.DrawWireSphere(transform.position, searchRadius);
    }
}
