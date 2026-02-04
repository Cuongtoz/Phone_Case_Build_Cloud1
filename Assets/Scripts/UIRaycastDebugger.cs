using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UIRaycastDebugger : MonoBehaviour
{
    public Canvas canvas;
    public Text debugText;

    private GraphicRaycaster _raycaster;
    private PointerEventData _ped;
    private readonly List<RaycastResult> _results = new();

    void Awake()
    {
        _raycaster = canvas.GetComponent<GraphicRaycaster>();
        _ped = new PointerEventData(EventSystem.current);
    }

    void Update()
    {
        if (EventSystem.current == null || _raycaster == null) return;

        // mouse (editor) hoặc touch đầu tiên (mobile)
        Vector2 pos = Input.touchCount > 0 ? Input.GetTouch(0).position : (Vector2)Input.mousePosition;

        if (Input.touchCount > 0 && Input.GetTouch(0).phase != TouchPhase.Began) return;
        if (Input.touchCount == 0 && !Input.GetMouseButtonDown(0)) return;

        _results.Clear();
        _ped.position = pos;
        _raycaster.Raycast(_ped, _results);

        if (debugText != null)
        {
            debugText.text = _results.Count == 0 ? "UI Hit: NONE" : $"UI Hit: {_results[0].gameObject.name}";
        }
        else
        {
            Debug.Log(_results.Count == 0 ? "UI Hit: NONE" : $"UI Hit: {_results[0].gameObject.name}");
        }
    }
}