using System;
using UnityEngine;
using BG_Library.Common;
using DG.Tweening; 

public class DecorManager : SingletonMono<DecorManager>
{
    public static DecorManager Instance { get; private set; }
    public event Action<DecorType, int> OnLevelChanged;
    
    [Header("UI Elements")]
    [SerializeField] CanvasGroup header;         
    [SerializeField] RectTransform headerRt;
    [SerializeField] RectTransform[] cards;
    
    
    [Header("Interior (Prefab theo level)")]
    [SerializeField] Transform interiorParent;
    [SerializeField] GameObject[] interiorObjects; 
    [SerializeField] ParticleSystem[] interiorObjectsParticle; 
    [SerializeField] int[] interiorCosts;          

    [Header("Wall (Material theo level)")]
    [SerializeField] Texture[] wallTextures;
    [SerializeField] Material wallMaterial;     
    [SerializeField] int[] wallCosts;              

    [Header("Floor (Material theo level)")]
    [SerializeField] Texture[] floorTextures;
    [SerializeField] Material floorMaterial;    
    [SerializeField] int[] floorCosts;             

    [SerializeField] ParticleSystem floorEffect;
    [SerializeField] ParticleSystem wallEffect;
    
    [SerializeField] DecorOrbitDrag decorOrbitDrag;
    const string KEY_INT   = "DECOR_LEVEL_INTERIOR";
    const string KEY_WALL  = "DECOR_LEVEL_WALL";
    const string KEY_FLOOR = "DECOR_LEVEL_FLOOR";

    int levelInterior, levelWall, levelFloor;
    GameObject currentInterior;
    
    public DecorOrbitDrag DecorOrbitDrag => decorOrbitDrag;

    void Awake() { Instance = this; }
    void Start()
    {
        Load();
        ApplyAll();
        NotifyAll();
    }
    
    void OnEnable()
    {
        float t = 0f;
        if (header)
        {
            header.alpha = 0; headerRt.anchoredPosition += new Vector2(0, -25f);
            header.DOFade(1, 0.25f);
            headerRt.DOAnchorPosY(headerRt.anchoredPosition.y + 25f, 0.35f).SetEase(Ease.OutCubic);
            t = 0.08f;
        }

        for (int i = 0; i < cards.Length; i++)
        {
            var rt = cards[i];
            if (!rt) continue;
            var cg = rt.GetComponent<CanvasGroup>() ?? rt.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = 0;

            Vector2 start = rt.anchoredPosition + new Vector2(0, -35f);
            rt.anchoredPosition = start;

            rt.localScale = Vector3.one * 0.92f;

            Sequence s = DOTween.Sequence();
            s.PrependInterval(t + i * 0.06f);
            s.Append(cg.DOFade(1, 0.22f));
            s.Join(rt.DOAnchorPosY(start.y + 35f, 0.28f).SetEase(Ease.OutCubic));
            s.Join(rt.DOScale(1.02f, 0.20f).SetEase(Ease.OutBack, 6f)); 
        }
    }

    // ===== Public API =====
    public int GetLevel(DecorType t) =>
        t == DecorType.Interior ? levelInterior : (t == DecorType.Wall ? levelWall : levelFloor);

    public int MaxLevel(DecorType t) => t switch
    {
        DecorType.Interior => Mathf.Max(1, interiorObjects?.Length ?? 1),
        DecorType.Wall     => Mathf.Max(1, wallTextures?.Length  ?? 1),
        DecorType.Floor    => Mathf.Max(1, floorTextures?.Length ?? 1),
        _ => 1
    };

    // cost để lên level kế tiếp; trả -1 nếu đã max
    public int GetNextCost(DecorType t)
    {
        int lv = GetLevel(t);
        int[] costs = t switch
        {
            DecorType.Interior => interiorCosts,
            DecorType.Wall     => wallCosts,
            DecorType.Floor    => floorCosts,
            _ => null
        };
        return (costs == null || lv >= costs.Length) ? -1 : Mathf.Max(0, costs[lv]);
    }

    public bool TryUpgrade(DecorType t, Action<bool> onFinished = null)
    {
        int lv  = GetLevel(t);
        int max = MaxLevel(t);
        if (lv >= max - 1)
        {
            onFinished?.Invoke(false);
            return false;
        }

        int cost = GetNextCost(t);
        if (cost <= 0)
        {
            UpgradeNow(t, lv + 1);
            onFinished?.Invoke(true);
            return true;
        }

        int cash = UserInventory.GetCurrencyValue(CurrencyType.CASH);
        if (cash >= cost)
        {
            UserInventory.ChangeCurrency(CurrencyType.CASH, -cost, true, true);
            AudioManager.Instance.PlayBuySuccess();
            UpgradeNow(t, lv + 1);
            UserTracking.UpgaradeDecor(lv, t, BuyType.Cash);
            onFinished?.Invoke(true);
            return true;
        }

        CallAdsManager.ShowRewardVideo("decor_item", () =>
        {
            AudioManager.Instance.PlayBuySuccess();
            int curLv = GetLevel(t); 
            int curMax = MaxLevel(t);
            if (curLv < curMax - 1)
            {
                UpgradeNow(t, curLv + 1);
                UserTracking.UpgaradeDecor(lv, t, BuyType.Reward);
                onFinished?.Invoke(true);
            }
            else
            {
                onFinished?.Invoke(false);
            }
        });
       
        return false;
    }

    void UpgradeNow(DecorType t, int newLevel)
    {
        switch (t)
        {
            case DecorType.Interior: levelInterior = newLevel; break;
            case DecorType.Wall:     levelWall     = newLevel; break;
            case DecorType.Floor:    levelFloor    = newLevel; break;
        }

        Save();
        Apply(t, newLevel);
        OnLevelChanged?.Invoke(t, newLevel);
    }


    // ===== Internal =====
    void ApplyAll()
    {
        ApplySetUp(DecorType.Interior, levelInterior);
        ApplySetUp(DecorType.Wall,     levelWall);
        ApplySetUp(DecorType.Floor,    levelFloor);
    }

    void Apply(DecorType t, int lv)
    {
        switch (t)
        {
            case DecorType.Interior:
                if (currentInterior) Destroy(currentInterior);
                if (interiorObjects != null && lv < interiorObjects.Length && interiorObjects[lv])
                {
                    var interior = interiorObjects[Mathf.Clamp(lv, 0, interiorObjects.Length - 1)];
                    var interiorParticle = interiorObjectsParticle[Mathf.Clamp(lv, 0, interiorObjectsParticle.Length - 1)];
                    decorOrbitDrag.FocusOn(interior.transform);
                    DOVirtual.DelayedCall(0.5f, () =>
                    {
                        interior.gameObject.SetActive(true);
                        interior.transform.localScale = Vector3.zero;
                        interior.transform.DOScale(Vector3.one, 0.25f).SetEase(Ease.OutBack);
                        interiorParticle.Play();
                    });
                    //interior.transform.GetChild(0).gameObject.SetActive(true);
                }
                break;

            case DecorType.Wall:
                if (wallTextures != null && wallTextures.Length > 0)
                {
                    var texture = wallTextures[Mathf.Clamp(lv, 0, wallTextures.Length - 1)];
                    wallMaterial.mainTexture = texture;
                    wallEffect.Play();
                }
                break;

            case DecorType.Floor:
                if (floorTextures != null && floorTextures.Length > 0)
                {
                    var texture = floorTextures[Mathf.Clamp(lv, 0, floorTextures.Length - 1)];
                    floorMaterial.mainTexture = texture;
                    floorEffect.Play();
                }
                break;
        }
        
        
    }
    
    void ApplySetUp(DecorType t, int lv)
    {
        switch (t)
        {
            case DecorType.Interior:
                if (interiorObjects != null && lv < interiorObjects.Length && interiorObjects[lv])
                {
                    for (int i = 0; i < lv + 1; i++)
                    {
                        interiorObjects[i].gameObject.SetActive(true);
                    }
                }
                break;

            case DecorType.Wall:
                if (wallTextures != null && wallTextures.Length > 0)
                {
                    var texture = wallTextures[Mathf.Clamp(lv, 0, wallTextures.Length - 1)];
                    wallMaterial.mainTexture = texture;
                }
                break;

            case DecorType.Floor:
                if (floorTextures != null && floorTextures.Length > 0)
                {
                    var texture = floorTextures[Mathf.Clamp(lv, 0, floorTextures.Length - 1)];
                    floorMaterial.mainTexture = texture;
                }
                break;
        }
        
        
    }

    void Load()
    {
        levelInterior = PlayerPrefs.GetInt(KEY_INT,   0);
        levelWall     = PlayerPrefs.GetInt(KEY_WALL,  0);
        levelFloor    = PlayerPrefs.GetInt(KEY_FLOOR, 0);
    }

    void Save()
    {
        PlayerPrefs.SetInt(KEY_INT,   levelInterior);
        PlayerPrefs.SetInt(KEY_WALL,  levelWall);
        PlayerPrefs.SetInt(KEY_FLOOR, levelFloor);
    }

    void NotifyAll()
    {
        OnLevelChanged?.Invoke(DecorType.Interior, levelInterior);
        OnLevelChanged?.Invoke(DecorType.Wall,     levelWall);
        OnLevelChanged?.Invoke(DecorType.Floor,    levelFloor);
    }
    
    public bool HasAnyDecorUpgradeable()
    {
        foreach (DecorType type in Enum.GetValues(typeof(DecorType)))
        {
            int cost = GetNextCost(type);
            if (cost > 0 && UserInventory.GetCurrencyValue(CurrencyType.CASH) >= cost)
            {
                return true;
            }
        }
        return false;
    }

    
    public bool HasDecorUpgradeable(DecorType t)
    {
        int cost = GetNextCost(t);
        if (cost > 0 && UserInventory.GetCurrencyValue(CurrencyType.CASH) >= cost)
        {
            return true;
        }
        return false;
    }
}

[System.Serializable]
public enum DecorType
{
    Interior,
    Wall,
    Floor,
}

public enum BuyType
{
    Cash,
    Reward,
}

