using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasScaler))]
public class DynamicCanvasMatch : MonoBehaviour
{
    // Reference luôn là 1080 x 1920
    [SerializeField] private Vector2 referenceResolution = new Vector2(1080, 1920);

    [SerializeField] CanvasScaler _scaler;

    void Awake()
    {
        ApplyMatch();
    }

    // Nếu có case đổi resolution / xoay màn trong runtime
    void OnRectTransformDimensionsChange()
    {
        ApplyMatch();
    }

    [Button("Get Canvas")]
    void GetCanvas()
    {
        _scaler = GetComponent<CanvasScaler>();
    }

    [Button]
    void ApplyMatch()
    {
        if (_scaler == null) return;
        
        // Setup cố định cho Canvas
        _scaler.uiScaleMode        = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        _scaler.referenceResolution = referenceResolution;
        _scaler.screenMatchMode    = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;

        // x / y của màn hình hiện tại
        float ratio      = (float)Screen.width / Screen.height;   // x / y
        float refRatio   = 1080f / 1920f;                        // 1080 / 1920
        float refRatio2  = 1080f / 2160f;                        // 1080 / 2160

        float match;

        // Nếu x/y > 1080/1920  -> Match = 1 (giữ Height)
        if (ratio > refRatio)
        {
            match = 1f;
        }
        else
        {
            // x/y <= 1080/1920
            if (ratio >= refRatio2)
            {
                // Trường hợp 1: 1080/2160 <= x/y <= 1080/1920 -> Match = 1
                match = 1f;
            }
            else
            {
                // Trường hợp 2: x/y < 1080/2160 -> Match = 0.5
                match = 0.5f;
            }
        }

        _scaler.matchWidthOrHeight = match;

        Debug.Log(
            $"[DynamicCanvasMatch] Screen {Screen.width}x{Screen.height}, " +
            $"ratio={ratio:F4}, match={match:F2}"
        );
    }
}