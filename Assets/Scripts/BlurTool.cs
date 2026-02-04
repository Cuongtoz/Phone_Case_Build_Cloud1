using System;
using UnityEngine;

public class BlurTool : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private Animator animator;
    [SerializeField] private ParticleSystem parMain;
    [SerializeField] private ParticleSystem parSecondary;

    BlurToolData _data;
    bool _isRunning;

    public ParticleSystem ParMain { get { return this.parMain; } }
    
    public Transform Root => transform;

    private void Awake()
    {
        animator = GetComponent<Animator>();
    }

    public void Setup(BlurToolData data)
    {
        _data = data;

        SetIdle();
    }

    public void SetIdle()
    {
        _isRunning = false;

        if (animator && !string.IsNullOrEmpty(_data.idleState))
        {
            animator.speed = 0f;
            animator.Play(_data.idleState, 0, 0f);
        }

        if (parMain) parMain.Stop();
        if (parSecondary) parSecondary.Stop();

    }

    public void StartStroke()
    {
        if (_isRunning) return;
        _isRunning = true;

        if (animator && !string.IsNullOrEmpty(_data.runState))
        {
            animator.speed = 1f;
            animator.Play(_data.runState);
        }

        if (parMain) parMain.Play();
        if (parSecondary) parSecondary.Play();

        StartSpraySound();
    }

    public void StopStroke()
    {
        if (!_isRunning) return;
        _isRunning = false;

        if (animator)
        {
            animator.speed = 0f;   // hoặc quay về idle tuỳ bạn
        }

        if (parMain) parMain.Stop();
        if (parSecondary) parSecondary.Stop();
        
        StopSpraySound();
    }
    
    private bool _spraySoundOn = false;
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

    public void Show(bool show)
    {
        gameObject.SetActive(show);
    }
}
