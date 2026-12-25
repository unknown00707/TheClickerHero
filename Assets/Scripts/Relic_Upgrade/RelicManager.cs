using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

[Serializable]
public class RelicSaveData
{
    public List<int> ownedRelicIds = new();
}

public class RelicManager : MonoBehaviour
{
    public static RelicManager Instance { get; private set; }

    [Header("Managers")]
    public PlayerStatsManager playerStatsManager;
    public EnemyManager enemyManager;
    public RelicUIManager relicUIManager;
    public GoodsManager goodsManager;
    public ReincarnationShopManager reincarnationShopManager;

    [Header("Middle Boss Drop Multiplier")]
    [SerializeField] private float bonusDropMultiplier;

    [Header("All Relic Database")]
    [Tooltip("게임에 존재하는 모든 RelicDataSo 에셋을 이곳에 등록하세요.")]
    public List<RelicDataSo> allRelics = new();

    private readonly Dictionary<int, RelicDataSo> relicDict = new();
    private readonly HashSet<int> ownedRelicIdSet = new();
    private readonly RelicSaveData saveData = new();
    private readonly string RELIC_SAVE_FILE_NAME = "SaveRelicData.json";
    private readonly string RELIC_UNKNOWN_TITLE = "RELIC_UNKNOWN_TITLE";
    private readonly string RELIC_NOT_FOUND = "RELIC_NOT_FOUND";
    private readonly string RELIC_HINT_BOSS = "RELIC_HINT_BOSS";
    private readonly string RELIC_HINT_NORMAL = "RELIC_HINT_NORMAL";
    private readonly string RELIC_LOCKED_DESC = "RELIC_LOCKED_DESC";
    private readonly string RELIC_HINT_SHOP = "RELIC_HINT_SHOP";

    // 유물을 새로 획득했을 때 UI 팝업 등을 띄우기 위한 이벤트 (필요 시 구독해서 사용)
    public event Action<RelicDataSo> OnRelicUnlocked;
    

    void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        InitRelicDictionary();
    }

    void Start()
    {
        // PlayerStatsManager의 Awake()가 끝난 뒤 Start()에서 로드 및 스탯 적용!
        LoadRelicData();
        ApplyAllRelicEffects();

        if (relicUIManager != null && reincarnationShopManager != null)
        {
            relicUIManager.InitAllRelicUI();
            reincarnationShopManager.BuildShopUI();
        }
    }

    private void InitRelicDictionary()
    {
        relicDict.Clear();
        foreach (var relic in allRelics)
        {
            if (relic == null) continue;
            if (!relicDict.TryAdd(relic.relicId, relic))
            {
                Debug.LogError($"❌ [RelicManager] 중복된 유물 ID가 있습니다! ID: {relic.relicId} ({relic.relicName})");
            }
        }
    }
    public string[] ToTooltipByGetID(string idStr)
    {
        if (!int.TryParse(idStr, out int relicId) || !relicDict.TryGetValue(relicId, out RelicDataSo relic))
        {
            return new string[] 
            { 
                LanguageManager.Instance.GetText(RELIC_UNKNOWN_TITLE), 
                LanguageManager.Instance.GetText(RELIC_NOT_FOUND) 
            };
        }

        // 아직 획득하지 않았을 때만 3가지 획득처 힌트 분기!
        if (!HasRelic(relicId) && !relic.isReincarnationShopItem)
        {
            string hintKey;
            if (relic.isReincarnationShopItem)
                hintKey = RELIC_HINT_SHOP;
            else if (relic.isBossExclusive)
                hintKey = RELIC_HINT_BOSS;
            else
                hintKey = RELIC_HINT_NORMAL;

            string hintText = LanguageManager.Instance.GetText(hintKey);
            string desc = LanguageManager.Instance.GetText(RELIC_LOCKED_DESC).ReplaceTags("Hint", hintText);
            
            return new string[] { LanguageManager.Instance.GetText(RELIC_UNKNOWN_TITLE), desc };
        }

        // 획득 완료 시 실제 이름 & 설명 출력
        string title = LanguageManager.Instance.GetText(relic.relicName);
        if (title == $"[{relic.relicName}]") title = relic.relicName;

        string description = LanguageManager.Instance.GetText(relic.description);
        if (description == $"[{relic.description}]") description = relic.description;

        return new string[] { title, description };
    }
    // ㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡ 유물 획득 & 드롭 판정 ㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡ //

    // 이미 해당 유물을 가지고 있는지 확인
    public bool HasRelic(int relicId) => ownedRelicIdSet.Contains(relicId);

    // 특정 유물 확정 획득 (최종 보스 초회 클리어 전용 유물 등에 사용)
    public bool UnlockRelicById(int relicId)
    {
        if (relicId < 0 || !relicDict.TryGetValue(relicId, out RelicDataSo targetRelic))
            return false;

        // 이미 보유 중이면 중복 획득 방지
        if (ownedRelicIdSet.Contains(relicId))
            return false;

        ownedRelicIdSet.Add(relicId);
        ApplyAllRelicEffects(); // 스탯 즉시 재계산
        SaveRelicData();        // 즉시 저장

        TestLogger.Log($"{ColorPalette.Legend}[유물 획득!]{ColorPalette.End} {targetRelic.relicName} - {targetRelic.description}");
        OnRelicUnlocked?.Invoke(targetRelic);
        return true;
    }

    // 잡몹 / 중간 보스 사망 시 확률적 랜덤 유물 드롭 시도
    public bool TryDropRandomRelic(bool isBoss)
    {
        // 플레이어의 희귀 드롭 확률 가져오기 (예: 0.01 = 1%)
        
        float dropChance = isBoss ? playerStatsManager.playerStats.RareGoodsProbability * bonusDropMultiplier 
        : playerStatsManager.playerStats.RareGoodsProbability;
        
        if (UnityEngine.Random.value > dropChance)
            return false; // 확률 꽝

        // 아직 보유하지 않았고, 보스 전용(!isBossExclusive)이 아닌 유물 후보군 필터링
        List<RelicDataSo> candidates = allRelics
            .Where(r => r != null && !r.isBossExclusive 
            && !r.isReincarnationShopItem 
            && !ownedRelicIdSet.Contains(r.relicId))
            .ToList();

        // 모든 일반 유물을 이미 다 모았다면 드롭 패스
        if (candidates.Count == 0)
            return false;

        RelicDataSo picked = candidates[UnityEngine.Random.Range(0, candidates.Count)];
        return UnlockRelicById(picked.relicId);
    }
    public bool PurchaseReincarnationRelic(int relicId)
    {
        if (!relicDict.TryGetValue(relicId, out RelicDataSo relic)) return false;
        if (!relic.isReincarnationShopItem || HasRelic(relicId)) return false;

        if (goodsManager != null && goodsManager.SpendReincarnationGoods(relic.reincarnationCost))
        {
            return UnlockRelicById(relicId); // 해금 + 스탯 즉시 재계산 + 영구 세이브 + 이벤트 발송까지 자동 처리!
        }

        TestLogger.LogWarning($"[RelicManager] 영혼석 부족! 필요: {relic.reincarnationCost}");
        return false;
    }

    // ㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡ 유물 효과 일괄 적용 (핵심!) ㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡ //

    // 게임 시작 시, 유물 획득 시, 그리고 ★환생(회귀) 직후에 이 함수를 호출하면 모든 유물 효과가 깔끔하게 적용됩니다!
    public void ApplyAllRelicEffects()
    {
        if (playerStatsManager == null || playerStatsManager.playerStats == null) return;

        var pStats = playerStatsManager.playerStats;
        Dictionary<int, float> dungeonWeakenTotals = new();

        // 1. 기존 유물 보너스 전부 0으로 리셋 (중복 누적 방지)
        pStats.ClearAllRelicBonuses();

        float commonWeakenTotal = 0f;
        float bossWeakenTotal = 0f;
        float rewardBonusTotal = 0f;

        // 2. 보유 중인 모든 유물 순회하며 수치 합산
        foreach (int id in ownedRelicIdSet)
        {
            if (!relicDict.TryGetValue(id, out RelicDataSo relic)) continue;

            float val = relic.effectValue; // 예: 50%면 50

            switch (relic.effectType)
            {
                // 플레이어 개별 스탯 (% 배율)
                case RelicEffectType.PlayerAttackPercent:
                    pStats.attackPower.relicMultiplier += val / 100f;
                    break;
                case RelicEffectType.PlayerHealthPercent:
                    pStats.health.relicMultiplier += val / 100f;
                    break;
                case RelicEffectType.PlayerDefensePercent:
                    pStats.defense.relicMultiplier += val / 100f;
                    break;
                case RelicEffectType.PlayerCritDamagePercent:
                    pStats.criticalDamage.relicMultiplier += val / 100f;
                    break;
                case RelicEffectType.PlayerClickPercent:
                    pStats.click.relicMultiplier += val / 100f;
                    break;
                case RelicEffectType.PlayerSpeedPercent:
                    pStats.speed.relicMultiplier += val / 100f;
                    break;

                // 확률 계열 (고정 가산: 5 입력 시 +0.05 = +5%)
                case RelicEffectType.PlayerCritChanceAdd:
                    pStats.criticalChance.relicFlat += val / 100f;
                    break;
                case RelicEffectType.RareGoodsProbAdd:
                    pStats.rareGoodsProbability.relicFlat += val / 100f;
                    break;

                // 전체 이로운 효과 & 환생 보너스
                case RelicEffectType.AllBenefitPercent:
                    pStats.benefitEffect += val / 100f;
                    break;
                case RelicEffectType.ReincarnationBonusAdd:
                    pStats.reincarnationBonus += val / 100f;
                    break;

                // 몬스터 & 던전 환경 제어
                case RelicEffectType.CommonEnemyWeaken:
                    commonWeakenTotal += val / 100f;
                    break;
                case RelicEffectType.BossEnemyWeaken:
                    bossWeakenTotal += val / 100f;
                    break;
                case RelicEffectType.EnemyRewardPercent:
                    rewardBonusTotal += val / 100f;
                    break;
                case RelicEffectType.DungeonWeaken:
                    if (relic.targetDungeonMainStage >= 0)
                    {
                        dungeonWeakenTotals.TryAdd(relic.targetDungeonMainStage, 0f);
                        dungeonWeakenTotals[relic.targetDungeonMainStage] += val / 100f;
                    }
                    break;
            }
        }

        // 3. EnemyManager 배율 반영 (약화 수치는 최대 90%까지만 감소하도록 안전장치)
        if (enemyManager != null)
        {
            enemyManager.commonEnemyMultiplier = Mathf.Max(0.1f, 1.0f - commonWeakenTotal);
            enemyManager.bossEnemyMultiplier = Mathf.Max(0.1f, 1.0f - bossWeakenTotal);
            enemyManager.enemyRewardMultiplier = 1.0f + rewardBonusTotal;

            enemyManager.ClearDungeonWeaken();
            foreach (var kvp in dungeonWeakenTotals)
                enemyManager.SetDungeonWeaken(kvp.Key, kvp.Value);
        }

        // 4. 플레이어 스탯 UI 갱신
        playerStatsManager.UpDatePlayerStatsText();
    }
    // ㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡ Save & Load ㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡ //

    public void SaveRelicData()
    {
        saveData.ownedRelicIds = ownedRelicIdSet.ToList();
        GameManger.instance.SaveData(saveData, RELIC_SAVE_FILE_NAME);
    }

    public void LoadRelicData()
    {
        ownedRelicIdSet.Clear();

        if (File.Exists(Path.Combine(Application.persistentDataPath, RELIC_SAVE_FILE_NAME)))
        {
            GameManger.instance.LoadData(saveData, RELIC_SAVE_FILE_NAME);
            foreach (int id in saveData.ownedRelicIds)
            {
                ownedRelicIdSet.Add(id);
            }
        }
    }
}
