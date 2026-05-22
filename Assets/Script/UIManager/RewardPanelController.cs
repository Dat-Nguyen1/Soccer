using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RewardPanelController : MonoBehaviour
{
    [Header("Prefab & Container")]
    [SerializeField] RewardCard _cardPrefab;
    [SerializeField] RectTransform _cardContainer;

    [Header("Timing")]
    [SerializeField] float _delayBeforeSpread = 0.5f;
    [SerializeField] float _spreadDuration = 0.5f;
    [SerializeField] float _delayBeforeFlip = 0.4f;
    [SerializeField] float _timeBetweenFlips = 0.18f;
    [SerializeField] float _cardFlipDuration = 0.35f;
    [SerializeField] float _repositionDuration = 0.3f;
    [SerializeField] float _gatherDuration = 0.4f;

    [Header("Spread")]
    [SerializeField] float _cardSpacing = 220f;
    [SerializeField] int _defaultCardCount = 4;

    [Header("Reroll")]
    [SerializeField] UnityEngine.UI.Button _rerollButton;
    [SerializeField] int _maxRerolls = 3;
    [SerializeField] int _rerollBaseCost = 15;       // first reroll costs 15 logs
    [SerializeField] int _rerollCostIncrement = 10;  // each reroll after costs +10 more logs

    [Header("Reroll Audio")]
    [SerializeField] SoundDefinition _rerollSound;

    [Header("Building Mode")]
    [SerializeField] List<BuildingRewardData> _buildingRewardPool = new();

    // Fires each time a card is picked — does NOT mean panel is closing
    public System.Action<string> OnRewardChosen;
    public System.Action<BuildingRewardData> OnBuildingRewardChosen;

    // Fires once when the player presses Exit — this is when panel actually closes
    public System.Action OnPanelExited;

    readonly List<RewardCard> _spawnedCards = new();
    int _rerollsUsed = 0;
    bool _isAnimating = false;
    bool _buildingMode = false;

    // ── Public API ────────────────────────────────────────────────────────────

    public void SpawnCards(List<RewardData> rewards)
    {
        _buildingMode = false;
        SpawnCardsInternal(rewards);
    }

    public void SpawnBuildingCards(List<BuildingRewardData> rewards = null)
    {
        _buildingMode = true;
        var pool = (rewards != null && rewards.Count > 0) ? rewards : _buildingRewardPool;
        SpawnCardsInternal(BuildDisplayList(pool));
    }

    public void OnRerollClicked()
    {
        if (_isAnimating || _rerollsUsed >= _maxRerolls) return;

        int cost = GetCurrentRerollCost();

        // Check player has enough logs
        var ps = PlayerStatsManager.Instance;
        if (ps != null && ps.CurrentLogs < cost)
        {
            Debug.Log($"[RewardPanel] Not enough logs to reroll. Need {cost}, have {ps.CurrentLogs}.");
            return;
        }

        // Spend the logs
        ps?.SpendLog(cost);

        // Play reroll sound
        if (_rerollSound != null)
            AudioSoundManager.Play2D(_rerollSound);

        _rerollsUsed++;
        RefreshRerollButton();
        StartCoroutine(RerollSequence());
    }

    /// <summary>
    /// Returns the log cost for the next reroll.
    /// Reroll 1 = baseCost (15), Reroll 2 = baseCost + increment (25),
    /// Reroll 3 = baseCost + 2*increment (35), and so on.
    /// </summary>
    int GetCurrentRerollCost()
    {
        return _rerollBaseCost + (_rerollsUsed * _rerollCostIncrement);
    }

    /// <summary>
    /// Called by the Exit button. Destroys any reward buildings that were
    /// spawned this session but never placed into a slot, then fires OnPanelExited.
    /// </summary>
    public void OnExitClicked()
    {
        if (_isAnimating) return;

        // This is the single authoritative place to clean up unplaced buildings.
        // DestroyUnplacedRewardBuildings() handles the currently-held building
        // AND any buildings picked in earlier cards that were never placed.
        if (BuildingPlacementController.Instance != null)
        {
            BuildingPlacementController.Instance.DestroyUnplacedRewardBuildings();
        }
        else
        {
            Debug.LogWarning("[RewardPanel] BuildingPlacementController.Instance is null — unplaced buildings may leak.");
        }

        ClearCards();
        OnPanelExited?.Invoke();
    }

    // ── Internal spawn ────────────────────────────────────────────────────────

    void SpawnCardsInternal(List<RewardData> rewards)
    {
        if (_cardPrefab == null) { Debug.LogError("[RewardPanel] _cardPrefab not assigned!"); return; }
        if (_cardContainer == null) { Debug.LogError("[RewardPanel] _cardContainer not assigned!"); return; }
        if (rewards == null || rewards.Count == 0) { Debug.LogWarning("[RewardPanel] Nothing to spawn."); return; }

        if (_spawnedCards.Count != rewards.Count)
        {
            ClearCards();
            foreach (var data in rewards)
            {
                if (data == null) continue;
                var card = Instantiate(_cardPrefab, _cardContainer);
                card.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
                card.Init(data, OnCardSelected);
                _spawnedCards.Add(card);
            }
        }
        else
        {
            for (int i = 0; i < rewards.Count; i++)
                _spawnedCards[i].Init(rewards[i], OnCardSelected);
        }

        _rerollsUsed = 0;
        RefreshRerollButton();
        StartCoroutine(FullSequence());
    }

    // ── Sequences ─────────────────────────────────────────────────────────────

    IEnumerator FullSequence()
    {
        _isAnimating = true;
        SetCardsInteractable(false);

        foreach (var card in _spawnedCards)
        {
            card.gameObject.SetActive(true);
            card.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
            card.ResetToFaceDown();
        }

        yield return new WaitForSecondsRealtime(_delayBeforeSpread);
        yield return StartCoroutine(SpreadRoutine(_spawnedCards));
        yield return new WaitForSecondsRealtime(_delayBeforeFlip);

        foreach (var card in _spawnedCards)
        {
            StartCoroutine(card.RevealRoutine());
            yield return new WaitForSecondsRealtime(_timeBetweenFlips);
        }

        yield return new WaitForSecondsRealtime(_cardFlipDuration * 2f);
        _isAnimating = false;
        SetCardsInteractable(true);
    }

    IEnumerator RerollSequence()
    {
        _isAnimating = true;
        SetCardsInteractable(false);

        var activeCards = GetActiveCards();

        foreach (var card in activeCards)
        {
            StartCoroutine(card.UnrevealRoutine());
            yield return new WaitForSecondsRealtime(_timeBetweenFlips);
        }
        yield return new WaitForSecondsRealtime(_cardFlipDuration * 2f);

        yield return StartCoroutine(GatherToCenter(activeCards));

        RecycleCards(activeCards, BuildNewDisplayList());

        yield return new WaitForSecondsRealtime(_delayBeforeSpread);
        yield return StartCoroutine(SpreadRoutine(activeCards));

        yield return new WaitForSecondsRealtime(_delayBeforeFlip);
        foreach (var card in activeCards)
        {
            StartCoroutine(card.RevealRoutine());
            yield return new WaitForSecondsRealtime(_timeBetweenFlips);
        }

        yield return new WaitForSecondsRealtime(_cardFlipDuration * 2f);
        _isAnimating = false;
        SetCardsInteractable(true);
    }

    IEnumerator CardSelectedSequence(RewardCard chosen)
    {
        _isAnimating = true;
        SetCardsInteractable(false);

        yield return StartCoroutine(chosen.SelectAndDismissRoutine());

        if (_buildingMode && chosen.Data is BuildingRewardDataWrapper wrapper)
        {
            if (wrapper.BuildingData != null)
            {
                if (wrapper.BuildingData.scrapCost > 0)
                    PlayerStatsManager.Instance?.SpendScrap(wrapper.BuildingData.scrapCost);

                if (wrapper.BuildingData.logCost > 0)
                    PlayerStatsManager.Instance?.SpendLog(wrapper.BuildingData.logCost);

                if (BuildingPlacementController.Instance != null)
                    BuildingPlacementController.Instance.BeginPlacement(wrapper.BuildingData.itemPrefab);
                else
                    Debug.LogWarning("[RewardPanel] BuildingPlacementController not found!");

                OnBuildingRewardChosen?.Invoke(wrapper.BuildingData);
            }
        }
        else
        {
            OnRewardChosen?.Invoke(chosen.Data.name);
        }

        chosen.gameObject.SetActive(false);
        _spawnedCards.Remove(chosen);

        // Recheck affordability on all remaining cards now that costs have been spent
        foreach (var card in GetActiveCards())
            card.RefreshCostGainDisplay();

        yield return StartCoroutine(RepositionCards());

        _isAnimating = false;
        SetCardsInteractable(true);

        // Refresh reroll button in case log spending changed affordability
        RefreshRerollButton();
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    void RecycleCards(List<RewardCard> cards, List<RewardData> newData)
    {
        for (int i = 0; i < cards.Count; i++)
        {
            var data = i < newData.Count ? newData[i] : new RewardData { name = "???", description = "Empty" };
            cards[i].Init(data, OnCardSelected);
            cards[i].GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
            cards[i].gameObject.SetActive(true);
        }
    }

    List<RewardData> BuildDisplayList(List<BuildingRewardData> source)
    {
        var display = new List<RewardData>();

        if (source == null || source.Count == 0)
        {
            for (int i = 0; i < _defaultCardCount; i++)
                display.Add(new RewardData { name = "???", description = "Coming soon..." });
            return display;
        }

        for (int i = 0; i < _defaultCardCount; i++)
        {
            var b = source[Random.Range(0, source.Count)];
            display.Add(b != null
                ? new BuildingRewardDataWrapper(b)
                : new RewardData { name = "???", description = "Empty slot" });
        }
        return display;
    }

    List<RewardData> BuildNewDisplayList()
    {
        if (_buildingMode)
            return BuildDisplayList(GenerateBuildingRewards(_defaultCardCount));
        return GenerateRewards(_defaultCardCount);
    }

    // ── Layout ────────────────────────────────────────────────────────────────

    IEnumerator SpreadRoutine(List<RewardCard> cards)
    {
        int count = cards.Count;
        if (count == 0) yield break;
        var (rects, starts, targets) = GetLayoutArrays(cards, BuildTargets(count));
        yield return LerpPositions(rects, starts, targets, _spreadDuration);
    }

    IEnumerator GatherToCenter(List<RewardCard> cards)
    {
        int count = cards.Count;
        if (count == 0) yield break;
        var centerTargets = new Vector2[count];
        var (rects, starts, targets) = GetLayoutArrays(cards, centerTargets);
        yield return LerpPositions(rects, starts, targets, _gatherDuration);
    }

    IEnumerator RepositionCards()
    {
        var active = GetActiveCards();
        if (active.Count == 0) yield break;
        var (rects, starts, targets) = GetLayoutArrays(active, BuildTargets(active.Count));
        yield return LerpPositions(rects, starts, targets, _repositionDuration);
    }

    IEnumerator LerpPositions(RectTransform[] rects, Vector2[] starts, Vector2[] targets, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
            for (int i = 0; i < rects.Length; i++)
                rects[i].anchoredPosition = Vector2.Lerp(starts[i], targets[i], t);
            yield return null;
        }
        for (int i = 0; i < rects.Length; i++)
            rects[i].anchoredPosition = targets[i];
    }

    (RectTransform[] rects, Vector2[] starts, Vector2[] targets) GetLayoutArrays(List<RewardCard> cards, Vector2[] targets)
    {
        int count = cards.Count;
        var rects = new RectTransform[count];
        var starts = new Vector2[count];
        for (int i = 0; i < count; i++)
        {
            rects[i] = cards[i].GetComponent<RectTransform>();
            starts[i] = rects[i].anchoredPosition;
        }
        return (rects, starts, targets);
    }

    Vector2[] BuildTargets(int count)
    {
        var targets = new Vector2[count];
        float total = _cardSpacing * (count - 1);
        for (int i = 0; i < count; i++)
            targets[i] = new Vector2(-total * 0.5f + i * _cardSpacing, 0f);
        return targets;
    }

    List<RewardCard> GetActiveCards()
        => _spawnedCards.FindAll(c => c != null && c.gameObject.activeSelf);

    void OnCardSelected(RewardCard chosen)
    {
        if (_isAnimating) return;
        StartCoroutine(CardSelectedSequence(chosen));
    }

    void SetCardsInteractable(bool value)
    {
        foreach (var card in _spawnedCards)
            if (card != null) card.SetInteractable(value);
    }

    void RefreshRerollButton()
    {
        if (_rerollButton == null) return;

        bool rerollsLeft = _rerollsUsed < _maxRerolls;
        bool canAfford = true;

        if (rerollsLeft && PlayerStatsManager.Instance != null)
            canAfford = PlayerStatsManager.Instance.CurrentLogs >= GetCurrentRerollCost();

        _rerollButton.interactable = rerollsLeft && canAfford;

        var label = _rerollButton.GetComponentInChildren<TMPro.TMP_Text>();
        if (label != null)
        {
            if (!rerollsLeft)
                label.text = "Reroll (0 left)";
            else
                label.text = $"Reroll";
        }
    }

    void ClearCards()
    {
        foreach (var card in _spawnedCards)
            if (card != null) Destroy(card.gameObject);
        _spawnedCards.Clear();
    }

    // ── Generation ────────────────────────────────────────────────────────────

    List<RewardData> GenerateRewards(int count)
    {
        var pool = new List<RewardData>
        {
            new() { name = "Attack Up", description = "+10 Attack" },
            new() { name = "Shield",    description = "+5 Defense"  },
            new() { name = "Max HP",    description = "+20 HP"      },
            new() { name = "Speed",     description = "+15 Speed"   },
        };
        while (pool.Count < count) pool.Add(pool[pool.Count % 4]);
        if (pool.Count > count) pool.RemoveRange(count, pool.Count - count);
        return pool;
    }

    List<BuildingRewardData> GenerateBuildingRewards(int count)
    {
        if (_buildingRewardPool == null || _buildingRewardPool.Count == 0)
            return new();

        var result = new List<BuildingRewardData>();
        for (int i = 0; i < count; i++)
            result.Add(_buildingRewardPool[Random.Range(0, _buildingRewardPool.Count)]);
        return result;
    }
}

// ── Wrapper ───────────────────────────────────────────────────────────────────

internal class BuildingRewardDataWrapper : RewardData
{
    public BuildingRewardData BuildingData { get; }

    public BuildingRewardDataWrapper(BuildingRewardData src)
    {
        BuildingData = src;
        name = src != null && !string.IsNullOrEmpty(src.displayName) ? src.displayName : "???";
        description = src != null
                           ? (string.IsNullOrEmpty(src.description) ? $"[{src.category}]"
                                                                     : $"[{src.category}]\n{src.description}")
                           : "No data";
        icon = src?.icon;
    }
}

[System.Serializable]
public class RewardData
{
    public string name;
    public string description;
    public Sprite icon;
}