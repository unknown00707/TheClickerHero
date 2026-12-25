using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(ButtonHoverDetector))]
public class ReincarnationShopSlotUI : MonoBehaviour
{
    [Header("Minimal UI Components")]
    [SerializeField] private Image iconImage;
    [SerializeField] private TextMeshProUGUI costText;
    [SerializeField] private Button buyButton;
    [SerializeField] private ButtonHoverDetector hoverDetector;

    private RelicDataSo boundRelic;
    private ReincarnationShopManager shopManager;

    private readonly string REINC_SHOP_OWNED = "REINC_SHOP_OWNED";
    private readonly string REINC_SHOP_COST = "REINC_SHOP_COST";

    public void Setup(RelicDataSo relic, bool isOwned, int currentSoulStones, ReincarnationShopManager manager)
    {
        boundRelic = relic;
        shopManager = manager;

        if (iconImage != null) iconImage.sprite = relic.icon;

        // 마우스 호버 시 TooltipManager 자동 연동!
        if (hoverDetector == null) hoverDetector = GetComponent<ButtonHoverDetector>();
        if (hoverDetector != null)
        {
            hoverDetector.enabled = true;
            hoverDetector.tooltipDataType = TooltipDataType.RelicManager;
            hoverDetector.id = relic.relicId.ToString();
        }

        if (buyButton != null)
        {
            buyButton.onClick.RemoveAllListeners();
            buyButton.onClick.AddListener(() => shopManager.OnClickBuyItem(boundRelic.relicId));
        }

        RefreshState(isOwned, currentSoulStones);
    }

    public void RefreshState(bool isOwned, int currentSoulStones)
    {
        if (boundRelic == null) return;

        if (isOwned)
        {
            if (costText != null)
                costText.text = LanguageManager.Instance != null ? LanguageManager.Instance.GetText(REINC_SHOP_OWNED) : "보유 중";
            if (buyButton != null)
                buyButton.interactable = false;
        }
        else
        {
            if (costText != null)
            {
                costText.text = LanguageManager.Instance != null
                    ? LanguageManager.Instance.GetText(REINC_SHOP_COST).ReplaceTags("Cost", boundRelic.reincarnationCost)
                    : $"{boundRelic.reincarnationCost} 영혼석";
            }
            if (buyButton != null)
                buyButton.interactable = (currentSoulStones >= boundRelic.reincarnationCost);
        }
    }

    public int GetRelicId() => boundRelic != null ? boundRelic.relicId : -1;
}
