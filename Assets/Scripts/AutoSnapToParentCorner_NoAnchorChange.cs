using System;
using UnityEngine;

[ExecuteAlways]
[DisallowMultipleComponent]
public class AutoSnapToParentCorner_NoAnchorChange : MonoBehaviour
{
    public enum Corner { TopLeft, TopRight, BottomLeft, BottomRight }

    [Header("Target")]
    public RectTransform target; // nếu null => lấy RectTransform của object này
    public Corner corner = Corner.TopLeft;

    [Header("Padding (px in UI local space)")]
    public Vector2 padding = new Vector2(10f, 10f);

    [Header("Options")]
    [Tooltip("Nếu bật: giữ nguyên pivot hiện tại. Nếu tắt: pivot sẽ set theo corner (0/1).")]
    public bool keepPivot = true;

    [Tooltip("Tự cập nhật khi parent/target đổi size (CanvasScaler/orientation).")]
    public bool applyOnRectChange = true;

    void Reset() => target = transform as RectTransform;

    void OnEnable() => Apply();

#if UNITY_EDITOR
    void OnValidate()
    {
        if (!target) target = transform as RectTransform;
        Apply();
    }
#endif

    void OnRectTransformDimensionsChange()
    {
        if (!applyOnRectChange) return;
        if (!target) return;
        Apply();
    }

    private void Update()
    {
        Apply();
    }

    [ContextMenu("Apply Now")]
    public void Apply()
    {
        if (!target) target = transform as RectTransform;
        if (!target) return;

        var parent = target.parent as RectTransform;
        if (!parent) return;

        // 1) Optional pivot set (không đụng anchor)
        if (!keepPivot)
        {
            target.pivot = corner switch
            {
                Corner.TopLeft => new Vector2(0f, 1f),
                Corner.TopRight => new Vector2(1f, 1f),
                Corner.BottomLeft => new Vector2(0f, 0f),
                Corner.BottomRight => new Vector2(1f, 0f),
                _ => target.pivot
            };
        }

        float pw = parent.rect.width;
        float ph = parent.rect.height;

        // 2) Tính vị trí góc parent trong local space của parent
        Vector2 parentCornerLocal = corner switch
        {
            Corner.BottomLeft  => new Vector2(-parent.pivot.x * pw, -parent.pivot.y * ph),
            Corner.TopLeft     => new Vector2(-parent.pivot.x * pw, (1f - parent.pivot.y) * ph),
            Corner.TopRight    => new Vector2((1f - parent.pivot.x) * pw, (1f - parent.pivot.y) * ph),
            Corner.BottomRight => new Vector2((1f - parent.pivot.x) * pw, -parent.pivot.y * ph),
            _ => Vector2.zero
        };

        // 3) Vị trí "góc mong muốn" (đẩy vào trong theo padding)
        Vector2 desiredCornerLocal = corner switch
        {
            Corner.TopLeft     => parentCornerLocal + new Vector2(+padding.x, -padding.y),
            Corner.TopRight    => parentCornerLocal + new Vector2(-padding.x, -padding.y),
            Corner.BottomLeft  => parentCornerLocal + new Vector2(+padding.x, +padding.y),
            Corner.BottomRight => parentCornerLocal + new Vector2(-padding.x, +padding.y),
            _ => parentCornerLocal
        };

        // 4) Từ vị trí góc mong muốn => suy ra vị trí pivot của target
        float tw = target.rect.width;
        float th = target.rect.height;
        Vector2 pv = target.pivot;

        Vector2 pivotLocal = corner switch
        {
            Corner.TopLeft =>
                desiredCornerLocal + new Vector2(+pv.x * tw, -(1f - pv.y) * th),

            Corner.TopRight =>
                desiredCornerLocal + new Vector2(-(1f - pv.x) * tw, -(1f - pv.y) * th),

            Corner.BottomLeft =>
                desiredCornerLocal + new Vector2(+pv.x * tw, +pv.y * th),

            Corner.BottomRight =>
                desiredCornerLocal + new Vector2(-(1f - pv.x) * tw, +pv.y * th),

            _ => desiredCornerLocal
        };

        // 5) Chuyển parent-local pivot position -> anchoredPosition (giữ nguyên anchors)
        // Nếu anchors bị stretch (min != max) thì anchoredPosition vẫn chạy, nhưng ý nghĩa "bám góc" sẽ kém ổn định.
        Vector2 anchor = (target.anchorMin + target.anchorMax) * 0.5f;

        Vector2 anchorRefLocal = new Vector2(
            (anchor.x - parent.pivot.x) * pw,
            (anchor.y - parent.pivot.y) * ph
        );

        target.anchoredPosition = pivotLocal - anchorRefLocal;
    }
}
