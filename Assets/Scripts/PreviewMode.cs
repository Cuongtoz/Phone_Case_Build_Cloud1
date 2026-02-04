using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class PreviewMode : SingletonMono<PreviewMode>
{
    [SerializeField] private GameObject content;
    [SerializeField] private Button _btnPreview;
    [SerializeField] private Button _btnBack;
    [SerializeField] private Transform scrollView;
    [SerializeField] List<IngameItem> items;
    [SerializeField] SpriteRenderer background;
    bool enablePreviewAd = false;
    private void Start()
    {
        foreach (var item in items)
        {
            item.button.onClick.RemoveAllListeners();
            item.button.onClick.AddListener(() =>
            {
                Debug.Log("click");
                item.ChangeSprite(background);
            });
        }
    }

    public void Preview()
    {
        if (enablePreviewAd)
        {
        }
        var currentStep = StepFlow.instance.CurrentStep.step;
        StepFlow.instance.CurrentStep.gameObject.SetActive(false);
        _btnPreview.gameObject.SetActive(false);

        DOVirtual.DelayedCall(0.5f, () =>
        {
            scrollView.gameObject.SetActive(true);
            _btnBack.gameObject.SetActive(true);
        });
        CameraController.instance.MoveCamera(CameraController.instance.MainCam.transform, CAMERA_POINT.PREVIEW_MODE);
        if(currentStep == STEP.Sticker3D || currentStep == STEP.PhoneStrap) return;
        StepFlow.instance.PhoneCase.SetUpPosition();

    }

    public void Back()
    {
        if (enablePreviewAd)
        {
        }
        var currentStep = StepFlow.instance.CurrentStep.step;
        _btnPreview.gameObject.SetActive(true);
        scrollView.gameObject.SetActive(false);
        _btnBack.gameObject.SetActive(false);
        StepFlow.instance.CurrentStep.gameObject.SetActive(true);
        CameraController.instance.RevertCamera();
        if(currentStep == STEP.Sticker3D || currentStep == STEP.PhoneStrap) return;
        StepFlow.instance.PhoneCase.SetUpPosition();

    }

    public void EnableContent(bool enable)
    {
        content.SetActive(enable);
    }
}
