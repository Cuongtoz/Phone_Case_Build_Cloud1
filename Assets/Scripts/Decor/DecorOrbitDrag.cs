using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.EventSystems;

public class DecorOrbitDrag : MonoBehaviour
{
    [SerializeField] Camera targetCam;              
    [Header("Rotate")]
    [SerializeField] float pxToDeg = 0.25f;         
    [SerializeField] bool clampYaw = true;
    [SerializeField] float yawMin = 20f;          
    [SerializeField] float yawMax =  60f;

    [Header("Smooth/Feel")]
    [SerializeField] float smoothTime = 0.08f;      
    [SerializeField] float inertia = 6f;            

    float basePitch, baseYaw, baseRoll;
    float yawTarget;                                
    float yawSmoothed;                              
    float smoothVel;                                
    float freeVel;                                  

    float lastX;
    int activeFinger = -1;                          

    void Awake()
    {
        if (!targetCam) targetCam = GetComponent<Camera>();
        if (!targetCam) targetCam = Camera.main;
    }

    void OnEnable()
    {
        var e = targetCam.transform.localEulerAngles;
        basePitch = e.x; baseYaw = e.y; baseRoll = e.z;
        yawTarget = yawSmoothed = 0f;
        smoothVel = freeVel = 0f;
        activeFinger = -1;
    }

    void Update()
    {
#if UNITY_EDITOR || UNITY_STANDALONE
        if (Input.GetMouseButtonDown(0)) { activeFinger = -2; lastX = Input.mousePosition.x; freeVel = 0f; }
        else if (Input.GetMouseButton(0) && activeFinger == -2)
        {
            float dx = Input.mousePosition.x - lastX; lastX = Input.mousePosition.x;
            float deg = dx * pxToDeg;
            yawTarget += deg;
            if (clampYaw) yawTarget = Mathf.Clamp(yawTarget, yawMin, yawMax);
            freeVel = deg / Mathf.Max(Time.deltaTime, 0.0001f); // lưu vận tốc để lướt
        }
        else if (Input.GetMouseButtonUp(0) && activeFinger == -2) activeFinger = -1;
#endif

        if (Input.touchCount > 0)
        {
            var t = Input.GetTouch(0);
            if (t.phase == TouchPhase.Began) { activeFinger = t.fingerId; lastX = t.position.x; freeVel = 0f; }
            else if ((t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary) && t.fingerId == activeFinger)
            {
                float dx = t.position.x - lastX; lastX = t.position.x;
                float deg = dx * pxToDeg;
                yawTarget += deg;
                if (clampYaw) yawTarget = Mathf.Clamp(yawTarget, yawMin, yawMax);
                freeVel = deg / Mathf.Max(Time.deltaTime, 0.0001f);
            }
            else if ((t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) && t.fingerId == activeFinger)
                activeFinger = -1;
        }

        // Lướt khi thả
        if (activeFinger == -1 && Mathf.Abs(freeVel) > 0.01f)
        {
            yawTarget += freeVel * Time.deltaTime;
            if (clampYaw)
            {
                yawTarget = Mathf.Clamp(yawTarget, yawMin, yawMax);
                if ((yawTarget <= yawMin && freeVel < 0f) || (yawTarget >= yawMax && freeVel > 0f)) freeVel = 0f;
            }
            freeVel = Mathf.Lerp(freeVel, 0f, Time.deltaTime * inertia);
        }

        // Làm mượt về target
        yawSmoothed = Mathf.SmoothDampAngle(yawSmoothed, yawTarget, ref smoothVel, smoothTime);
        targetCam.transform.localRotation = Quaternion.Euler(basePitch, baseYaw + yawSmoothed, baseRoll);
    }

    public Transform target;
    
    [Button]
    public void FocusObject()
    {
        FocusOn(target);
    }
    
    
    public void FocusOn(Transform target, bool ignoreClamp = false, float extraYawOffset = 0f)
    {
        if (!target || !targetCam) return;

        Vector3 dir = target.position - targetCam.transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) return;

        float worldYawToTarget = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;

        float desiredYawOffset = Mathf.DeltaAngle(baseYaw, worldYawToTarget) + extraYawOffset;

        if (!ignoreClamp && clampYaw)
            desiredYawOffset = Mathf.Clamp(desiredYawOffset, yawMin, yawMax);

        yawTarget = desiredYawOffset;
        freeVel = 0f;
    }
}
