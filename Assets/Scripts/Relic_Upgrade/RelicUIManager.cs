using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class RelicUIManager : MonoBehaviour
{
    [Header("Managers")]
    public RelicManager relicManager;

    [Header("중앙 보스 유물 제단 - 순서대로 연결")]
    public RelicSlotUI[] altarSlots; // 인스펙터에서 0번~9번 받침대 슬롯 연결

    [Header("유물 도감 책 패널")]
    public GameObject codexPanelObj;       // 책 버튼 누르면 열리는 도감 창
    public Transform codexGridParent;      // GridLayoutGroup이 붙은 컨텐츠 부모
    public RelicSlotUI codexSlotPrefab;    // 도감 안에 생성될 슬롯 프리팹

    [Header("미획득 유물 기본 실루엣")]
    public Sprite defaultLockedSprite;

    private readonly List<RelicSlotUI> spawnedCodexSlots = new();

    void Start()
    {
        if (codexPanelObj != null)
            codexPanelObj.SetActive(false);

        // 유물을 새로 획득할 때마다 UI 자동 갱신!
        if (relicManager != null)
            relicManager.OnRelicUnlocked += HandleRelicUnlocked;
    }

    void OnDestroy()
    {
        if (relicManager != null)
            relicManager.OnRelicUnlocked -= HandleRelicUnlocked;
    }

    // 초기 제단 & 도감 슬롯 세팅
    public void InitAllRelicUI()
    {
        if (relicManager == null) return;

        foreach (var slot in altarSlots)
            if (slot != null)
                slot.ClearEmptySlot();
            
        // 보스 전용 유물(isBossExclusive == true) -> 제단(altarSlots)에 배치
        var bossRelics = relicManager.allRelics.Where(r => r != null && r.isBossExclusive);
        foreach (var relic in bossRelics)
        {
            int idx = relic.altarSlotIndex;
            if (idx >= 0 && idx < altarSlots.Length && altarSlots[idx] != null)
            {
                altarSlots[idx].Setup(relic, relicManager.HasRelic(relic.relicId), defaultLockedSprite);
            }
        }

        // 일반 유물(isBossExclusive == false) -> 도감 책(codexGridParent)에 자동 생성
        foreach (var oldSlot in spawnedCodexSlots)
            if (oldSlot != null) Destroy(oldSlot.gameObject);
        spawnedCodexSlots.Clear();

        var normalRelics = relicManager.allRelics
            .Where(r => r != null && !r.isBossExclusive && !r.isReincarnationShopItem) 
            .OrderBy(r => r.relicId);

        foreach (var relic in normalRelics)
        {
            RelicSlotUI slot = Instantiate(codexSlotPrefab, codexGridParent);
            slot.Setup(relic, relicManager.HasRelic(relic.relicId), defaultLockedSprite);
            spawnedCodexSlots.Add(slot);
        }
    }

    // 전투 중 새 유물 획득 시 해당 슬롯만 즉시 밝게 갱신
    private void HandleRelicUnlocked(RelicDataSo unlockedRelic)
    {
        if (unlockedRelic.isBossExclusive)
        {
            int idx = unlockedRelic.altarSlotIndex;
            if (idx >= 0 && idx < altarSlots.Length && altarSlots[idx] != null)
                altarSlots[idx].Setup(unlockedRelic, true);
        }
        else
        {
            var targetSlot = spawnedCodexSlots.FirstOrDefault(s => s.GetRelicId() == unlockedRelic.relicId);
            if (targetSlot != null)
                targetSlot.Setup(unlockedRelic, true);
        }
    }

    // 우측 하단 책(도감) 버튼 OnClick에 연결
    public void ToggleCodexPanel()
    {
        if (codexPanelObj == null) return;
        bool nextState = !codexPanelObj.activeSelf;
        codexPanelObj.SetActive(nextState);
        TooltipManager.Hide(); // 창 닫힐 때 툴팁 잔상 방지
    }
}
