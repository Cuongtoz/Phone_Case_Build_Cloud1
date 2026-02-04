using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;


public class ModelController : MonoBehaviour
{
   
   public enum ANIMATION
    {
        IDLE = 0,
        MOVE = 1,
        WAVE = 2,
        SHOW_2_HAND = 3,
        INSPECT_PHONE = 4,
        CONFUSE = 5,
        SAD_WALK = 6,
        SAD_IDLE = 7,
        WAITING = 8,
        JUMP_JOY = 9,
    }

    [Header("References")]
    [SerializeField] private Animator _animator;
    [SerializeField] private AudioSource _audio;
    [SerializeField] private Transform[] _phoneSlot;
    MoveMode _moveMode = MoveMode.Normal;
    //[SerializeField] private PhoneStrap _phoneStrap;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 1.6f;
    [SerializeField] private float rotateSpeed = 10f;
    [SerializeField] private float stopDistance = 0.02f;

    [Header("Face")]
    [SerializeField] private int faceLayerIndex = 1;
    [SerializeField] private float faceFade = 0.1f;

    [Header("Hold / IK")]
    [SerializeField] private string holdWeightParam = "HoldWeight";
    [SerializeField] bool isMale = false;
    
    [Header("Auto Wave")]
    [SerializeField] private bool autoWave = true;
    [SerializeField] private float waveInterval = 5f;
    [SerializeField] private float firstWaveRandomOffset = 0.6f;
    [SerializeField] private bool waveOnlyWhenIdle = true; 
    
    [SerializeField] private float skipVipAnimTime = 1.0f; 

    [Header("Move Out With Win")]
    [SerializeField] private string winTrigger = "Win";
    [SerializeField] private float winAnimTime = 1.0f;

    
    Coroutine _waveRoutine;
    bool _waveActive;
    
    private bool _useSadWalkForMove = false;
    private Coroutine _skipVipRoutine;

    public bool IsMale => isMale;
    
    //================== Private state =================
    private PhoneCase _attachedPhone;
    private readonly Queue<Transform> _queueTarget = new Queue<Transform>();
    private Action _pathCallback;
    private bool _isMoving;
    private bool _isMoveOut;

    private const string P_IsMoving    = "IsMoving";
    private const string P_Is2Hand     = "Is2Hand";
    private const string P_IsSadMoving = "IsSadMoving";
    private const string P_IsSadIdle = "IsSadIdle";
    private const string T_Wave        = "Wave";
    private const string T_Inspect     = "Inspect";
    private const string T_Confuse     = "Confuse";
    private const string T_Saddle      = "SadIdle";
    private const string T_Jump      = "Jump_Joy";

    private void Awake()
    {
        if (_animator == null) _animator = GetComponent<Animator>();
        PlayAnimation(ANIMATION.IDLE);
    }

    public void EnableModel(bool isEnable) => gameObject.SetActive(isEnable);

    public void DeSpawn() => gameObject.SetActive(false);

    private void Start()
    {
    }

    public void PlayAnimation(ANIMATION a)
    {
        switch (a)
        {
            case ANIMATION.IDLE:
                SetMoving(false);
                SetSadMoving(false);
                SetTwoHand(false);
                SetSadIdle(false);
                break;

            case ANIMATION.MOVE:
                SetSadMoving(false);
                SetMoving(true);
                break;

            case ANIMATION.WAVE:
                Trigger(T_Wave);
                break;

            case ANIMATION.SHOW_2_HAND:
                SetTwoHand(true); 
                break;

            case ANIMATION.INSPECT_PHONE:
                Trigger(T_Inspect);
                break;

            case ANIMATION.CONFUSE:
                Trigger(T_Confuse);
                break;

            case ANIMATION.SAD_WALK:
                SetMoving(false);
                SetSadIdle(false);
                SetSadMoving(true);
                break;

            case ANIMATION.SAD_IDLE:
                SetMoving(false);
                SetSadMoving(false);
                SetSadIdle(true);
                break;
            
            case ANIMATION.JUMP_JOY:
                Trigger(T_Jump);
                break;
        }
    }

    public void PlaySkipVipAnimation() => Trigger(T_Saddle);

    public void PlayExpression(string stateName)
    {
        if (_animator == null) return;
        _animator.CrossFadeInFixedTime(stateName, faceFade, faceLayerIndex, 0f);
    }

    public void AttachPhone(PhoneCase phone, int slotIndex = 0)
    {
        _attachedPhone = phone;
        if (phone == null || _phoneSlot == null || _phoneSlot.Length == 0) return;

        var slot = _phoneSlot[Mathf.Clamp(slotIndex, 0, _phoneSlot.Length - 1)];
        phone.gameObject.SetActive(true);
        phone.transform.SetParent(slot, false);
        phone.transform.localPosition = Vector3.zero;
        phone.transform.localRotation = Quaternion.identity;
        phone.transform.localScale    = Vector3.one;
        phone.PhoneStrapSlot.gameObject.SetActive(false);
        //StartCoroutine(SetHoldWeight(1f, 0.2f));
    }

    public void MoveCharacter(Transform target, Action callback = null)
    {
        if (target == null || _isMoving) return;
        StartCoroutine(CoMoveTo(target.position, callback));
    }
    
    public void FollowPath(Transform[] destination, Action onDone, MoveMode mode)
    {
        _moveMode = mode;
        FollowPath(destination, onDone);
    }

    public void FollowPath(Transform[] destination, Action onDone)
    {
        _queueTarget.Clear();
        if (destination != null)
            foreach (var t in destination)
                if (t) _queueTarget.Enqueue(t);

        _pathCallback = onDone;
        _isMoveOut = false;
        CheckPath();
    }


    public void MoveOut(Transform[] destination)
    {
        FollowPath(destination, () =>
        {
            _isMoveOut = true;
            DeSpawn();
        });
    }

    private void CheckPath()
    {
        if (_isMoving) return;

        if (_queueTarget.Count == 0)
        {
            _pathCallback?.Invoke();
            return;
        }

        var next = _queueTarget.Dequeue();
        MoveCharacter(next, CheckPath);
    }

    private IEnumerator CoMoveTo(Vector3 targetPos, Action onDone)
    {
        _isMoving = true;

        if (_moveMode == MoveMode.Sad)
        {
            SetMoving(false);
            SetSadMoving(true);
            SetSadIdle(false);
        }
        else
        {
            SetSadMoving(false);
            SetMoving(true);
        }

        while (true)
        {
            Vector3 dir = targetPos - transform.position;
            var flat = new Vector3(dir.x, 0f, dir.z);

            if (flat.sqrMagnitude > 0.0001f)
            {
                var look = Quaternion.LookRotation(flat);
                transform.rotation = Quaternion.Slerp(transform.rotation, look, rotateSpeed * Time.deltaTime);
            }

            float step = moveSpeed * Time.deltaTime;
            transform.position = Vector3.MoveTowards(transform.position, targetPos, step);

            if (Vector3.Distance(transform.position, targetPos) <= stopDistance) break;
            yield return null;
        }

        SetMoving(false);
        SetSadMoving(_moveMode == MoveMode.Sad);

        _isMoving = false;
        onDone?.Invoke();
    }

    private void SetMoving(bool on)     => _animator.SetBool(P_IsMoving, on);
    private void SetTwoHand(bool on)    => _animator.SetBool(P_Is2Hand, on);
    private void SetSadMoving(bool on)  => _animator.SetBool(P_IsSadMoving, on);
    public void SetSadIdle(bool on)
    {
        StopAutoWave();        
        SetTwoHand(false);

        _isMoveOut = false;
        _isMoving  = false;

        SetMoving(false);      

        _animator.SetBool(T_Saddle, on);
    }


    private void Trigger(string name)
    {
        _animator.ResetTrigger(T_Wave);
        _animator.ResetTrigger(T_Inspect);
        _animator.ResetTrigger(T_Confuse);
        _animator.ResetTrigger(T_Saddle);
        _animator.SetTrigger(name);
    }
    
    public void SkipVipAndLeave(Transform[] moveOutPath, Action onDone)
    {
        if (_skipVipRoutine != null) StopCoroutine(_skipVipRoutine);
        _skipVipRoutine = StartCoroutine(CoSkipVipAndLeave(moveOutPath, onDone));
    }

    private IEnumerator CoSkipVipAndLeave(Transform[] moveOutPath, Action onDone)
    {
        PlaySkipVipAnimation();

        yield return new WaitForSeconds(skipVipAnimTime);

        _moveMode = MoveMode.Sad;
        PlayAnimation(ANIMATION.SAD_WALK);

        FollowPath(moveOutPath, () =>
        {
            _moveMode = MoveMode.Normal;
            _isMoveOut = true;
            DeSpawn();
            onDone?.Invoke();
        });

        _skipVipRoutine = null;
    }

    
    public void StartAutoWave()
    {
        if (!autoWave) return;
        _waveActive = true;
        if (_waveRoutine != null) StopCoroutine(_waveRoutine);
        _waveRoutine = StartCoroutine(CoAutoWave());
    }

    public void StopAutoWave()
    {
        _waveActive = false;

        if (_waveRoutine != null)
        {
            StopCoroutine(_waveRoutine);
            _waveRoutine = null;
        }
    }

    private IEnumerator CoAutoWave()
    {
        // random nhẹ lần đầu để nhiều người không vẫy cùng lúc
        if (firstWaveRandomOffset > 0f)
            yield return new WaitForSeconds(UnityEngine.Random.Range(0f, firstWaveRandomOffset));

        while (_waveActive)
        {
            yield return new WaitForSeconds(waveInterval);

            if (!_waveActive) yield break;
            if (!isActiveAndEnabled) continue;

            if (_isMoving) continue;
            PlayAnimation(ANIMATION.WAVE);
        }
    }
    
    public void MoveOutWithWin(Transform[] destination, ANIMATION animation, float delayBeforeMove = 0f)
    {
        if (destination == null || destination.Length == 0) return;
        Debug.Log("move out");   
        StartCoroutine(CoMoveOutWithWin(destination, animation, delayBeforeMove));
    }

    private IEnumerator CoMoveOutWithWin(Transform[] destination, ANIMATION animation, float delayBeforeMove)
    {
        StopAutoWave();

        PlayAnimation(animation);
        
        if (delayBeforeMove > 0f)
            yield return new WaitForSeconds(delayBeforeMove);
        /*if (winAnimTime > 0f)
            yield return new WaitForSeconds(winAnimTime);*/
        
        MoveOut(destination);
    }


}
public enum MoveMode
{
    Normal,
    Sad
}