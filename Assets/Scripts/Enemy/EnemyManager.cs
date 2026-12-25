using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

public class EnemyManager : MonoBehaviour
{
    public DungeonManager dungeonManager;
    public ScreenEffectManager screenEffectManager;
    public GameObject emptyEnemyPrefab; // 잡몹 전용 풀링 프리팹
    public Transform playerTransform;
    public PlayerHealth playerHealth;
    public int MAX_ENEMY_INSTANCES = 100;
    public List<EnemyDataSo> enemyDataList = new(); // 잡몹 SO와 BossDataSo 모두 등록 가능

    [Header("몬스터 스탯 배율 관리 (난이도 & 유물 연동용)")]
    [Tooltip("main 스테이지가 1 오를 때마다 곱해지는 배율 (예: 2.5면 0->1배, 1->2.5배, 2->6.25배)")]
    public float mainStageGrowthRate = 2.5f; 
    public float commonEnemyMultiplier = 1.0f; // 잡몹 전용 배율 (나중에 유물 효과 연동)
    public float bossEnemyMultiplier = 1.0f;   // 보스 전용 배율 (나중에 유물 효과 연동)
    public float enemyRewardMultiplier = 1.0f; // 재화 드롭 배율 (나중에 유물 효과 연동)

    // 현재 스폰 중인 스테이지의 난이도 배율 캐싱 (보스 쫄몹 소환 시에도 동일한 난이도 적용)
    private float currentDifficultyMultiplier = 1.0f;


    [Header("적 던전 UI관련")]
    public TextMeshProUGUI leftEnemyText;

    private readonly Dictionary<int, List<EnemyDataSo>> enemyPoolDict = new();
    private readonly Stack<EnemyComme> emptyEnemyInstancePool = new(); // 잡몹 전용 풀
    private readonly List<EnemyBase> activeEnemies = new(); // ★ 잡몹 + 보스 통합 관리 리스트
    private readonly Dictionary<int, float> dungeonWeakenDict = new();

    [Header("AutoManager 관련")]
    public AutoManager autoManager;
    private readonly Dictionary<int, int> maxEnemyIndexByStageLevelDict = new();

    void Awake()
    {
        for (int i = 0; i < MAX_ENEMY_INSTANCES; i++)
        {
            GameObject enemyInstance = Instantiate(emptyEnemyPrefab, transform);
            EnemyComme enemyComme = enemyInstance.GetComponentInChildren<EnemyComme>();
            InjectCommonReferences(enemyComme);

            enemyComme.enemyTransform.SetParent(transform);
            enemyComme.enemyTransform.gameObject.SetActive(false);
            OnEnemyDead(enemyComme, false); // 초기 풀 등록 (사망 처리 아님 -> isDead = false)
        }
        EnemyPoolDictInit();
    }

    // 잡몹과 보스 모두에게 공통 참조를 넣어주는 헬퍼 함수
    private void InjectCommonReferences(EnemyBase enemy)
    {
        enemy.playerTransform = playerTransform;
        enemy.playerHealth = playerHealth;
        enemy.enemyManager = this;
        enemy.dungeonManager = dungeonManager;
        enemy.screenEffectManager = screenEffectManager;
    }

    void EnemyPoolDictInit()
    {
        LoadCSVDataToInitPoolDict();
    }

    // ★ 매개변수에 int mainStage = 0 추가 (기존 호출 코드 에러 방지를 위해 기본값 0 설정)
    public void SpawnEnemy(int stageLevel, int enemySpawnCount, int mainStage = 0)
    {
        List<EnemyDataSo> possibleEnemies = enemyPoolDict.ContainsKey(stageLevel) ? enemyPoolDict[stageLevel] : new List<EnemyDataSo>();
        if (possibleEnemies.Count == 0)
        {
            Debug.LogWarning("해당 스테이지 레벨에 적 데이터가 없습니다: " + stageLevel);
            return;
        }

        // 1. 이번 스테이지의 기하급수 난이도 배율 계산!
        currentDifficultyMultiplier = GetDifficultyMultiplier(mainStage);

        for (int i = 0; i < enemySpawnCount; i++)
        {
            int selectedEnemyIndex = GetRandomEnemyIndex(possibleEnemies.Count);
            EnemyDataSo selectedEnemyData = possibleEnemies[selectedEnemyIndex];
            Vector2 spawnPosition = (Vector2)playerTransform.position + Random.insideUnitCircle.normalized * 5f;

            // 2. 보스 데이터(BossDataSo)인 경우
            if (selectedEnemyData is BossDataSo bossData)
            {
                if (bossData.bossPrefab == null)
                {
                    Debug.LogError($"{bossData.enemyName}의 BossPrefab이 연결되지 않았습니다!");
                    continue;
                }

                GameObject bossObj = Instantiate(bossData.bossPrefab, spawnPosition, Quaternion.identity, transform);
                EnemyBase boss = bossObj.GetComponentInChildren<EnemyBase>();

                InjectCommonReferences(boss);
                boss.SynchronizeBySo(bossData);
                
                // ★ 보스 런타임 스탯 & 체력 초기화 (난이도 배율 * 보스 배율 적용)
                boss.InitRuntimeStats(bossData, currentDifficultyMultiplier, bossEnemyMultiplier, enemyRewardMultiplier);
                
                boss.enemyTransform.name = $"Boss_{bossData.enemyName}_Main{mainStage}_Stage{stageLevel}";
                activeEnemies.Add(boss);

                if (bossData.enemyGrade == EnemyGrade.FinalBoss)
                {
                    break;
                }
            }
            // 3. 일반 잡몹 데이터인 경우
            else
            {
                if (emptyEnemyInstancePool.Count > 0)
                {
                    EnemyComme enemyComme = emptyEnemyInstancePool.Pop();
                    Transform grandEnemyTransform = enemyComme.enemyTransform;
                    grandEnemyTransform.position = spawnPosition;
                    enemyComme.SynchronizeBySo(selectedEnemyData);

                    // ★ 잡몹 런타임 스탯 & 체력 초기화 (난이도 배율 * 잡몹 배율 적용)
                    enemyComme.InitRuntimeStats(selectedEnemyData, currentDifficultyMultiplier, commonEnemyMultiplier, enemyRewardMultiplier);

                    grandEnemyTransform.name = $"Enemy_{selectedEnemyData.enemyName}_Main{mainStage}_Stage{stageLevel}_ID{i}";
                    grandEnemyTransform.gameObject.SetActive(true);
                    activeEnemies.Add(enemyComme);
                }
                else
                {
                    TestLogger.LogWarning("적 인스턴스 풀이 부족합니다!");
                    break;
                }
            }
        }

        UpdateLeftEnemyCountUI();
        CalcuateMaxEnemyIndexByStageLevel(stageLevel);
    }

    // 최종 보스가 전투 중 부하(잡몹)를 소환할 때도 현재 스테이지 배율을 그대로 적용!
    public void SpawnMinionForBoss(int enemyId, Vector2 spawnPos)
    {
        EnemyDataSo data = GetEnemyDataSoByIndex(enemyId);
        if (data == null || emptyEnemyInstancePool.Count == 0) return;

        EnemyComme minion = emptyEnemyInstancePool.Pop();
        minion.SynchronizeBySo(data);
        
        // ★ 현재 보스 스테이지의 난이도 배율(currentDifficultyMultiplier)을 동일하게 적용!
        minion.InitRuntimeStats(data, currentDifficultyMultiplier, commonEnemyMultiplier, enemyRewardMultiplier);

        minion.enemyTransform.position = spawnPos;
        minion.enemyTransform.gameObject.SetActive(true);
        activeEnemies.Add(minion);
        UpdateLeftEnemyCountUI();
    }

    // ★ mainStage(0, 1, 2...)를 받아 기하급수 배율을 반환하는 공식
    public float GetDifficultyMultiplier(int mainStage)
    {
        float baseMult = Mathf.Pow(mainStageGrowthRate, Mathf.Max(0, mainStage));
        float dungeonMod = dungeonWeakenDict.TryGetValue(mainStage, out float mult) ? mult : 1.0f;

        TestLogger.Log($"{ColorPalette.Cyan}[던전 난이도 배율]{ColorPalette.End} MainStage {mainStage} | 기본: {baseMult:F2}배 × 약화보정: {dungeonMod:F2} = 최종: {baseMult * dungeonMod:F2}배");
    
        return baseMult * dungeonMod;
    }
    public void SetDungeonWeaken(int mainStage, float weakenAmount)
    {
        // 최대 90%까지만 약화되도록 안전장치 (최소 0.1배)
        dungeonWeakenDict[mainStage] = Mathf.Max(0.1f, 1.0f - weakenAmount);
    }

    public void ClearDungeonWeaken() => dungeonWeakenDict.Clear();
    // ㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡ 통합 사망 및 클리어 처리 ㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡ //
    // ★ 잡몹, 중간 보스, 최종 보스 사망을 모두 처리하는 단일 통합 함수
    public void OnEnemyDead(EnemyBase enemy, bool isDead = true)
    {
        activeEnemies.Remove(enemy);

        // 1. 잡몹이면 풀로 반환, 보스면 파괴 예약
        if (enemy is EnemyComme common)
        {
            emptyEnemyInstancePool.Push(common);
        }
        else
        {
            if (isDead) // 실제 전투 사망일 때만 파괴 예약
            {
                Destroy(enemy.enemyTransform.gameObject, enemy.deadTime + 0.1f);
            }

            // 2. 최종 보스가 죽었다면 남아있는 쫄몹들 전부 일괄 정리!
            if (isDead && enemy is FinalBoss finalBoss)
            {
                ClearAllActiveEnemies();
            }
        }

        UpdateLeftEnemyCountUI();

        // 3. 남은 적이 0마리이고 실제 사망 처리라면 다음 스테이지 로드
        if (activeEnemies.Count == 0 && isDead)
        {
            CancelInvoke(nameof(NextStageDungeonInvoke)); // ★ 중복 예약 방지
            Invoke(nameof(NextStageDungeonInvoke), enemy.deadTime + 0.1f);
        }
    }

    private void NextStageDungeonInvoke() => dungeonManager.NextStageDungeonLoad();
    private void UpdateLeftEnemyCountUI() => leftEnemyText.text = activeEnemies.Count.ToString();

    public void ClearAllActiveEnemies()
    {
        foreach (var enemy in activeEnemies.ToList())
        {
            if (enemy is EnemyComme common)
            {
                common.DisableSelf();
                OnEnemyDead(common, false); // 강제 정리이므로 isDead = false
            }
            else
            {
                activeEnemies.Remove(enemy);
                Destroy(enemy.enemyTransform.gameObject);
            }
        }
        activeEnemies.Clear();
        UpdateLeftEnemyCountUI();
    }

    // ㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡ 기존 확률 및 CSV 로드 로직 ㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡㅡ //
    int GetRandomEnemyIndex(int possibleEnemyCount)
    {
        int[] weights = new int[possibleEnemyCount];
        int totalWeight = 0;

        for (int i = 0; i < possibleEnemyCount; i++)
        {
            weights[i] = 1 << (possibleEnemyCount - 1 - i);
            totalWeight += weights[i];
        }

        int randomValue = Random.Range(0, totalWeight);
        int currentWeight = 0;
        for (int i = 0; i < possibleEnemyCount; i++)
        {
            currentWeight += weights[i];
            if (randomValue < currentWeight) return i;
        }

        return possibleEnemyCount - 1;
    }
    // 자동 사냥용 가중치 랜덤 추출 (일반 몬스터만 대상)
    public int GetRandomCommonEnemyIndexWithFix(int maxIndex, float targetProbability)
    {
        // 0 ~ maxIndex 사이의 일반 몬스터(Common) 인덱스 목록만 수집
        List<int> validIndices = new();
        for (int i = 0; i <= maxIndex && i < enemyDataList.Count; i++)
        {
            if (enemyDataList[i] != null && enemyDataList[i].enemyGrade == EnemyGrade.Common)
                validIndices.Add(i);
        }

        if (validIndices.Count == 0) return 0;
        if (validIndices.Count == 1 || targetProbability >= 1f) return validIndices[^1];

        int count = validIndices.Count;
        int lastPos = count - 1;
        float[] weights = new float[count];
        float sumOfRest = 0f;

        for (int i = 0; i < lastPos; i++)
        {
            weights[i] = Mathf.Pow(autoManager.rewardFunctionMultiplier, i);
            sumOfRest += weights[i];
        }

        float fixWeight = sumOfRest * (targetProbability / (1f - targetProbability));
        weights[lastPos] = fixWeight;

        float totalWeight = sumOfRest + fixWeight;
        float randomValue = Random.Range(0f, totalWeight);
        float currentWeight = 0f;

        for (int i = 0; i < count; i++)
        {
            currentWeight += weights[i];
            if (randomValue < currentWeight)
                return validIndices[i];
        }

        return validIndices[lastPos];
    }
    private void CalcuateMaxEnemyIndexByStageLevel(int stageLevel)
    {
        int maxId = maxEnemyIndexByStageLevelDict
                .Where(pair => pair.Key <= stageLevel)
                .Select(pair => pair.Value)
                .DefaultIfEmpty(0)
                .Max();
        autoManager.UpdateMaxEnemyIndex(maxId);
    }
    public EnemyDataSo GetEnemyDataSoByIndex(int index)
    {
        if (index >= 0 && index < enemyDataList.Count)
        {
            return enemyDataList[index];
        }
        TestLogger.LogError($"{ColorPalette.Red}[EnemyManager]{ColorPalette.End} EnemyDataSo 인덱스 {index}가 범위를 벗어났습니다!");
        return null;
    }
    public float GetAverageCommonEnemyClickDrop(int maxIndex)
    {
        float sum = 0f;
        int count = 0;

        for (int i = 0; i <= maxIndex && i < enemyDataList.Count; i++)
        {
            if (enemyDataList[i] != null && enemyDataList[i].enemyGrade == EnemyGrade.Common)
            {
                sum += enemyDataList[i].clickDrop;
                count++;
            }
        }

        return count > 0 ? (sum / count) : 1f;
    }
    public void LoadCSVDataToInitPoolDict()
    {
        TextAsset csvData = Resources.Load<TextAsset>("EnemyIDByStageLevelData");
        if (csvData == null)
        {
            TestLogger.LogError($"{ColorPalette.Red}[EnemyManager]{ColorPalette.End} CSV 파일을 찾을 수 없습니다! Resources 폴더를 확인하세요.");
            return;
        }

        string[] lines = csvData.text.Split(new char[] { '\n', '\r' }, System.StringSplitOptions.RemoveEmptyEntries);
        bool isFirstLine = true;

        foreach (string line in lines)
        {
            if (isFirstLine)
            {
                isFirstLine = false;
                continue;
            }

            string cleanLine = line.Replace("\"", "");
            string[] parts = cleanLine.Split(',');

            if (parts.Length < 2) continue;

            if (!int.TryParse(parts[0], out int stageLevel))
            {
                TestLogger.LogWarning($"{ColorPalette.Yellow}[EnemyManager]{ColorPalette.End} 스테이지 파싱 에러: {parts[0]}");
                continue;
            }

            List<EnemyDataSo> enemyDataForStage = new();
            int maxId = 0;

            for (int i = 1; i < parts.Length; i++)
            {
                if (int.TryParse(parts[i], out int id))
                {
                    if (id >= 0 && id < enemyDataList.Count)
                    {
                        enemyDataForStage.Add(enemyDataList[id]);
                        if (enemyDataList[id].enemyGrade == EnemyGrade.Common && id > maxId)
                        {
                            maxId = id;
                        }
                    }
                    else
                    {
                        TestLogger.LogError($"{ColorPalette.Red}[EnemyManager]{ColorPalette.End} EnemyID {id}가 리스트 범위를 벗어났습니다!");
                    }
                }
            }

            if (enemyDataForStage.Count > 0)
            {
                enemyPoolDict[stageLevel] = enemyDataForStage;
                maxEnemyIndexByStageLevelDict[stageLevel] = maxId;
            }
        }
        TestLogger.Log($"{ColorPalette.Green}[EnemyManager]{ColorPalette.End} 스테이지 적 데이터 CSV 로드 완료!");
    }
}
