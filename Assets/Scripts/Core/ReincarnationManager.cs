using TMPro;
using UnityEngine;

public class ReincarnationManager : MonoBehaviour
{
    [Header("연동할 매니저들")]
    public PlayerStatsManager playerStatsManager;
    public UpgradManager upgradManager;
    public GoodsManager goodsManager;
    public DungeonManager dungeonManager;
    public AutoManager autoManager;
    public RelicManager relicManager;
    public PlayerSkinManager playerSkinManager;
    public WeaponManager weaponManager;
    public ScreenEffectManager screenEffectManager;
    public ClickBTN clickBTN;
    public ReincarnationShopManager shopManager;

    [Header("환생 요구 재화 & 보상 밸런스")]
    [Tooltip("첫 환생에 필요한 최소 클릭(재화) 수")]
    public int baseRequiredGoods = 100000;
    [Tooltip("환생 1회당 필요 재화 증가 배율 (예: 5.0이면 10만 -> 50만 -> 250만...)")]
    public float requiredGoodsGrowthRate = 5.0f;
    [Tooltip("환생 1회당 기본 영구 스탯 보너스 (예: 0.25 = +25%)")]
    public float baseBonusPerReincarnation = 0.25f;

    [Header("환생 UI 연결")]
    public TextMeshProUGUI requiredGoodsText;    // 필요 재화 표시
    public TextMeshProUGUI expectedRewardText;   // 획득할 환생 재화 & 보너스 표시
    private readonly string REINC_REQ_GOODS = "REINC_REQ_GOODS";
    private readonly string REINC_REWARD_DESC = "REINC_REWARD_DESC";
    private readonly string REINC_NOT_ENOUGH = "REINC_NOT_ENOUGH";

    // 현재 회차 환생에 필요한 막대한 재화량 계산
    public int GetRequiredGoodsForReincarnation()
    {
        int count = playerStatsManager.playerStats.reincarnationCount;
        float required = baseRequiredGoods * Mathf.Pow(requiredGoodsGrowthRate, count);
        return Mathf.RoundToInt(Mathf.Min(required, int.MaxValue - 1));
    }

    // 현재 보유 재화 기준으로 얻을 수 있는 '환생 특수 재화' 계산
    public int CalculateEarnedReincarnationGoods()
    {
        int required = GetRequiredGoodsForReincarnation();
        if (goodsManager.GOODS < required) return 0;

        // 요구 재화를 초과해서 모은 비율만큼 추가 획득 (기본 10개 + 초과분 보너스)
        float ratio = (float)goodsManager.GOODS / required;
        float benefitMult = 1.0f + playerStatsManager.playerStats.benefitEffect;
        return Mathf.Max(1, Mathf.FloorToInt(10f * Mathf.Sqrt(ratio) * benefitMult));
    }

    public void RefreshReincarnationUI()
    {
        int required = GetRequiredGoodsForReincarnation();
        int earnedSpecialGoods = CalculateEarnedReincarnationGoods();

        if (requiredGoodsText != null)
        {
            requiredGoodsText.text = LanguageManager.Instance.GetText(REINC_REQ_GOODS)
                .ReplaceTags("Current", $"{goodsManager.GOODS:N0}", "Required", $"{required:N0}");
        }

        if (expectedRewardText != null)
        {
            if (earnedSpecialGoods > 0)
            {
                expectedRewardText.text = LanguageManager.Instance.GetText(REINC_REWARD_DESC)
                    .ReplaceTags("Goods", earnedSpecialGoods, "Bonus", $"{baseBonusPerReincarnation * 100f:F0}");
            }
            else
            {
                expectedRewardText.text = LanguageManager.Instance.GetText(REINC_NOT_ENOUGH);
            }
        }
    }

    // ★ 환생 버튼(UI) OnClick에 연결할 함수
    public void OnClickReincarnate()
    {
        int required = GetRequiredGoodsForReincarnation();
        if (goodsManager.GOODS < required)
        {
            TestLogger.LogWarning($"[Reincarnation] 재화 부족! 필요: {required}, 현재: {goodsManager.GOODS}");
            return;
        }

        int earnedSpecialGoods = CalculateEarnedReincarnationGoods();

        if (screenEffectManager != null)
            screenEffectManager.PlayTransitionFade(() => ExecuteReincarnation(earnedSpecialGoods), 0.4f);
        else
            ExecuteReincarnation(earnedSpecialGoods);
    }

    private void ExecuteReincarnation(int earnedSpecialGoods)
    {
        TestLogger.Log($"{ColorPalette.Legend}=== 환생(회귀) 프로세스 시작 ==={ColorPalette.End}");

        // 1. 환생 횟수 & 영구 환생 보너스 누적 + 환생 특수 재화 지급
        playerStatsManager.playerStats.reincarnationCount++;
        playerStatsManager.playerStats.reincarnationBonus += baseBonusPerReincarnation;
        goodsManager.AddReincarnationGoods(earnedSpecialGoods);

        // 2. 플레이어 일반 스탯 초기화 (환생 보너스 & 횟수 유지)
        playerStatsManager.ReincarnatePlayer(keepBonus: true);

        // 3. 보유 유물 효과 재적용
        if (relicManager != null)
            relicManager.ApplyAllRelicEffects();

        // 4. 초기화 대상 일괄 리셋 (일반 재화, 업그레이드, 던전, 오토, 스킨, 무기)
        upgradManager.ResetUpgradesForReincarnation();
        goodsManager.ResetGoodsForReincarnation();
        dungeonManager.ResetDungeonProgressForReincarnation();
        autoManager.ResetAutoProgressForReincarnation();
        playerSkinManager.ResetSkinsForReincarnation();
        weaponManager.ResetWeaponsForReincarnation();
        clickBTN.ResetDungeonSelectUI();

        // 5. 전체 저장 & UI 갱신
        GameManger.instance.SaveGame();
        RefreshReincarnationUI();
        shopManager.RefreshShopUI();
        
        TestLogger.Log($"{ColorPalette.Legend}=== 환생 완료! ({playerStatsManager.playerStats.reincarnationCount}회차 / 영혼석 +{earnedSpecialGoods}) ==={ColorPalette.End}");
    }
    private void OnEnable()
    {
        if (LanguageManager.Instance != null)
            LanguageManager.Instance.OnLanguageChanged += RefreshReincarnationUI;

        RefreshReincarnationUI(); // 창이 켜질 때도 최신 언어로 즉시 갱신
    }

    private void OnDisable()
    {
        if (LanguageManager.Instance != null)
            LanguageManager.Instance.OnLanguageChanged -= RefreshReincarnationUI;
    }
}
