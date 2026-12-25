using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(ButtonHoverDetector))]
public class RelicSlotUI : MonoBehaviour
{
    [SerializeField] private Image relicIconImage;
    [SerializeField] private ButtonHoverDetector hoverDetector;

    private RelicDataSo boundRelic;

    public void Setup(RelicDataSo relic, bool isOwned, Sprite lockedSilhouette = null)
    {
        boundRelic = relic;

        // 툴팁 연동 세팅
        if (hoverDetector == null) hoverDetector = GetComponent<ButtonHoverDetector>();
        if (hoverDetector != null) hoverDetector.enabled = true;
        
        hoverDetector.tooltipDataType = TooltipDataType.RelicManager;
        hoverDetector.id = relic.relicId.ToString();

        // 보유 여부에 따른 비주얼 처리
        if (isOwned)
        {
            relicIconImage.sprite = relic.icon;
            relicIconImage.color = Color.white;
        }
        else
        {
            // 미획득 시: 전용 실루엣 스프라이트가 있으면 쓰고, 없으면 원본 아이콘을 어둡게(검은 실루엣) 표시
            relicIconImage.sprite = lockedSilhouette != null ? lockedSilhouette : relic.icon;
            relicIconImage.color = new Color(0.15f, 0.15f, 0.15f, 0.85f);
        }
    }

    public int GetRelicId() => boundRelic != null ? boundRelic.relicId : -1;

    public void ClearEmptySlot()
    {
        boundRelic = null;
        if (relicIconImage != null) relicIconImage.color = new Color(0f, 0f, 0f, 0f); // 투명 처리
        if (hoverDetector != null) hoverDetector.enabled = false; // 데이터 없는 빈 칸은 호버 끄기
    }
}
