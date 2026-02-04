using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform))]
public class UIHitboxOverlay : MonoBehaviour
{
    public bool show = true;
    [Range(0f, 0.8f)] public float alpha = 0.25f;
    public Color fillColor = new Color(1f, 0f, 0f, 1f);

    private Image _img;

    void OnEnable() => Ensure();
    void OnValidate() => Apply();

    void Ensure()
    {
        if (_img == null)
        {
            _img = GetComponent<Image>();
            if (_img == null) _img = gameObject.AddComponent<Image>();
            _img.raycastTarget = false;
        }
        Apply();
    }

    void Apply()
    {
        if (_img == null) return;
        _img.enabled = show;
        var c = fillColor; c.a = alpha;
        _img.color = c;
    }
}