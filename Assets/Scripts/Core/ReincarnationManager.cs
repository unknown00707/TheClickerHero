using UnityEngine;

public class ReincarnationManager : MonoBehaviour
{
    [Header("연동할 매니저들")]
    public PlayerStatsManager playerStatsManager;
    public UpgradManager upgradManager;
    public GoodsManager goodsManager;
    public DungeonManager dungeonManager;
    public RelicManager relicManager;

    // ★ 환생 버튼(UI)의 OnClick에 직접 연결할 함수
    public void ExecuteReincarnation(float earnedReincarnationBonus)
    {
        TestLogger.Log($"{ColorPalette.Legend}=== 환생(회귀) 프로세스 시작 ==={ColorPalette.End}");

        // 1. 이번 회차에서 얻은 환생 보너스 누적
        playerStatsManager.playerStats.reincarnationBonus += earnedReincarnationBonus;

        // 2. 플레이어 일반 업그레이드 스탯 초기화 (환생 보너스는 유지!)
        playerStatsManager.ReincarnatePlayer(keepBonus: true);

        // 3. 보유 유물 효과 즉시 재적용 (유물은 영구 유지!)
        if (relicManager != null)
            relicManager.ApplyAllRelicEffects();

        // 4. TODO (내일 구현): 업그레이드 트리 초기화 (upgradManager.ResetUpgrades())
        // 5. TODO (내일 구현): 일반 재화(클릭/코인) 초기화 (goodsManager.ResetGoods())
        // 6. TODO (내일 구현): 던전 진행도 0-0 리셋 (dungeonManager.ResetDungeonProgress())

        Debug.Log($"=== 환생 완료! 현재 누적 환생 보너스: {playerStatsManager.playerStats.reincarnationBonus * 100f:F1}% ===");
    }
}
