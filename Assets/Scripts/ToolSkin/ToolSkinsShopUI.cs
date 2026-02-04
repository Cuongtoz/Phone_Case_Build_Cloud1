using System;
using System.Collections.Generic;
using System.Linq;
using _0.DucLib.Scripts.Common;
using DG.Tweening;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

public class ToolSkinsShopUI : MonoBehaviour
{
    // ============================= CONFIG / DATA =============================
    [Header("Config (SO)")]
    public ToolShopConfig config;

    [Header("Pricing")]
    [SerializeField] int unlockPrice   = 500;
    [SerializeField] int claimX2Amount = 500;

    [Header("Defaults")]
    [Tooltip("Nếu tab chưa có skin nào mở, auto unlock 1 skin default (ưu tiên isDefault).")]
    [SerializeField] bool autoUnlockFirstSkinAsDefault = true;

    // ============================= POPUP / UI ================================
    [Header("Popup Root")]
    [SerializeField] CanvasGroup   root;
    [SerializeField] RectTransform panel;
    [SerializeField] Image         dimBg;

    [Header("Popup Anim")]
    [SerializeField] bool  playOnEnable         = true;
    [SerializeField] bool  timeScaleIndependent = true;
    [SerializeField] float showDuration         = 0.25f;
    [SerializeField] float hideDuration         = 0.18f;
    [SerializeField] Ease  showEase             = Ease.OutBack;
    [SerializeField] Ease  hideEase             = Ease.InBack;
    [SerializeField] float startScale           = 0.92f;
    [SerializeField] float overshootScale       = 1.04f;

    [Header("Slide + Fade")]
    [SerializeField] float popupSlideDistance = 140f; // popup trượt từ dưới lên
    [SerializeField] float itemSlideDistance  = 60f;  // item trượt từ dưới lên (animate ở child visual)
    [SerializeField] float itemAnimDuration   = 0.28f;
    [SerializeField] float itemFadeDuration   = 0.28f;

    [Header("Tabs")]
    public Toggle tabGlue;
    public Toggle tabDryer;
    public Toggle tabTable;

    [Header("Grid")]
    public RectTransform   gridRoot;
    public GridLayoutGroup gridLayout;
    public ShopItemCell    cellPrefab;

    [Header("Bottom Buttons")]
    public Button   btnUnlockRandom;
    public TMP_Text txtUnlockPrice;
    public Button   btnClaimX2;
    public TMP_Text txtClaim;

    [Header("FX")]
    public float showStagger = 0.05f;      // delay so le cho item
    public Ease  spawnEase   = Ease.OutCubic;

    public Table table;

    // ================================ STATE =================================
    ToolCategory _current = ToolCategory.Dryer;
    readonly List<ShopItemCell> _cells = new();
    Sequence _seq;
    Sequence _randomSeq;   // sequence riêng cho animation quay random

    // ============================= UNITY LIFECYCLE ===========================
    void OnEnable()
    {
        // Tabs
        //if (tabGlue)  tabGlue.onValueChanged.AddListener(v => { if (v) SwitchTab(ToolCategory.Glue);  });
        if (tabDryer) tabDryer.onValueChanged.AddListener(v => { if (v) SwitchTab(ToolCategory.Dryer); });
        if (tabTable) tabTable.onValueChanged.AddListener(v => { if (v) SwitchTab(ToolCategory.Table); });

        // Set tab hiện tại
        switch (_current)
        {
            //case ToolCategory.Glue:  if (tabGlue)  tabGlue.isOn  = true; break;
            case ToolCategory.Dryer: if (tabDryer) tabDryer.isOn = true; break;
            case ToolCategory.Table: if (tabTable) tabTable.isOn = true; break;
        }

        // Buttons
        if (btnUnlockRandom) btnUnlockRandom.onClick.AddListener(OnUnlockRandom);
        if (btnClaimX2)      btnClaimX2.onClick.AddListener(OnClaimX2);

        Rebuild();

        // Debug thêm tiền nếu cần test UI
        // UserInventory.ChangeCurrency(CurrencyType.CASH, 1000);

        if (playOnEnable) PlayShow();
    }

    void OnDisable()
    {
        if (btnUnlockRandom) btnUnlockRandom.onClick.RemoveAllListeners();
        if (btnClaimX2)      btnClaimX2.onClick.RemoveAllListeners();

        if (tabGlue)  tabGlue.onValueChanged.RemoveAllListeners();
        if (tabDryer) tabDryer.onValueChanged.RemoveAllListeners();
        if (tabTable) tabTable.onValueChanged.RemoveAllListeners();

        KillTweens();
    }

    // ============================ POPUP ANIMATIONS ===========================
    public void PlayShow(bool instant = false)
    {
        if (!root || !panel) return;
        KillTweens();

        root.alpha = instant ? 1f : 0f;
        root.interactable = false;
        root.blocksRaycasts = false;

        if (dimBg) dimBg.canvasRenderer.SetAlpha(instant ? 1f : 0f);

        var pCg = panel.GetComponent<CanvasGroup>() ?? panel.gameObject.AddComponent<CanvasGroup>();
        pCg.alpha = instant ? 1f : 0f;

        panel.localScale = Vector3.one * (instant ? 1f : startScale);
        Vector2 anchored = panel.anchoredPosition;
        if (!instant) panel.anchoredPosition = anchored - new Vector2(0f, popupSlideDistance);

        if (instant)
        {
            root.interactable = root.blocksRaycasts = true;
            return;
        }

        _seq = DOTween.Sequence().SetUpdate(timeScaleIndependent);

        if (dimBg) _seq.Join(dimBg.DOFade(1f, showDuration * 0.6f));
        _seq.Join(panel.DOAnchorPos(anchored, showDuration).SetEase(Ease.OutCubic));
        _seq.Join(pCg.DOFade(1f, showDuration * 0.9f));
        _seq.Join(root.DOFade(1f, showDuration * 0.9f));
        _seq.Join(panel.DOScale(overshootScale, showDuration).SetEase(showEase));
        _seq.Append(panel.DOScale(1f, 0.1f));
        _seq.OnComplete(() => { root.interactable = root.blocksRaycasts = true; });
    }

    public void Hide()
    {
        PlayHide();
    }

    public void PlayHide(Action onDone = null, bool deactivateOnDone = true)
    {
        if (!root || !panel) { onDone?.Invoke(); return; }
        KillTweens();
        root.interactable = root.blocksRaycasts = false;

        var pCg = panel.GetComponent<CanvasGroup>() ?? panel.gameObject.AddComponent<CanvasGroup>();
        Vector2 anchored = panel.anchoredPosition;

        _seq = DOTween.Sequence().SetUpdate(timeScaleIndependent);
        if (dimBg) _seq.Join(dimBg.DOFade(0f, hideDuration * 0.7f));
        _seq.Join(root.DOFade(0f, hideDuration * 0.7f));
        _seq.Join(pCg.DOFade(0f, hideDuration * 0.7f));
        _seq.Join(panel.DOAnchorPos(anchored - new Vector2(0f, popupSlideDistance), hideDuration).SetEase(Ease.InCubic));
        _seq.Join(panel.DOScale(startScale, hideDuration).SetEase(hideEase));
        _seq.OnComplete(() =>
        {
            if (deactivateOnDone) gameObject.SetActive(false);
            GameUI.instance.Show(UIScreen.Home);
            onDone?.Invoke();
        });
    }

    void KillTweens()
    {
        if (_seq != null && _seq.IsActive()) _seq.Kill();
        if (_randomSeq != null && _randomSeq.IsActive()) _randomSeq.Kill();

        panel?.DOKill();
        root?.DOKill();
        dimBg?.DOKill();
    }

    // ============================== TABS / GRID ==============================
    void SwitchTab(ToolCategory cat)
    {
        _current = cat;
        Rebuild();
    }

    CategoryDef CurrDef => config ? config.GetCategory(_current) : null;

    void Rebuild()
    {
        // Clear cũ
        for (int i = 0; i < _cells.Count; i++)
            if (_cells[i]) Destroy(_cells[i].gameObject);
        _cells.Clear();

        var def = CurrDef;
        if (def == null || def.skins == null || def.skins.Count == 0)
        {
            if (txtUnlockPrice) txtUnlockPrice.text = "-";
            if (txtClaim)       txtClaim.text       = "Claim x2";
            return;
        }

        // Đảm bảo có default selected/unlocked
        EnsureDefaultSelection(def);

        // Bottom UI
        if (txtUnlockPrice) txtUnlockPrice.text = $"Unlock Random <sprite=0> {unlockPrice}";
        if (txtClaim)       txtClaim.text       = $"Claim x2\n<sprite=0> {claimX2Amount}";

        // Force layout tính xong trước khi animate child visuals
        if (gridRoot) LayoutRebuilder.ForceRebuildLayoutImmediate(gridRoot);

        string selectedId = UserGameData.GetSelected(_current);

        // Spawn cells
        for (int i = 0; i < def.skins.Count; i++)
        {
            var skin = def.skins[i];
            var cell = Instantiate(cellPrefab, gridRoot);
            _cells.Add(cell);

            bool unlocked = UserGameData.IsUnlocked(_current, skin.id);
            bool selected = unlocked && selectedId == skin.id;

            cell.SetSkinId(skin.id);
            cell.Setup(
                skin.icon,
                unlocked,
                selected,
                () => OnCellClicked(skin.id, unlocked)
            );

            // Animate CHILD VISUAL (tránh xung đột GridLayoutGroup)
            float d = i * showStagger;
            cell.PrepareEnter(itemSlideDistance, 0.96f);
            cell.PlayEnter(d, itemAnimDuration, itemFadeDuration, spawnEase);
        }
    }

    void EnsureDefaultSelection(CategoryDef def)
    {
        bool hasUnlocked = def.skins.Any(s => UserGameData.IsUnlocked(_current, s.id));
        string selectedId = UserGameData.GetSelected(_current);

        if (!hasUnlocked && autoUnlockFirstSkinAsDefault)
        {
            var defaultSkin = def.skins.FirstOrDefault(s => s.isDefault) ?? def.skins[0];
            UserGameData.SetUnlocked(_current, defaultSkin.id, true);
            UserGameData.SetSelected(_current, defaultSkin.id);
            return;
        }

        if (string.IsNullOrEmpty(selectedId))
        {
            var firstUnlocked = def.skins.FirstOrDefault(s => UserGameData.IsUnlocked(_current, s.id));
            if (firstUnlocked != null)
                UserGameData.SetSelected(_current, firstUnlocked.id);
        }
    }

    // ============================== INTERACTIONS =============================
    void OnCellClicked(string skinId, bool unlocked)
    {
        var cell = _cells.FirstOrDefault(c => c && c.SkinId == skinId);
        if (!cell.Unlocked)
        {
            cell?.PlayLockedNudge();
            return;
        }

        UserGameData.SetSelected(_current, skinId);
        MarkSelection(skinId);

        if (_current == ToolCategory.Table)
        {
            table.ChangeTable(Convert.ToInt32(skinId));
        }
    }

    void MarkSelection(string skinId)
    {
        foreach (var c in _cells)
        {
            if (!c) continue;
            c.SetSelected(c.SkinId == skinId);
        }
    }

    void OnUnlockRandom()
    {
        var def = CurrDef;
        if (def == null) return;

        // Lấy list skin còn khoá
        var locked = def.skins.Where(s => !UserGameData.IsUnlocked(_current, s.id)).ToList();
        if (locked.Count == 0)
        {
            return;
        }

        int balance = UserInventory.GetCurrencyValue(CurrencyType.CASH);
        if (balance < unlockPrice)
        {
            return;
        }

        // Trừ tiền trước
        UserInventory.ChangeCurrency(CurrencyType.CASH, -unlockPrice, true, true);
        // Chọn skin sẽ mở
        var pick = locked[Random.Range(0, locked.Count)];

        // Tìm cell tương ứng trong grid
        var targetCell = _cells.FirstOrDefault(c => c && c.SkinId == pick.id);

        // Pool cell để quay random: ưu tiên các cell đang locked
        var rouletteCells = _cells.Where(c => c && !c.Unlocked).ToList();
        if (rouletteCells.Count == 0)
        {
            // Trường hợp hiếm: ko còn cell locked nào, quay trên tất cả cell
            rouletteCells = _cells.Where(c => c).ToList();
        }
        UserTracking.UnlockItem(Convert.ToInt32(pick.id), _current);

        // Play animation quay random, sau khi quay xong mới thật sự unlock
        PlayRandomRoulette(rouletteCells, targetCell, () =>
        {
            // Thực sự mở
            UserGameData.SetUnlocked(_current, pick.id, true);
            UserGameData.SetSelected(_current, pick.id);

            targetCell?.PlayUnlockFX();

            if (_current == ToolCategory.Table && int.TryParse(pick.id, out var idx))
            {
                table.ChangeTable(idx);
            }

            MarkSelection(pick.id);
        });
    }

    /// <summary>
    /// Animation quay random: highlight lần lượt nhiều cell, sau đó dừng ở target.
    /// </summary>
    public void PlayRandomRoulette(List<ShopItemCell> pool, ShopItemCell target, Action onDone)
    {
        if (pool == null || pool.Count == 0 || target == null)
        {
            onDone?.Invoke();
            return;
        }

        // Kill random sequence cũ nếu có
        if (_randomSeq != null && _randomSeq.IsActive()) _randomSeq.Kill();

        // Tắt hết highlight
        foreach (var c in pool)
        {
            if (c != null) c.SetHighlight(false);
        }

        _randomSeq = DOTween.Sequence().SetUpdate(timeScaleIndependent);

        int loops = 2;                                           // số vòng quay full list
        int extra = Random.Range(0, pool.Count);                 // thêm random vài bước cuối
        int steps = pool.Count * loops + extra;                  // tổng số bước nhảy
        float baseInterval = 0.06f;                              // khoảng cách thời gian lúc đầu
        float addPerStep   = 0.015f;                             // càng về sau càng chậm

        ShopItemCell current = null;

        for (int i = 0; i < steps; i++)
        {
            int index = i % pool.Count;
            var cell = pool[index];
            float interval = baseInterval + i * addPerStep;

            _randomSeq.AppendCallback(() =>
            {
                if (current != null) current.SetHighlight(false);

                current = cell;
                if (current != null)
                {
                    current.SetHighlight(true);
                    current.PlayRoulettePulse();
                }
            });

            _randomSeq.AppendInterval(interval);
        }

        // Bước cuối: dừng lại ở đúng target
        _randomSeq.AppendCallback(() =>
        {
            if (current != null) current.SetHighlight(false);

            current = target;
            if (current != null)
            {
                current.SetHighlight(true);
                current.PlayRoulettePulse(0.12f, 0.25f); // punch mạnh hơn 1 chút
            }
        });

        _randomSeq.AppendInterval(0.3f);
        _randomSeq.OnComplete(() =>
        {
            onDone?.Invoke();
            _randomSeq = null;
        });
    }

    // Debug button trên Inspector để test animation roulette mà không tốn tiền
    [Button]
    public void DebugPlayRandomRoulette()
    {
        var lockedCells = _cells.Where(c => c && !c.Unlocked).ToList();
        if (lockedCells.Count == 0) return;

        var target = lockedCells[Random.Range(0, lockedCells.Count)];
        PlayRandomRoulette(lockedCells, target, null);
    }

    void OnClaimX2()
    {
        var def = CurrDef;
        if (def == null) return;

        CallAdsManager.ShowRewardVideo("rw_cash", () =>
        {
            UserTracking.Reward500Coins();
            UserInventory.ChangeCurrency(CurrencyType.CASH, claimX2Amount, true, true);
        });
    }
}
