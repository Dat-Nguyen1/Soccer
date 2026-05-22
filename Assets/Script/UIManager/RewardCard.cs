using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;

public class RewardCard : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Card Faces")]
    [SerializeField] GameObject _frontFace;
    [SerializeField] GameObject _backFace;

    [Header("Front Face — Core")]
    [SerializeField] TMP_Text _rewardNameText;
    [SerializeField] Image _rewardIcon;

    [Header("Front Face — Costs")]
    [SerializeField] Transform _costContainer;
    [SerializeField] CostEntryUI _costEntryPrefab;
    [SerializeField] TMP_Text _gainText;

    [Header("Cost Icons")]
    [SerializeField] Sprite _iconScrap;
    [SerializeField] Sprite _iconLog;
    [SerializeField] Sprite _iconEnergy;

    [Header("Flip Settings")]
    [SerializeField] float _flipDuration = 0.35f;
    [SerializeField] float _dismissDuration = 0.25f;

    [Header("Hover Settings")]
    [SerializeField] float _hoverScale = 1.06f;
    [SerializeField] float _hoverDuration = 0.1f;

    [Header("Colors")]
    [SerializeField] Color _colorAffordable = Color.white;
    [SerializeField] Color _colorUnaffordable = Color.red;
    [SerializeField] Color _colorGain = new Color(0.35f, 0.95f, 0.45f);

    [Header("Audio")]
    [SerializeField] SoundDefinition _buySound;

    // ── Cost entry tracking ───────────────────────────────────────────────────

    enum CostType { Scrap, Log, Energy }

    struct CostEntry
    {
        public CostEntryUI view;
        public CostType type;
    }

    readonly List<CostEntry> _costEntries = new();

    bool _interactable = false;
    bool _isRevealed = false;
    bool _isSelected = false;
    System.Action<RewardCard> _onSelected;

    public RewardData Data { get; private set; }
    public bool IsSelected => _isSelected;

    // ── Public API ────────────────────────────────────────────────────────────

    public void Init(RewardData data, System.Action<RewardCard> onSelected)
    {
        Data = data;
        _onSelected = onSelected;
        _isSelected = false;

        if (_rewardNameText != null) _rewardNameText.text = data.name;
        if (_rewardIcon != null)
        {
            _rewardIcon.sprite = data.icon;
            _rewardIcon.gameObject.SetActive(data.icon != null);
        }

        RebuildCostEntries();

        if (_frontFace != null) _frontFace.SetActive(false);
        if (_backFace != null) _backFace.SetActive(true);

        _isRevealed = false;
        _interactable = false;

        transform.localScale = Vector3.one;
        transform.localEulerAngles = Vector3.zero;

        var cg = GetComponent<CanvasGroup>();
        if (cg != null) cg.alpha = 1f;

        gameObject.SetActive(true);
    }

    public void SetInteractable(bool value) => _interactable = value;

    public void ResetToFaceDown()
    {
        DOTween.Kill(transform);

        _interactable = false;
        _isRevealed = false;
        _isSelected = false;

        if (_frontFace != null) _frontFace.SetActive(false);
        if (_backFace != null) _backFace.SetActive(true);

        transform.localScale = Vector3.one;
        transform.localEulerAngles = Vector3.zero;

        var cg = GetComponent<CanvasGroup>();
        if (cg != null) cg.alpha = 1f;
    }

    // ── Flip routines ─────────────────────────────────────────────────────────

    public IEnumerator RevealRoutine()
    {
        float half = _flipDuration * 0.5f;

        yield return transform
            .DOLocalRotate(new Vector3(0f, 90f, 0f), half)
            .SetUpdate(true).SetEase(Ease.InQuad)
            .WaitForCompletion();

        _backFace.SetActive(false);
        _frontFace.SetActive(true);
        _isRevealed = true;

        RefreshCostGainDisplay();

        yield return transform
            .DOLocalRotate(new Vector3(0f, 0f, 0f), half)
            .SetUpdate(true).SetEase(Ease.OutQuad)
            .WaitForCompletion();

        _interactable = true;
    }

    public IEnumerator UnrevealRoutine()
    {
        _interactable = false;
        float half = _flipDuration * 0.5f;

        yield return transform
            .DOLocalRotate(new Vector3(0f, 90f, 0f), half)
            .SetUpdate(true).SetEase(Ease.InQuad)
            .WaitForCompletion();

        _frontFace.SetActive(false);
        _backFace.SetActive(true);
        _isRevealed = false;

        yield return transform
            .DOLocalRotate(new Vector3(0f, 0f, 0f), half)
            .SetUpdate(true).SetEase(Ease.OutQuad)
            .WaitForCompletion();
    }

    public IEnumerator SelectAndDismissRoutine()
    {
        _interactable = false;
        _isSelected = true;

        yield return transform
            .DOPunchScale(Vector3.one * 0.15f, _dismissDuration * 0.5f, 1, 0.5f)
            .SetUpdate(true)
            .WaitForCompletion();

        var cg = GetComponent<CanvasGroup>();

        Tween rotateTween = transform
            .DOLocalRotate(new Vector3(0f, 90f, 0f), _dismissDuration)
            .SetUpdate(true).SetEase(Ease.InQuad);

        if (cg != null)
            cg.DOFade(0f, _dismissDuration).SetUpdate(true).SetEase(Ease.InQuad);

        yield return rotateTween.WaitForCompletion();

        gameObject.SetActive(false);
        if (cg != null) cg.alpha = 1f;
    }

    // ── Pointer events ────────────────────────────────────────────────────────

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!_interactable || !_isRevealed) return;

        if (Data is BuildingRewardDataWrapper wrapper && wrapper.BuildingData != null)
        {
            var ps = PlayerStatsManager.Instance;
            if (ps != null)
            {
                if (wrapper.BuildingData.scrapCost > 0 && wrapper.BuildingData.scrapCost > ps.CurrentScrap)
                {
                    StartCoroutine(FlashEntry(CostType.Scrap));
                    return;
                }
                if (wrapper.BuildingData.logCost > 0 && wrapper.BuildingData.logCost > ps.CurrentLogs)
                {
                    StartCoroutine(FlashEntry(CostType.Log));
                    return;
                }
                if (wrapper.BuildingData.energyCost > 0 &&
                    ps.TotalEnergyUsed + wrapper.BuildingData.energyCost > ps.CurrentEnergy)
                {
                    StartCoroutine(FlashEntry(CostType.Energy));
                    return;
                }
            }
        }

        if (_buySound != null)
            AudioSoundManager.Play2D(_buySound);

        _onSelected?.Invoke(this);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!_interactable) return;
        DOTween.Kill(transform, complete: true);
        transform.DOScale(_hoverScale, _hoverDuration).SetUpdate(true).SetEase(Ease.OutBack);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        DOTween.Kill(transform, complete: true);
        transform.DOScale(1f, _hoverDuration).SetUpdate(true).SetEase(Ease.OutQuad);
    }

    // ── Cost / Gain display ───────────────────────────────────────────────────

    void RebuildCostEntries()
    {
        foreach (var e in _costEntries)
            if (e.view != null) Destroy(e.view.gameObject);
        _costEntries.Clear();

        if (_costContainer == null || _costEntryPrefab == null) return;
        if (!(Data is BuildingRewardDataWrapper wrapper) || wrapper.BuildingData == null)
        {
            _costContainer.gameObject.SetActive(false);
            return;
        }

        var b = wrapper.BuildingData;

        if (b.scrapCost > 0) _costEntries.Add(SpawnEntry(_iconScrap, b.scrapCost, CostType.Scrap));
        if (b.logCost > 0) _costEntries.Add(SpawnEntry(_iconLog, b.logCost, CostType.Log));
        if (b.energyCost > 0) _costEntries.Add(SpawnEntry(_iconEnergy, b.energyCost, CostType.Energy));

        _costContainer.gameObject.SetActive(_costEntries.Count > 0);
    }

    CostEntry SpawnEntry(Sprite sprite, int amount, CostType type)
    {
        var view = Instantiate(_costEntryPrefab, _costContainer);
        view.Setup(sprite, amount, _colorAffordable);
        view.gameObject.SetActive(true);
        return new CostEntry { view = view, type = type };
    }

    public void RefreshCostGainDisplay()
    {
        BuildingRewardData b = null;
        if (Data is BuildingRewardDataWrapper wrapper)
            b = wrapper.BuildingData;

        var ps = PlayerStatsManager.Instance;

        foreach (var entry in _costEntries)
        {
            if (entry.view == null) continue;

            bool ok = true;
            if (b != null && ps != null)
            {
                ok = entry.type switch
                {
                    CostType.Scrap => ps.CurrentScrap >= b.scrapCost,
                    CostType.Log => ps.CurrentLogs >= b.logCost,
                    CostType.Energy => (ps.TotalEnergyUsed + b.energyCost) <= ps.CurrentEnergy,
                    _ => true
                };
            }

            entry.view.SetColor(ok ? _colorAffordable : _colorUnaffordable);
        }

        // Gains
        if (b?.gainLines != null && b.gainLines.Count > 0 && _gainText != null)
        {
            _gainText.gameObject.SetActive(true);
            var sb = new System.Text.StringBuilder();
            foreach (var line in b.gainLines)
            {
                int plusIdx = line.LastIndexOf('+');
                int minusIdx = line.LastIndexOf('-');
                int splitIdx = Mathf.Max(plusIdx, minusIdx);

                if (splitIdx >= 0)
                {
                    string lbl = line.Substring(0, splitIdx).TrimEnd();
                    string number = line.Substring(splitIdx);
                    string hex = ColorUtility.ToHtmlStringRGB(_colorGain);
                    sb.AppendLine($"{lbl} <color=#{hex}>{number}</color>");
                }
                else
                {
                    sb.AppendLine(line);
                }
            }
            _gainText.text = sb.ToString().TrimEnd();
        }
        else if (_gainText != null)
        {
            _gainText.gameObject.SetActive(false);
        }
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    IEnumerator FlashEntry(CostType type)
    {
        CostEntryUI target = null;
        foreach (var e in _costEntries)
            if (e.type == type) { target = e.view; break; }

        if (target == null) yield break;

        for (int i = 0; i < 3; i++)
        {
            target.SetColor(Color.white);
            yield return new WaitForSecondsRealtime(0.1f);
            target.SetColor(_colorUnaffordable);
            yield return new WaitForSecondsRealtime(0.1f);
        }
    }

    void OnDestroy() => DOTween.Kill(transform);
}