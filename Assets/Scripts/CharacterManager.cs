using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

public class CharacterManager : MonoBehaviour
{
    [SerializeField] private Transform[] _characterPos;
    
    [SerializeField] private Transform[] _moveOutPath;
    
    [SerializeField] private Transform[] _moveInPath;
    
    [SerializeField] private Transform[] _moveInPath2;
    
    [SerializeField] private Transform[] _doorPos;
    
    [SerializeField] private ModelController[] _models;
    
    [SerializeField] private ModelController[] _modelsVip;
    
    [SerializeField] private ModelController _currentModel;
    
    [Header("Stand Slots (final formation)")]
    [SerializeField] private Transform vipStandSlot;
    [SerializeField] private Transform[] normalStandSlots;
    readonly List<ModelController> _vipGroup = new List<ModelController>();
    [SerializeField] private float skipLeaveInterval = 0.15f;
    private List<ModelController> _currentGroupModels = new List<ModelController>();

    
    [Header("VIP Group Config")]
    [SerializeField] private int minNormalFollowers = 2;
    [SerializeField] private int maxNormalFollowers = 3;
    [SerializeField] private float spawnInterval = 0.25f; 
    [SerializeField] private float snapToSlotTime = 0.25f;
    [SerializeField] private float vipMoveOutTime = 4.5f;
    
    public ModelController CurrentModel => _currentModel;

    public Transform lookAt;

    private int count = 0;
    private int _movingInCount = 0;

    private void Start()
    {
       
        if (!PlayerPrefs.HasKey("CharacterCount"))
            PlayerPrefs.SetInt("CharacterCount", count);
        
    }
    
    

    public void FirstSpawnCharacter()
    {
        if (PlayerPrefs.GetInt("CharacterCount", 0) >= 3)
        {
            var characterVip = _modelsVip[Random.Range(0, _modelsVip.Length)];
            _currentModel = Instantiate(characterVip, _characterPos[Random.Range(0, _characterPos.Length)].position, Quaternion.identity);
            _currentModel.transform.position = _characterPos[0].position;
            _currentModel.transform.rotation = Quaternion.Euler(new Vector3(0,180,0));
            _vipGroup.Add(_currentModel);
            return;
        }
        var character = _models[Random.Range(0, _models.Length)];
        _currentModel = Instantiate(character, _characterPos[Random.Range(0, _characterPos.Length)].position, Quaternion.identity);
        _currentModel.transform.position = _characterPos[0].position;
        _currentModel.transform.rotation = Quaternion.Euler(new Vector3(0, 180, 0));
        _currentModel.StartAutoWave();
    }
    
    public void SpawnCharacter()
    {
        _vipGroup.Clear();

        if (PlayerPrefs.GetInt("CharacterCount", 0) >= 3)
        {
            SpawnVipGroup();
            return;
        }

        var character = _models[Random.Range(0, _models.Length)];
        _currentModel = Instantiate(character, _characterPos[0].position, Quaternion.identity);
        _currentModel.transform.position = _moveInPath[0].position;
        OpenDoor();
        MoveIn();
    }


    
    public void NextCharacter(ModelController.ANIMATION animation)
    {
        // Update CharacterCount như cũ
        if (PlayerPrefs.GetInt("CharacterCount", 0) >= 3)
        {
            PlayerPrefs.SetInt("CharacterCount", 0);
            PlayerPrefs.Save();
        }

        var tmp = PlayerPrefs.GetInt("CharacterCount", 0) + 1;
        PlayerPrefs.SetInt("CharacterCount", tmp);
        PlayerPrefs.Save();

        // Nếu đang là VIP group => cho cả nhóm đi ra
        if (_vipGroup.Count > 0)
        {
            StartCoroutine(CoMoveOutVipGroupAndNext(ModelController.ANIMATION.JUMP_JOY));
            return;
        }

        // Turn bình thường
        if (_currentModel)
        {
            MoveOut(animation);
            DOVirtual.DelayedCall(4f, () =>
            {
                SpawnCharacter();
            });
        }
        else
        {
            SpawnCharacter();
        }

        
    }

    
    public void OpenDoor()
    {
        AudioManager.Instance.PlayDoorOpen();
        _doorPos[0].DOLocalRotateQuaternion(Quaternion.Euler(-90,90,0), 1f).SetEase(Ease.InOutSine);
        _doorPos[1].DOLocalRotateQuaternion(Quaternion.Euler(-90,-90,0), 1f).SetEase(Ease.InOutSine);
    }

    public void CloseDoor()
    {
        _doorPos[0].DOLocalRotateQuaternion(Quaternion.Euler(-90,0,0), 1f).SetEase(Ease.InOutSine);
        _doorPos[1].DOLocalRotateQuaternion(Quaternion.Euler(-90,0,0), 1f).SetEase(Ease.InOutSine);
    }

    public void MoveIn()
    {
        MoveMode moveMode = IsCurrentTurnFixPhone() ? MoveMode.Sad : MoveMode.Normal;

        _currentModel.FollowPath(_moveInPath, () =>
        {
            CloseDoor();
            _currentModel.transform.rotation = Quaternion.Euler(0, 180, 0);

            if (moveMode == MoveMode.Sad)
            {
                _currentModel.PlayAnimation(ModelController.ANIMATION.SAD_IDLE);   
            }
            else
            {
                _currentModel.StartAutoWave(); 
            }

            SingletonMono<GameUI>.instance.Show(UIScreen.Home);
        }, moveMode);
    }

    
    public void MoveOut(ModelController.ANIMATION animation)
    {
        //_currentModel?.MoveOut(_moveOutPath);
        _currentModel.MoveOutWithWin(_moveOutPath, animation, 4.5f);
        _currentModel = null;   
    }

    public void ShowCurrentModel()
    {
        _currentModel?.gameObject.SetActive(true);
    }
    
    public void HideCurrentModel()
    {
        _currentModel?.gameObject.SetActive(false);
    }
    
    public void SpawnVipGroup()
    {
        _vipGroup.Clear();
        OpenDoor();
        var vipPrefab = _modelsVip[Random.Range(0, _modelsVip.Length)];
        var vip = Instantiate(vipPrefab, _moveInPath[0].position, Quaternion.identity);
        vip.transform.rotation = Quaternion.Euler(0, 180, 0);
        _currentModel = vip;
        _vipGroup.Add(vip);
        Debug.Log(_vipGroup.Count);
        MoveInToSlot(vip, vipStandSlot, 0f);
        int normalCount = Random.Range(minNormalFollowers, maxNormalFollowers + 1);
        normalCount = Mathf.Min(normalCount, normalStandSlots.Length);

        for (int i = 0; i < normalCount; i++)
        {
            var normalPrefab = _models[Random.Range(0, _models.Length)];
            var n = Instantiate(normalPrefab, _moveInPath[0].position, Quaternion.identity);
            n.transform.rotation = Quaternion.Euler(0, 180, 0);

            _vipGroup.Add(n);
            Debug.Log(n);
            float delay = (i + 1) * spawnInterval;
            MoveInToSlotNormal(n, normalStandSlots[i], delay);
        }
        Debug.Log(_vipGroup.Count);
    }

    public void SkipVipGroupAndNext()
    {
        StartCoroutine(CoSkipVipGroupAndNext());
    }

    private IEnumerator CoSkipVipGroupAndNext()
    {
        OpenDoor();

        // 1) TẤT CẢ cùng buồn
        foreach (var m in _vipGroup)
        {
            m.SetSadIdle(true);
        }

        // đợi animation sad_idle
        yield return new WaitForSeconds(1f);

        // 2) TẤT CẢ cùng đi ra (Sad)
        int leavingCount = _vipGroup.Count;
        float delay = 1f;
        foreach (var m in _vipGroup)
        {
            DOVirtual.DelayedCall(delay, () =>
            {
                delay += 1f;
                m.FollowPath(_moveOutPath, () =>
                {
                    m.DeSpawn();
                    leavingCount--;
                }, MoveMode.Sad);
            });
        }

        // đợi cho tới khi tất cả đi xong
        while (leavingCount > 0)
            yield return null;
        
        if (PlayerPrefs.GetInt("CharacterCount", 0) >= 3)
        {
            PlayerPrefs.SetInt("CharacterCount", 0);
            PlayerPrefs.Save();
        }
        
        var tmp = PlayerPrefs.GetInt("CharacterCount", 0) + 1;
        PlayerPrefs.SetInt("CharacterCount", tmp);
        PlayerPrefs.Save();
        
        _vipGroup.Clear();
        _currentModel = null;

        CloseDoor();

        yield return new WaitForSeconds(0.3f);
        SpawnCharacter();
    }

    private IEnumerator CoMoveOutVipGroupAndNext(ModelController.ANIMATION animation)
    {
        OpenDoor();

        int leavingCount = _vipGroup.Count;

        float delay = 0f;
        foreach (var m in _vipGroup)
        {
            var model = m;
            DOVirtual.DelayedCall(delay, () =>
            {
                if (model == null)
                {
                    leavingCount--;
                    return;
                }

                // Cho model đi ra
                model.MoveOutWithWin(_moveOutPath, animation, vipMoveOutTime);

                // Vì MoveOutWithWin không có callback, mình giảm count theo thời gian
                DOVirtual.DelayedCall(vipMoveOutTime, () =>
                {
                    //if (model != null) model.DeSpawn();
                    leavingCount--;
                });
            });

            delay += 0.1f; 
        }

        while (leavingCount > 0)
            yield return null;

        _vipGroup.Clear();
        _currentModel = null;

        CloseDoor();

        yield return new WaitForSeconds(0.2f);
        SpawnCharacter();
    }


    
    private void MoveInToSlot(ModelController model, Transform slot, float delay)
    {
        _movingInCount++;

        DOVirtual.DelayedCall(delay, () =>
        {
            if (model == null)
            {
                OnOneArrived();
                return;
            }

            model.FollowPath(_moveInPath, () =>
            {
                // snap/tween về vị trí đứng cuối cho đẹp
                Debug.Log("Slot: " + slot);
                OnOneArrived();
            });
        });
    }
    
    private void MoveInToSlotNormal(ModelController model, Transform slot, float delay)
    {
        _movingInCount++;

        DOVirtual.DelayedCall(delay, () =>
        {
            if (model == null)
            {
                OnOneArrived();
                return;
            }

            model.FollowPath(_moveInPath2, () =>
            {
                model.transform
                    .DOMove(slot.position, snapToSlotTime).OnComplete(OnOneArrived);
            });
        });
    }

    private void OnOneArrived()
    {
        _movingInCount--;
        if (_movingInCount <= 0)
        {
            _movingInCount = 0;
            CloseDoor();
            SingletonMono<GameUI>.instance.Show(UIScreen.Home);
        }
    }
    [SerializeField] private PlayIndexPlanSO playIndexPlan;
    private bool IsCurrentTurnFixPhone()
    {
        if (playIndexPlan == null) return false;

        int turn = PlayerPrefs.GetInt("level_play_index", 0);

        var entry = playIndexPlan.Get(turn);
        if (entry == null)
        {
            if (playIndexPlan.defaultStartType == PlayIndexPlanSO.StartType.ChooseMode)
                return false;

            var dm = playIndexPlan.defaultMode.gameMode;
            return dm == GAMEMODE.FIX_PHONE_1 || dm == GAMEMODE.FIX_PHONE_2;
        }

        if (entry.startType == PlayIndexPlanSO.StartType.ChooseMode)
            return false;

        return entry.mode.gameMode == GAMEMODE.FIX_PHONE_1 || entry.mode.gameMode == GAMEMODE.FIX_PHONE_2;
    }

}
