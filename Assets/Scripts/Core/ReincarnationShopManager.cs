using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

public class ReincarnationShopManager : MonoBehaviour
{
    [Header("Managers")]
    public RelicManager relicManager;
    public GoodsManager goodsManager;

    [Header("Shop UI")]
    public TextMeshProUGUI soulStoneCountText; // 현재 보유 영혼석 표시 텍스트
    public Transform shopGridParent;           // ScrollView의 Content (Vertical/Grid Layout)
    public ReincarnationShopSlotUI slotPrefab;

    private readonly List<ReincarnationShopSlotUI> spawnedSlots = new();

    private readonly string REINC_SHOP_SOUL_COUNT = "REINC_SHOP_SOUL_COUNT";

    void OnEnable()
    {
        RefreshShopUI();
        if (LanguageManager.Instance != null)
            LanguageManager.Instance.OnLanguageChanged += BuildShopUI;
    }

    void OnDisable()
    {
        if (LanguageManager.Instance != null)
            LanguageManager.Instance.OnLanguageChanged -= BuildShopUI;
    }

    public void BuildShopUI()
    {
        if (relicManager == null || shopGridParent == null || slotPrefab == null) return;

        foreach (var old in spawnedSlots)
            if (old != null) Destroy(old.gameObject);
        spawnedSlots.Clear();

        int currentSouls = goodsManager != null ? goodsManager.REINCARNATION_GOODS : 0;

        var shopItems = relicManager.allRelics
            .Where(r => r != null && r.isReincarnationShopItem)
            .OrderBy(r => r.reincarnationCost);

        foreach (var item in shopItems)
        {
            var slot = Instantiate(slotPrefab, shopGridParent);
            slot.Setup(item, relicManager.HasRelic(item.relicId), currentSouls, this);
            spawnedSlots.Add(slot);
        }

        RefreshShopUI();
    }

    public void RefreshShopUI()
    {
        int currentSouls = goodsManager != null ? goodsManager.REINCARNATION_GOODS : 0;

        if (soulStoneCountText != null)
        {
            soulStoneCountText.text = LanguageManager.Instance != null
                ? LanguageManager.Instance.GetText(REINC_SHOP_SOUL_COUNT).ReplaceTags("Count", $"{currentSouls:N0}")
                : $"보유 영혼석: {currentSouls:N0}";
        }

        foreach (var slot in spawnedSlots)
        {
            if (slot == null) continue;
            int id = slot.GetRelicId();
            slot.RefreshState(relicManager.HasRelic(id), currentSouls);
        }
    }

    public void OnClickBuyItem(int relicId)
    {
        if (relicManager != null && relicManager.PurchaseReincarnationRelic(relicId))
        {
            RefreshShopUI();
        }
    }
}
