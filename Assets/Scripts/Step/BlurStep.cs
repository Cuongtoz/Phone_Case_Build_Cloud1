using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Random = UnityEngine.Random;

public class BlurStep : StepBase
{
    // =========================================================
    // REFS
    // =========================================================
    [Header("Refs")]
    [SerializeField] private Camera worldCam;
    [SerializeField] private Camera paintCam;
    [SerializeField] private MeshCollider caseCollider;
    [SerializeField] private Transform brushVisual;
    
    [Header("Tool Root / FX / Tutorial")]
    [SerializeField] private Transform tool;              // root của dryer đang được cầm
    [SerializeField] private Animator toolAnimator;
    [SerializeField] private ParticleSystem toolPar;
    [SerializeField] private ParticleSystem toolPar2;
    [SerializeField] private Animator tutorial;

    // =========================================================
    // TOOL CONFIG (SO)
    // =========================================================
    [Header("Tool Config")]
    [SerializeField] private BlurToolData[] toolConfigs;
    [SerializeField] private Transform toolParent;

    private const string PREF_KEY_TOOL = "BLUR_TOOL_INDEX";

    private BlurTool _toolInstance;
    private int _currentToolIndex = -1;

    // =========================================================
    // BRUSH / BLUR CONFIG
    // =========================================================
    [Header("Blur Brush Settings")]
    [SerializeField] private bool blurOnDrag = true;
    [SerializeField] private float blurRadiusPx = 20f;
    [SerializeField] private float blurStrength = 0.9f;
    [SerializeField] private float spacingFactor = 0.6f;
    [SerializeField] private int maxStampsPerSecond = 90;

    [Header("Off-Case Follow")]
    [SerializeField] private bool followOffCase = true;
    [SerializeField] private bool hideWhenOffCase = false;
    [SerializeField] private float offCaseDepthDefault = 0.4f;
    [SerializeField] private float toolSurfaceOffset = 0.004f;
    [SerializeField] private float followPosSpeed = 18f;
    [SerializeField] private float followRotSpeed = 18f;

    private float _lastHitDistance = -1f;
    private Vector3 _lastHitNormal = Vector3.up;
    private Vector3 _lastHitPoint;

    [Header("Bleed Controls (Big)")]
    [Range(0f, 2.0f)] public float bleedScale = 0.8f;
    [Range(0f, 256f)] public float bleedExtraPx = 12f;
    [Range(0f, 1f)] public float bleedStrength = 0.7f;
    [Range(0.5f, 6f)] public float bleedExtentScale = 3.0f;
    [Range(0.0005f, 0.05f)] public float edgeSoftUV = 0.012f;

    [Header("UV Adjust")]
    [SerializeField] private bool flipU = false, flipV = false, swapUV = false;
    [SerializeField] private bool clampUVToRT = true;

    // =========================================================
    // INPUT
    // =========================================================
    [Header("Input")]
    [SerializeField] private bool ignoreWhenPointerOverUI = true;

    // ĐẦU NOZZLE DÙNG ĐỂ SẤY CASE
    [Header("Nozzle Ray (đầu máy sấy)")]
    [SerializeField] private bool useChildRay = true;
    [SerializeField] private Transform childRayOrigin;   // gán đầu nozzle của dryer
    [SerializeField] private float childRayDistance = 2f;

    // =========================================================
    // DRAG PLANE (tay cầm)
    // =========================================================
    [Header("Drag Plane (tay cầm)")]
    [SerializeField] private bool lockAxis = true;
    [SerializeField] private Transform dragSpace;
    [SerializeField] private float axisPosition = 7.3f;

    private Vector3 DragUp => dragSpace ? dragSpace.up : Vector3.up;
    private Vector3 DragPlanePoint => (dragSpace ? dragSpace.position : Vector3.zero) + DragUp * axisPosition;

    private Vector3 ProjectToDragPlane(Vector3 p)
    {
        Vector3 n = DragUp;
        Vector3 p0 = DragPlanePoint;
        return p - n * Vector3.Dot(p - p0, n);
    }

    // =========================================================
    // UI + AUTO COMPLETE
    // =========================================================
    [Header("UI")]
    [SerializeField] private Image progressBar;

    [Header("Auto Complete")]
    [SerializeField] private bool autoCompleteAtFull = true;
    [SerializeField] private bool autoSweepAtFull = true;
    [SerializeField, Tooltip("Mỗi lần đóng dấu sẽ tăng bấy nhiêu")]
    private float progressPerStamp = 0.01f;
    [SerializeField] private float completeDelay = 0.15f;

    [Header("Auto Sweep Tuning")]
    [SerializeField, Tooltip("Lưới quét NxN (tổng ~N*N dấu)")]
    private int finishGrid = 18;
    [SerializeField, Tooltip("Nhân bán kính cho lượt quét cuối")]
    private float finishExtraRadiusMul = 1.25f;
    [SerializeField, Tooltip("Độ mạnh blur của lượt quét cuối")]
    private float finishStrength = 0.6f;
    [SerializeField, Tooltip("Thời gian thực thi sweep (chia theo frame)")]
    private float finishSweepDuration = 0.5f;

    // =========================================================
    // RUNTIME STATE
    // =========================================================
    [Header("Runtime")]
    [SerializeField] private Shader blurStampShader;

    private BlurBrushStamp _blur;

    private bool _dragging;
    private int _activeFinger = -1;
    private Vector2 _lastUV;
    private bool _hasLastUV;
    private float _stampCooldown;

    private bool _finishing = false;
    private bool _completed = false;

    private Tweener _tween;

    private bool _spraySoundOn = false;

    // =========================================================
    // SETUP
    // =========================================================
    public override void SetUp(PhoneCase phoneCase)
    {
        if (phoneCase != null)
        {
            paintCam.targetTexture = phoneCase._paintRT;
            caseCollider = phoneCase.CaseCollider;
        }

        if (progressBar) progressBar.fillAmount = 0f;

        int idx = GetSavedToolIndex();
        SpawnTool(idx);

        if (_toolInstance != null)
        {
            _toolInstance.Show(true);
            _toolInstance.SetIdle();
        }
        
        UserTracking.LevelAction(LevelAction.dry_start);
        if (tool != null) tool.gameObject.SetActive(true);
        CustomerOrderManager.instance.ShowRewardDryer();
    }

    private void Awake()
    {
        // Tutorial
        if (PlayerPrefs.GetInt("Tutorial", 0) == 0)
        {
            if (tutorial) tutorial.gameObject.SetActive(true);
            UserTracking.TutorialAction(ActionTut.dry_start);
        }
        else if (tutorial)
        {
            tutorial.gameObject.SetActive(false);
        }

        // Khởi tạo brush blur
        _blur = new BlurBrushStamp(blurStampShader);
        _blur.bleedScale = bleedScale;
        _blur.bleedExtraPx = bleedExtraPx;
        _blur.bleedStrength = bleedStrength;
        _blur.bleedExtentScale = bleedExtentScale;
        _blur.edgeSoftUV = edgeSoftUV;
    }

    private void OnEnable()
    {
        _dragging = false;
        _activeFinger = -1;
        _hasLastUV = false;
        _stampCooldown = 0f;
        _finishing = false;
        _completed = false;

        if (progressBar) progressBar.fillAmount = 0f;
        _tween?.Kill(false);

        if (_btnDone != null) _btnDone.gameObject.SetActive(true);

        // Spawn tool hiện tại
        
    }

    public override void CompleteStep()
    {
        UserTracking.TutorialAction(ActionTut.dry_end);
        UserTracking.LevelAction(LevelAction.dry_end);
        CustomerOrderManager.instance.HideReward();

        if (_toolInstance != null)
        {
            _toolInstance.StopStroke();
        }

        StopSpraySound();
        gameObject.SetActive(false);
    }

    public override void AfterAdStep()
    {
        UserTracking.LevelAction(LevelAction.dry_end_ads);
    }

    private int GetSavedToolIndex()
    {
        string idxStr = UserGameData.GetSelected(ToolCategory.Dryer);
        if (toolConfigs == null || toolConfigs.Length == 0) return 0;

        int idx = 0;
        int.TryParse(idxStr, out idx);
        return Mathf.Clamp(idx, 0, toolConfigs.Length - 1);
    }

    // =========================================================
    // TOOL SPAWN
    // =========================================================
    public void SpawnTool(int index)
    {
        if (toolConfigs == null || toolConfigs.Length == 0)
            return;

        index = Mathf.Clamp(index, 0, toolConfigs.Length - 1);

        if (_currentToolIndex == index && _toolInstance != null)
            return;

        if (_toolInstance != null)
        {
            Destroy(_toolInstance.gameObject);
            _toolInstance = null;
        }

        var cfg = toolConfigs[index];
        if (cfg == null || cfg.toolPrefab == null)
            return;

        Transform parent = toolParent ? toolParent : transform;
        var go = Instantiate(cfg.toolPrefab, parent);
        _toolInstance = go.GetComponent<BlurTool>();

        if (_toolInstance == null)
        {
            Debug.LogError("Tool prefab chưa gắn BlurTool script!");
            //tool = go.transform;
        }
        else
        {
            _toolInstance.Setup(cfg);
            _toolInstance.Show(true);
            //tool = _toolInstance.transform;
        }

        // Nếu chưa có nozzle, tạm dùng chính tool làm ray origin
        if (childRayOrigin == null && tool != null)
        {
            childRayOrigin = _toolInstance.GetComponent<BlurTool>().ParMain.transform;
        }

        _currentToolIndex = index;
        PlayerPrefs.SetInt(PREF_KEY_TOOL, _currentToolIndex);
    }

    // dùng khi claim reward chọn tool khác
    public void SpawnToolReward(int index)
    {
        if (toolConfigs == null || toolConfigs.Length == 0)
            return;

        index = Mathf.Clamp(index, 0, toolConfigs.Length - 1);

        if (_toolInstance != null)
        {
            Destroy(_toolInstance.gameObject);
            _toolInstance = null;
        }

        var cfg = toolConfigs[index];
        if (cfg == null || cfg.toolPrefab == null)
            return;

        Transform parent = toolParent ? toolParent : transform;
        var go = Instantiate(cfg.toolPrefab, parent);
        _toolInstance = go.GetComponent<BlurTool>();

        if (_toolInstance == null)
        {
            Debug.LogError("Tool prefab chưa gắn BlurTool script!");
            //tool = go.transform;
        }
        else
        {
            _toolInstance.Setup(cfg);
            _toolInstance.Show(true);
            //tool = _toolInstance.transform;
        }

        if (childRayOrigin == null && tool != null)
        {
            childRayOrigin = _toolInstance.ParMain.transform;
        }

        _currentToolIndex = index;
        PlayerPrefs.SetInt(PREF_KEY_TOOL, _currentToolIndex);
    }

    // =========================================================
    // UPDATE LOOP
    // =========================================================
    private void Update()
    {
        if (_completed || _finishing) return;
        if (worldCam == null || paintCam == null || caseCollider == null || tool == null) return;

        bool hasPointer;
        Vector3 pointer;
        HandlePointer(out hasPointer, out pointer);

        if (!hasPointer)
        {
            if (_toolInstance != null)
                _toolInstance.StopStroke();

            StopSpraySound();

            if (brushVisual) brushVisual.gameObject.SetActive(false);
            _hasLastUV = false;
            return;
        }

        // 1) Dùng pointer để kéo tay cầm trên một drag-plane cố định
        var pointerRay = worldCam.ScreenPointToRay(pointer);
        UpdateToolDrag(pointerRay);

        // 2) Dùng ray từ ĐẦU NOZZLE (childRayOrigin) để sấy CASE
        DoNozzleRayAndBlur();
    }

    // =========================================================
    // DRAG (tay cầm)
    // =========================================================
    private void UpdateToolDrag(Ray pointerRay)
    {
        Plane plane;

        if (lockAxis)
        {
            plane = new Plane(DragUp, DragPlanePoint);
        }
        else
        {
            // nếu không lockAxis, cho tool bay theo last normal
            var n = (_lastHitNormal == Vector3.zero) ? Vector3.up : _lastHitNormal;
            var p0 = (_lastHitPoint == Vector3.zero) ? tool.position : _lastHitPoint;
            plane = new Plane(n, p0);
        }

        if (plane.Raycast(pointerRay, out float dist))
        {
            Vector3 p = pointerRay.GetPoint(dist);
            Vector3 target = lockAxis ? ProjectToDragPlane(p) : p;

            float kp = 1f - Mathf.Exp(-followPosSpeed * Time.deltaTime);
            tool.position = Vector3.Lerp(tool.position, target, kp);
        }
    }

    // =========================================================
    // NOZZLE RAY + BLUR (đầu máy sấy)
    // =========================================================
    private void DoNozzleRayAndBlur()
    {
        if (!childRayOrigin) childRayOrigin = _toolInstance.ParMain.transform;

        // Ray từ đầu nozzle ra phía trước
        Ray ray = new Ray(childRayOrigin.position, childRayOrigin.forward);

        if (caseCollider.Raycast(ray, out var hit, useChildRay ? childRayDistance : 1000f))
        {
            _lastHitNormal = hit.normal;
            _lastHitPoint = hit.point;
            _lastHitDistance = hit.distance;

            var uv = AdjustUV(hit.textureCoord);

            PlaceBrushVisual(hit.point, hit.normal);

            if (blurOnDrag)
            {
                StampAlongPath(uv);
                StartSpraySound();
            }
        }
        else
        {
            _hasLastUV = false;

            if (followOffCase)
            {
                float d = (_lastHitDistance > 0f)
                    ? _lastHitDistance
                    : (useChildRay ? childRayDistance : offCaseDepthDefault);

                Vector3 pos = ray.origin + ray.direction * d;
                Vector3 nrm = (_lastHitDistance > 0f) ? _lastHitNormal : (-worldCam.transform.forward);

                PlaceBrushVisual(pos, nrm);
            }

            if (hideWhenOffCase)
            {
                if (brushVisual) brushVisual.gameObject.SetActive(false);
            }

            StopSpraySound();
        }
    }

    private void PlaceBrushVisual(Vector3 pos, Vector3 normal)
    {
        if (!brushVisual) return;

        if (!brushVisual.gameObject.activeSelf)
            brushVisual.gameObject.SetActive(true);

        brushVisual.position = pos + normal * toolSurfaceOffset;

        Quaternion targetRot = Quaternion.LookRotation(normal, DragUp);
        float kr = 1f - Mathf.Exp(-followRotSpeed * Time.deltaTime);
        brushVisual.rotation = Quaternion.Slerp(brushVisual.rotation, targetRot, kr);
    }

    // =========================================================
    // BLUR STAMP
    // =========================================================
    private void StampAlongPath(Vector2 currentUV)
    {
        var rt = paintCam.targetTexture;
        if (rt == null) return;

        float radiusUV = blurRadiusPx / Mathf.Max(rt.width, rt.height);

        _stampCooldown -= Time.deltaTime;
        float minInterval = 1f / Mathf.Max(1, maxStampsPerSecond);

        if (_stampCooldown > 0f) return;

        if (_hasLastUV)
        {
            float spacing = Mathf.Max(0.0001f, spacingFactor * radiusUV);
            float dist = Vector2.Distance(_lastUV, currentUV);
            int steps = Mathf.FloorToInt(dist / spacing);

            if (steps <= 0)
            {
                _blur.Stamp(rt, currentUV, blurRadiusPx, blurStrength);
                OnProgress();
            }
            else
            {
                Vector2 dir = (currentUV - _lastUV) / (steps + 1);
                Vector2 uv = _lastUV;
                for (int i = 0; i <= steps; i++)
                {
                    uv += dir;
                    _blur.Stamp(rt, uv, blurRadiusPx, blurStrength);
                    OnProgress();
                    if (_finishing || _completed) return;
                }
            }
        }
        else
        {
            _blur.Stamp(rt, currentUV, blurRadiusPx, blurStrength);
            OnProgress();
        }

        _lastUV = currentUV;
        _hasLastUV = true;
        _stampCooldown = minInterval;
    }

    // =========================================================
    // INPUT
    // =========================================================
    private void HandlePointer(out bool hasPointer, out Vector3 pointer)
    {
#if UNITY_EDITOR || UNITY_STANDALONE
        if (Input.GetMouseButtonDown(0))
        {
            if (tutorial) tutorial.gameObject.SetActive(false);

            if (ignoreWhenPointerOverUI && IsPointerOverUIStandalone())
            {
                hasPointer = false;
                pointer = default;
                return;
            }

            if (_toolInstance != null)
            {
                _toolInstance.StartStroke();
            }

            _dragging = true;
            _activeFinger = -1;
            _hasLastUV = false;
        }

        if (Input.GetMouseButtonUp(0))
        {
            _dragging = false;
            _hasLastUV = false;
        }

        hasPointer = _dragging || Input.GetMouseButton(0);
        pointer = Input.mousePosition;
#else
        hasPointer = false;
        pointer = default;

        if (!_dragging)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i);
                if (t.phase != TouchPhase.Began) continue;

                if (ignoreWhenPointerOverUI && IsTouchOverUI(t)) continue;

    

                if (_toolInstance != null)
                {
                    _toolInstance.StartStroke();
                }

                _dragging = true;
                _activeFinger = t.fingerId;
                _hasLastUV = false;
                hasPointer = true;
                pointer = t.position;
                break;
            }
        }
        else
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i);
                if (t.fingerId != _activeFinger) continue;

                if (tutorial) tutorial.gameObject.SetActive(false);

                pointer = t.position;
                hasPointer = (t.phase != TouchPhase.Ended && t.phase != TouchPhase.Canceled);

                if (t.phase == TouchPhase.Canceled || t.phase == TouchPhase.Ended)
                {
       
                }

                if (!hasPointer)
                {
                    _dragging = false;
                    _hasLastUV = false;
                }

                return;
            }

            _dragging = false;
            _hasLastUV = false;
            hasPointer = false;
        }
#endif
    }

    private static bool IsPointerOverUIStandalone()
    {
        return EventSystem.current && EventSystem.current.IsPointerOverGameObject();
    }

    private static bool IsTouchOverUI(Touch t)
    {
        return EventSystem.current && EventSystem.current.IsPointerOverGameObject(t.fingerId);
    }

    // =========================================================
    // UV / HELPERS
    // =========================================================
    private Vector2 AdjustUV(Vector2 uv)
    {
        if (swapUV)
        {
            float t = uv.x;
            uv.x = uv.y;
            uv.y = t;
        }

        if (flipU) uv.x = 1f - uv.x;
        if (flipV) uv.y = 1f - uv.y;

        if (clampUVToRT)
        {
            uv.x = Mathf.Clamp01(uv.x);
            uv.y = Mathf.Clamp01(uv.y);
        }

        return uv;
    }

    // =========================================================
    // PROGRESS + AUTO FINISH
    // =========================================================
    private void OnProgress(float delta = -1f)
    {
        if (_finishing || _completed) return;

        float step = (delta > 0f) ? delta : progressPerStamp;
        float target = Mathf.Clamp01(progressBar.fillAmount + step);

        _tween?.Kill(false);
        _tween = DOTween.To(() => progressBar.fillAmount,
                            v => progressBar.fillAmount = v,
                            target, 0.1f)
                        .SetEase(Ease.OutCubic);

        if (autoCompleteAtFull && target >= 1f && !_finishing)
        {
            StartCoroutine(AutoFinishAndComplete());
        }
    }

    private void StartSpraySound()
    {
        if (_spraySoundOn) return;
        var am = AudioManager.Instance;
        if (am != null)
        {
            am.PlayDrier();
            _spraySoundOn = true;
        }
    }

    private void StopSpraySound()
    {
        if (!_spraySoundOn) return;
        var am = AudioManager.Instance;
        if (am != null) am.StopDrier();
        _spraySoundOn = false;
    }

    private IEnumerator AutoFinishAndComplete()
    {
        _finishing = true;

        _dragging = false;
        _hasLastUV = false;

        if (toolPar) toolPar.Stop();
        if (toolPar2) toolPar2.Stop();
        StopSpraySound();
        if (tutorial) tutorial.gameObject.SetActive(false);

        _tween?.Kill(false);
        _tween = DOTween.To(() => progressBar.fillAmount,
                            v => progressBar.fillAmount = v,
                            1f, 0.15f)
                        .SetEase(Ease.OutCubic);

        if (autoSweepAtFull && paintCam && paintCam.targetTexture)
        {
            var rt = paintCam.targetTexture;
            int N = Mathf.Max(4, finishGrid);
            int total = N * N;

            float t0 = Time.time;
            float deadline = t0 + Mathf.Max(0.05f, finishSweepDuration);
            int i = 0;

            while (i < total)
            {
                int chunk = Mathf.Clamp(Mathf.CeilToInt(total / (finishSweepDuration * 60f)), 1, 512);
                int end = Mathf.Min(i + chunk, total);

                for (; i < end; i++)
                {
                    int x = i % N;
                    int y = i / N;

                    float jx = (Random.value - 0.5f) / N;
                    float jy = (Random.value - 0.5f) / N;
                    Vector2 uv = new Vector2((x + 0.5f) / N + jx, (y + 0.5f) / N + jy);

                    _blur.Stamp(rt, uv, blurRadiusPx * finishExtraRadiusMul, finishStrength);
                }

                if (Time.time < deadline)
                    yield return null;
                else
                    yield return null;
            }
        }

        if (_btnDone != null)
            _btnDone.gameObject.SetActive(false);

        yield return new WaitForSeconds(completeDelay);
        _toolInstance.gameObject.SetActive(false);
        StepFlow.instance.Next();
        _completed = true;
    }
}
