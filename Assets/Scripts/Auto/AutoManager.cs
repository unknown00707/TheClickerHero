using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public class UnlockAutoOnlineUprade
{
    public int unlockedMaxID; // 현재까지 해금된 AutoOnlineUpradeSo의 최대 ID --> 이 값을 강제 적용
    // --> autobackground 의 최대 해금 ID 와 같음으로 겸용으로 사용
    public int maxEnemyIndex; // 현재까지 나타날 수 있는 적의 최대 인덱스 --> EnemyManager에서 변경
}
[Serializable]
public class PlayerTime
{
    public float loginTime; // 게임 시작 시간
    public float playTime; // 플레이 시간
    public float logoutTime; // 게임 종료 시간
    public string day; // 게임 시작 날짜
    public string logoutTimeStr; // 정확한 복원용 문자열 (예: "2026-12-24T23:45:00.0000000")
}
[Serializable]
public class TimeLog
{
    public List<PlayerTime> times = new();
}

public class AutoManager : MonoBehaviour
{
    [Header("Manager")]
    public PlayerStatsManager playerStatsManager; // 플레이어 스탯 매니저 참조
    public PlayerSkinManager playerSkinManager; // 플레이어 스킨 매니저 참조
    public WeaponManager weaponManager;
    public EnemyManager enemyManager; // 적 매니저 참조
    public DungeonManager dungeonManager;
    public GoodsManager goodsManager;

    [Header("Offline")]
    public GameObject offlineRewardObj;
    public TextMeshProUGUI offlineRewardTitle;
    public TextMeshProUGUI offlineRewardContent;

    [Header("Offline Reward")]
    private int totalClickReward; // 오프라인 보상으로 지급할 총 클릭 수
    private readonly TimeLog timeLog = new();
    private DateTime loginTime; // 게임 시작 시간
    private string todayDate; // 오늘 날짜
    private readonly int MAX_OFFLINE_HOURS = 3; // 최대 오프라인 시간 제한 (24시간)
    private readonly string SAVE_TIME_LOG_FILE_NAME = "TimeLog.json"; // 저장 파일 이름

    [Header("Online Reward")]
    public float rewardFunctionMultiplier = 2.0f;

    [Header("Auto Battle Data")]
    public AutoOnlineUpradeSo[] autoOnlineUpradeSo;
    public Image autoOnlineUpgradeIMG;
    public TextMeshProUGUI autoOnlineUpgradeTxt;
    public GameObject autoOnlineUpgradeLockBTN; // 잠금 상태일 때 버튼
    private readonly UnlockAutoOnlineUprade unlockAutoOnlineUprade = new();

    private float autoOnlineRewardCycle = 300f; 
    private float xDiffBetweenPlayerAndEnemy = 0; // 절댓값으로 인해 양수만 나오게
    private float rareProbabilityOfEnemy = 0; // 적의 희귀 확률 --> 이 값이 높을 수록 ID 큰 적이 나타남 -> 보상 증가
    
    private readonly string SAVE_UNLOCK_AUTO_ONLINE_UPGRADE_FILE_NAME = "UnlockAutoOnlineUprade.json"; // 저장 파일 이름

    [Header("Auto Battle Animation")]
    public string playerLeftAttackAnimeClipName = "Attack_Hand_L";

    private float playerAttackAnimeCycle = 0f;
    private float playerAttackTime = 0f;
    private float enemyDieDurationTime = 0f; // 적이 죽어야할 시간
    private float autoEnemyMoveSpeed = 0f;

    private static readonly int YHash = Animator.StringToHash("y");
    private static readonly int XHash = Animator.StringToHash("x");
    private static readonly int AttackSpeedHash = Animator.StringToHash("attackSpeed");
    private static readonly int MoveSpeedHash = Animator.StringToHash("moveSpeed");

    private bool isCureentSecne = true;

    [Header("Auto Battle Objects Manager")]
    public AutoPlayer autoPlayer;
    public GameObject autoEnemyPrefab;
    public Transform autoEnemySpwanTrans; // 몬스터가 소환될 위치
    public Transform autoPlayerStandTrans; // 오토 플레이어의 서 있는 위치
    private readonly Queue<EnemyAuto> _pool = new(); // 적 인스턴스 풀링을 위한 Object Pool
    private readonly Queue<EnemyAuto> _activeEnemies = new(); // 현재 활성화된 적들을 추적하기 위한 큐
    private bool isCanHardResetAutoBattleCoroutine = false; // 코루틴을 강제로 재시작할 수 있는지 여부
    [Header("Auto Background")]
    public AutoBackgroundManager autoBackgroundManager;
    public AutoBackground[] autoBackgrounds; // 오토 배경 스크립트 배열
    [Tooltip("오토 배경 이동 속도 배열 - layer1 부터")]
    [Range(0.1f, 1f)]
    public float[] autoBackgroundMoveSpeed; // 오토 배경 이동 속도 배열  - layer1 부터 
    private Vector3 cachedBottomLeft;
    private float cachedWorldOffsetY;
    
    [Header("ForLanguage")]
    private int currentViewedUpgradeID = 0;
    private readonly string AUTO_UPGRADE_DESC = "AUTO_UPGRADE_DESC";
    private readonly string AUTO_UPGRADE_DONE = "AUTO_UPGRADE_DONE";
    private readonly string AUTO_UPGRADE_LOCKED = "AUTO_UPGRADE_LOCKED";


    void Awake()
    {
        loginTime = DateTime.Now;
        todayDate = loginTime.ToString("yyyy-MM-dd");
        LoadTimeLog();
        offlineRewardObj.SetActive(false);

        // 1. 업그레이드 데이터 및 보상 주기를 먼저 계산
        LoadUnlockAutoOnlineUpgrade();
        UpdateAutoOnlineUpgradeUI(unlockAutoOnlineUprade.unlockedMaxID);
        AutoAnimationInit();

        // 2. 계산된 주기와 해금된 적 평균 드롭량으로 오프라인 보상 산출
        OfflineReward();

        // 3. 풀링 및 배경 위치 캐싱
        PoolInit();

        float camDist = Mathf.Abs(Camera.main.transform.position.z);
        cachedBottomLeft = Camera.main.ScreenToWorldPoint(new Vector3(0, 0, camDist));
        Vector3 topRight = Camera.main.ScreenToWorldPoint(new Vector3(Screen.width, Screen.height, camDist));

        float worldHeight = topRight.y - cachedBottomLeft.y;
        cachedWorldOffsetY = 216f * (worldHeight / Screen.height);
    }

    void Start()
    {
        SetSameWeaponAnimeOverride();
        ApplyAutoPlayerAnimatorOverride();
        AutoAnimationInit();

        isCanHardResetAutoBattleCoroutine = true;
        TotalResetAutoBattleStats(nameof(Start));

        // ★ 최초 시작 시에만 배경 위치 초기화 및 자동 사냥 코루틴 1회 시작!
        SetBackgroundPosInit(true);
        StartCoroutine(UpdateAutoBattleRoutine());
    }
    void Update()
    {
       
    }
    // --------------------- 오프라인 자동 보상 로직 ---------------------//
    private void OnApplicationQuit()
    {
        SaveTimeLog();
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus)
        {
            SaveTimeLog();
        }
        else
        {
            // 백그라운드에서 다시 게임으로 돌아왔을 때 시간 갱신 및 오프라인 보상 체크
            loginTime = DateTime.Now;
            todayDate = loginTime.ToString("yyyy-MM-dd");
            OfflineReward();
        }
    }
    float CalculateOfflineTime()
    {
        if (timeLog.times.Count > 0)
        {
            PlayerTime lastSession = timeLog.times[^1];

            // ★ 정확하게 저장된 ISO 시간 문자열로 파싱!
            if (!string.IsNullOrEmpty(lastSession.logoutTimeStr) &&
                DateTime.TryParse(lastSession.logoutTimeStr, null, System.Globalization.DateTimeStyles.RoundtripKind, out DateTime lastExitTime))
            {
                float offlineSeconds = (float)(loginTime - lastExitTime).TotalSeconds;
                if (offlineSeconds < 0) offlineSeconds = 0;

                float maxOfflineSeconds = MAX_OFFLINE_HOURS * 3600f;
                if (offlineSeconds > maxOfflineSeconds)
                    offlineSeconds = maxOfflineSeconds;

                TestLogger.Log($"[AutoManager] 오프라인 경과 시간: {offlineSeconds:F1}초");
                return offlineSeconds;
            }
            else
            {
                TestLogger.LogWarning("[AutoManager] 이전 종료 시간 파싱 실패 (기존 구버전 세이브 데이터일 수 있음)");
            }
        }
        else
        {
            TestLogger.Log("[AutoManager] 최초 접속 유저이므로 오프라인 보상이 없습니다.");
        }

        return 0;
    }

    void OfflineReward()
    {
        float offlineSeconds = CalculateOfflineTime();
        if (offlineSeconds <= 1f) return;

        float avgEnemyClick = enemyManager != null
            ? enemyManager.GetAverageCommonEnemyClickDrop(unlockAutoOnlineUprade.maxEnemyIndex)
            : 1f;
        float safeCycle = Mathf.Max(autoOnlineRewardCycle, 1f);
        float onlineClicksPerSec = avgEnemyClick / safeCycle;

        // 온라인 기대 수익의 50% 효율 + 기본 초당 1클릭 보장
        float defaultReward = offlineSeconds * (1f + onlineClicksPerSec * 0.5f);

        totalClickReward = Mathf.RoundToInt(defaultReward * (1.0f + playerStatsManager.playerStats.ToTalbenefit));

        offlineRewardTitle.text = $"{ColorPalette.Rare}{LanguageManager.Instance.GetText("AUTO_OFFLINE_TITLE")}{ColorPalette.End}";
        string coloredValue = $"{ColorPalette.Yellow}{totalClickReward}{ColorPalette.End}";
        string rawText = LanguageManager.Instance.GetText("AUTO_OFFLINE_CONTENT");
        offlineRewardContent.text = rawText.ReplaceTags("GettenClick", coloredValue);
        offlineRewardObj.SetActive(true);
    }

    public void GetOfflineReward()
    {
        goodsManager.AddClickAndCoin(totalClickReward);
        offlineRewardObj.SetActive(false);
        TestLogger.Log($"오프라인 보상 지급 완료! 총 클릭 수: {totalClickReward}");
    }
    public void SaveTimeLog()
    {
        DateTime logoutTime = DateTime.Now;
        float sessionSeconds = (float)(logoutTime - loginTime).TotalSeconds;

        PlayerTime newSession = new()
        {
            loginTime = (float)loginTime.TimeOfDay.TotalSeconds,
            playTime = sessionSeconds,
            logoutTime = (float)logoutTime.TimeOfDay.TotalSeconds,
            day = todayDate,
            logoutTimeStr = logoutTime.ToString("o") // ★ 파싱 실패 없는 표준 ISO 포맷으로 저장!
        };

        timeLog.times.Add(newSession);
        GameManger.instance.SaveData(timeLog, SAVE_TIME_LOG_FILE_NAME);
        TestLogger.Log($"[AutoManager] 종료 시간 저장 완료! ({newSession.logoutTimeStr})");
    }
    public void LoadTimeLog()
    {
        if(!File.Exists(Path.Combine(Application.persistentDataPath, SAVE_TIME_LOG_FILE_NAME)))
            GameManger.instance.SaveData(timeLog, SAVE_TIME_LOG_FILE_NAME); // 파일이 없으면 새로 저장
        GameManger.instance.LoadData(timeLog, SAVE_TIME_LOG_FILE_NAME);
    }

    // --------------------- 플레이어와 몬스터의 자동 사냥 ----------------------//
    public void OnKillEnemyByAutoPlayer(int amoutClick, int amoutCoin, bool isCoin)
    {
        if(isCoin)
        {
            goodsManager.AddClickAndCoin(amoutClick, amoutCoin);
            // 코인 획득 애니메이션
            return;
        }
        goodsManager.AddClickAndCoin(amoutClick); // 코인 제외
        // 클릭 획득 애니메이션
    }
    // 선 추첨(비주얼 동기화) + 후 확정 보상 루프
    private IEnumerator UpdateAutoBattleRoutine()
    {
        while (true)
        {
            // 이번 주기에 등장할 적을 희귀 확률 기반으로 추첨!
            int pickedIndex = enemyManager.GetRandomCommonEnemyIndexWithFix(
                unlockAutoOnlineUprade.maxEnemyIndex,
                rareProbabilityOfEnemy
            );
            EnemyDataSo targetEnemyData = enemyManager.GetEnemyDataSoByIndex(pickedIndex);

            // 비주얼 연출 시작 (뽑힌 몬스터와 동일한 외형으로 도망치다 사망)
            EnemyAuto enemy = GetEnemy(targetEnemyData);
            enemy.StartAutoEnemyCoroutine();
            autoPlayer.StartAutoAttack(playerAttackTime);

            // 정확한 주기 대기 (이 시간이 지나면 무조건 보상 지급 보장!)
            yield return new WaitForSecondsRealtime(autoOnlineRewardCycle);

            // 보상 확정 지급 (뽑힌 몬스터의 drop 데이터 기준)
            if (targetEnemyData != null)
            {
                OnKillEnemyByAutoPlayer(
                    targetEnemyData.clickDrop,
                    targetEnemyData.coinDrop,
                    dungeonManager.RollRareResourceDrop()
                );
            }
        }
    }
//------------------- 오토 UI 관련 ---------------------------------//
    public void UpdateAutoOnlineUpgradeUI(int currentSoID)
    {
        currentViewedUpgradeID = currentSoID;
        AutoOnlineUpradeSo applyUISo = autoOnlineUpradeSo[currentSoID];

        if (currentSoID - unlockAutoOnlineUprade.unlockedMaxID == 1)
        {
            string text = LanguageManager.Instance.GetText(AUTO_UPGRADE_DESC).ReplaceTags(
                "NeedClick", applyUISo.needClick,
                "SpeedAmount", applyUISo.upgradeSpeedAmount,
                "RareProb", (applyUISo.rareProbabilityOfEnemy * 100f).ToString("F1")
            );
            SetAutoOnlineUpgradUI(applyUISo.lockedSprite, true, text);
        }
        else if (currentSoID <= unlockAutoOnlineUprade.unlockedMaxID)
        {
            SetAutoOnlineUpgradUI(applyUISo.unlockSprite, 
            false, LanguageManager.Instance.GetText(AUTO_UPGRADE_DONE));
        }
        else
        {
            SetAutoOnlineUpgradUI(applyUISo.lockedSprite, 
            false, LanguageManager.Instance.GetText(AUTO_UPGRADE_LOCKED));
        }
    }
    private void SetAutoOnlineUpgradUI(Sprite sprite, bool isOpen, string text)
    {
        autoOnlineUpgradeIMG.sprite = sprite; // 또는 기본 이미지로 설정
        autoOnlineUpgradeTxt.text = text;
        autoOnlineUpgradeLockBTN.SetActive(isOpen);
    }
    public void UnlockAutoOnlineUpgrade(int currentSoID)
    {
        if (currentSoID > unlockAutoOnlineUprade.unlockedMaxID 
            && goodsManager.SpendClick(autoOnlineUpradeSo[currentSoID].needClick))
        {
            unlockAutoOnlineUprade.unlockedMaxID = currentSoID;
            SaveUnlockAutoOnlineUpgrade();
            
            AutoAnimationInit(); 
            TotalResetAutoBattleStats(nameof(UnlockAutoOnlineUpgrade));
            
            UpdateAutoOnlineUpgradeUI(currentSoID);
            autoBackgroundManager.SetPrefabsSpriteUpdateData(currentSoID);
            TestLogger.Log($"AutoOnlineUprade ID {currentSoID} 해금 완료!");
        }
    }
//-------------------- 오토 애니메이션 --------------------------------//
    private void AutoAnimationInit() // 보상 주기 & 희귀 확률
    {
        // 1. 가져올 업그레이드 개수 지정 (인덱스 보정 및 리스트 범위 초과 방지)
        int takeCount = Mathf.Clamp(unlockAutoOnlineUprade.unlockedMaxID + 1, 0, autoOnlineUpradeSo.Length);
        
        // 2. SO에 있는 차감 시간(-10, -20 등)을 모두 더합니다. 결과는 음수(예: -30)가 됩니다.
        float totalTimeReduction = autoOnlineUpradeSo.Take(takeCount).Sum(so => so.upgradeSpeedAmount);
        
        // 3. 기본 주기(300초)에서 차감 시간을 계산하여 '최종 보상 주기'를 구합니다.
        float baseCycleTime = 300f; // 5분
        float currentRewardCycleTime = baseCycleTime + totalTimeReduction; // 300 + (-30) = 270초
        // ⚠️ 버그 방지 예외 처리: 주기가 0초 이하로 떨어져 무한 루프나 에러가 나는 것을 방지
        currentRewardCycleTime = Mathf.Max(currentRewardCycleTime, 0f); 


        const float MIN_CYCLE_TIME = 1f; // 시스템이 안전하게 돌아갈 최소 시간 (예: 1초)
        autoOnlineRewardCycle = Mathf.Max(300f + totalTimeReduction, MIN_CYCLE_TIME);

        rareProbabilityOfEnemy = autoOnlineUpradeSo[unlockAutoOnlineUprade.unlockedMaxID].rareProbabilityOfEnemy;
    
        autoPlayer.autoPlayerAnimator.SetFloat(XHash, -1); // 왼쪽
        autoPlayer.autoPlayerAnimator.SetFloat(YHash, 0); // 기본
        autoPlayer.autoPlayerAnimator.SetInteger(MoveSpeedHash, 1);
        autoPlayer.autoPlayerAnimator.speed = 1f;
        autoPlayer.autoPlayerWeaponAnimator.SetFloat(AttackSpeedHash, 1f);
        autoPlayer.autoPlayerWeaponEffectAnimator.SetFloat(AttackSpeedHash, 1f);
    }
    //-------------------- 오토 배틀 스탯 계산 --------------------------------//
    public void SetPlayerAttackAnimeCycle() // 공격 애니메이션 길이 계산
    {
        if (autoPlayer.autoPlayerAnimator == null || autoPlayer.autoPlayerAnimator.runtimeAnimatorController == null) 
            playerAttackAnimeCycle = 0f;

        // 1. 런타임 컨트롤러에서 이름이 일치하는 원본 애니메이션 클립을 찾습니다.
        AnimationClip[] clips = autoPlayer.autoPlayerAnimator.runtimeAnimatorController.animationClips;
        float originLength = 0f;

        foreach (AnimationClip clip in clips)
        {
            if (clip.name == playerLeftAttackAnimeClipName)
            {
                originLength = clip.length; // 원본 순수 길이 (예: 5.0초)
                break;
            }
        }

        if (originLength == 0f) playerAttackAnimeCycle = 0f;

        // 2. 원본 길이를 현재 전체 속도(배속)로 나누어 실제 걸릴 시간을 미리 구합니다.
        float currentSpeed = autoPlayer.autoPlayerAnimator.speed;
        
        // 혹시 모를 0 나누기 방지 예외 처리
        if (currentSpeed <= 0) currentSpeed = 1f; 

        playerAttackAnimeCycle = originLength / currentSpeed; // 예: 5.0초 / 2배속 = 2.5초
        TestLogger.Log($"{ColorPalette.Yellow}[{name}]{ColorPalette.End} attackANimeCycle : {playerAttackAnimeCycle}");
    }
    public void CalculateAutoBattleStats() // 적과 플레이어의 위치 차이 계산 및 적 이동 속도 계산
    {
        xDiffBetweenPlayerAndEnemy = 
            Mathf.Abs(autoPlayerStandTrans.position.x 
            - (autoEnemySpwanTrans.position.x + weaponManager.GetCurrentWeaponData().meleeOffset[^1].x));
        autoEnemyMoveSpeed = xDiffBetweenPlayerAndEnemy / autoOnlineRewardCycle;

        enemyDieDurationTime = autoOnlineRewardCycle - (playerAttackAnimeCycle / 2);
    }
    public void UpdateMaxEnemyIndex(int newMaxIndex)
    {
        if (newMaxIndex > unlockAutoOnlineUprade.maxEnemyIndex)
        {
            unlockAutoOnlineUprade.maxEnemyIndex = newMaxIndex;
            SaveUnlockAutoOnlineUpgrade(); // 변경 사항 저장
            Debug.Log($"최대 적 인덱스 {newMaxIndex}로 업데이트 완료!");
        }
    }
    // -------------------- 오토 애니메이션 오버라이드 적용 --------------------------------//
    public void SetSameWeaponAnimeOverride() // weapon Manager 에 직접 연결
    {
        WeaponDataSo currentWeapon = weaponManager.GetCurrentWeaponData();
        autoPlayer.autoPlayerWeaponAnimator.runtimeAnimatorController = currentWeapon.weaponOverrideController;
        autoPlayer.autoPlayerWeaponEffectAnimator.runtimeAnimatorController = currentWeapon.weaponEffectOverrideController;
    
        TotalResetAutoBattleStats(nameof(SetSameWeaponAnimeOverride));
    }
    public void ApplyAutoPlayerAnimatorOverride() // playerSkin Manager 에 직접 연결
    {
        autoPlayer.autoPlayerAnimator.runtimeAnimatorController = playerSkinManager.GetAnimatorOverrideCurrentEquipped();
        
        TotalResetAutoBattleStats(nameof(ApplyAutoPlayerAnimatorOverride));
    }
    // -------------------- 오토 업그레이드 스탯 적용 --------------------------------//
    private void ApplyAutoAnimeSpeed()
    {
        playerAttackTime = autoOnlineRewardCycle - playerAttackAnimeCycle;
        
        if (autoOnlineRewardCycle >= playerAttackAnimeCycle)
            return;

        float speedMultiplier = playerAttackAnimeCycle / autoOnlineRewardCycle;
        autoPlayer.autoPlayerAnimator.speed =  speedMultiplier;
        autoPlayer.autoPlayerWeaponAnimator.SetFloat(AttackSpeedHash, speedMultiplier);
        autoPlayer.autoPlayerWeaponEffectAnimator.SetFloat(AttackSpeedHash, speedMultiplier);

    }
    private void TotalResetAutoBattleStats(string where = "Unknown")
    {
        if (!isCanHardResetAutoBattleCoroutine) return;

        TestLogger.Log($"{ColorPalette.Legend}[AutoManager] RefreshAutoBattle{ColorPalette.End} In {where}()");

        SetPlayerAttackAnimeCycle();
        CalculateAutoBattleStats();
        ApplyAutoAnimeSpeed();

        SaveUnlockAutoOnlineUpgrade();
        UpdateAutoBackgroundSpeed(); // 배경 속도만 부드럽게 갱신 (위치 초기화 X)
    }

//---------------------- 오토 세이브 & 환생 -----------------------------------//
    public void SaveUnlockAutoOnlineUpgrade()
    {
        GameManger.instance.SaveData(unlockAutoOnlineUprade, SAVE_UNLOCK_AUTO_ONLINE_UPGRADE_FILE_NAME);
    }
    public void LoadUnlockAutoOnlineUpgrade()
    {
        if(!File.Exists(Path.Combine(Application.persistentDataPath, SAVE_UNLOCK_AUTO_ONLINE_UPGRADE_FILE_NAME)))
            GameManger.instance.SaveData(unlockAutoOnlineUprade, SAVE_UNLOCK_AUTO_ONLINE_UPGRADE_FILE_NAME); // 파일이 없으면 새로 저장
        GameManger.instance.LoadData(unlockAutoOnlineUprade, SAVE_UNLOCK_AUTO_ONLINE_UPGRADE_FILE_NAME);
    
    }

    public void ResetAutoProgressForReincarnation()
    {
        unlockAutoOnlineUprade.unlockedMaxID = 0;
        unlockAutoOnlineUprade.maxEnemyIndex = 0;
        SaveUnlockAutoOnlineUpgrade();

        AutoAnimationInit();
        UpdateAutoOnlineUpgradeUI(0);
        TotalResetAutoBattleStats(nameof(ResetAutoProgressForReincarnation));
    }

// --------------------- 오토 배틀 적 인스턴스 풀링 ---------------------//
    private void PoolInit(int initialCapacity = 50)
    {
        TestLogger.Log($"{ColorPalette.Legend}[AutoManager]{ColorPalette.End} PoolInit called with initial capacity: {initialCapacity}");
     
        for (int i = 0; i < initialCapacity; i++)
        {
            GameObject perfab = Instantiate(autoEnemyPrefab, transform);
            EnemyAuto obj = perfab.GetComponentInChildren<EnemyAuto>();
            
            obj.enemyTransform.SetParent(transform); // 풀링 오브젝트를 AutoManager의 자식으로 설정
            obj.enemyTransform.position = autoEnemySpwanTrans.position; // 적이 소환될 위치로 초기화

            obj.autoManager = this; // EnemyAuto에 AutoManager 참조 전달
            //obj.dungeonManager = dungeonManager;

            obj.enemyTransform.gameObject.name = $"Enemy_Pooled_{i + 1}"; // 이름 변경
            obj.enemyTransform.gameObject.SetActive(false);
            _pool.Enqueue(obj); 
        }

        TestLogger.Log($"{ColorPalette.Legend}[AutoManager]{ColorPalette.End} End of PoolInit. Pool size: {_pool.Count}");
    }
    public EnemyAuto GetEnemy(EnemyDataSo enemyData)
    {
        EnemyAuto obj;
        if (_pool.Count > 0)
        {
            obj = _pool.Dequeue();
        }
        else
        {
            GameObject perfab = Instantiate(autoEnemyPrefab, transform);
            obj = perfab.GetComponentInChildren<EnemyAuto>();
            obj.enemyTransform.SetParent(transform);
        }

        Debug.Log($"{ColorPalette.Cyan}[AutoManager]{ColorPalette.End} GetEnemy called. Enemy {enemyData.name} activated");

        float animeSpeed = 1f;
        if (autoOnlineRewardCycle < playerAttackAnimeCycle)
            animeSpeed = playerAttackAnimeCycle / autoOnlineRewardCycle;
        
        obj.SynchronizeBySo(enemyData, autoEnemyMoveSpeed, animeSpeed, enemyDieDurationTime); // 적 데이터 초기화
        obj.ActiveAutoEnemySprite(isCureentSecne);
        _activeEnemies.Enqueue(obj); // 활성화된 적을 추적

        obj.enemyTransform.gameObject.name = $"Enemy_{enemyData.name}_{_activeEnemies.Count}"; // 이름 변경

        obj.enemyTransform.gameObject.SetActive(true);
        obj.enemyTransform.position = autoEnemySpwanTrans.position;

        return obj;
    }
    public void ReleaseEnemy(EnemyAuto obj)
    {
        if (_pool.Contains(obj)) return;

        obj.enemyTransform.gameObject.name = $"Enemy_Released_{_pool.Count + 1}";
        obj.enemyTransform.gameObject.SetActive(false);
        obj.enemyTransform.position = autoEnemySpwanTrans.position; // ★ .position 수정!

        _pool.Enqueue(obj);
    }
    public void ReleaseActiveEnemy()
    {
        _activeEnemies.Dequeue();
    }

// --------------------- 오토 배경 이동 ---------------------//
    private void UpdateAutoBackgroundSpeed()
    {
        for (int i = 0; i < autoBackgrounds.Length; i++)
        {
            autoBackgrounds[i].SetReady(false);

            if (autoBackgrounds[i] != null && autoBackgrounds[i].Id == i)
            {
                if ( i == 0 )
                {
                    // autoBackgroudnMoveSpeed 는 layer1 부터 시작해서
                    autoBackgrounds[i].SetMoveSpeed(autoEnemyMoveSpeed);
                
                    TestLogger.Log($"{i} AutoBackground move speed {autoEnemyMoveSpeed}");
                }
                else
                {
                    autoBackgrounds[i].SetMoveSpeed(autoEnemyMoveSpeed * autoBackgroundMoveSpeed[i - 1]); 
                    TestLogger.Log($"{i} AutoBackground move speed {autoEnemyMoveSpeed * autoBackgroundMoveSpeed[i - 1]}");   
                }

                autoBackgrounds[i].SetReady(true);
            }
            else
                TestLogger.LogWarning(@$"{ColorPalette.Yellow}[AutoManager]{ColorPalette.End} 
                autoBackgrounds[{i}] - ID : {autoBackgrounds[i].Id} is null. Please check the inspector.");
        }
    }
    private void SetBackgroundPosInit(bool init = false)
    {
        for (int i = 0; i < autoBackgrounds.Count(); i++)
        {
            Bounds bounds = autoBackgrounds[i].spriteRenderer.bounds;

            // 캐싱해 둔 전체 화면 왼쪽 끝 기준으로 스프라이트 크기만큼만 재계산
            float x = cachedBottomLeft.x + bounds.extents.x;
            float y = cachedBottomLeft.y + bounds.extents.y;

            if (i != 0)
            {
                y += cachedWorldOffsetY;
            }

            float offsetx = bounds.size.x;
            Vector3 start = new(x - offsetx, y, 0);
            Vector3 end = new(x + offsetx, y, 0);

            autoBackgrounds[i].InitPos(start, end, offsetx, init);
        }

    }
// --------------------- 오토 배경 & 플레이어 비활성화 --------------- //
    public void AutoBackgroundUIOpen(bool isOpen)
    {
        isCureentSecne = isOpen;
        autoPlayer.spriteRenderer.enabled = isCureentSecne;
        autoPlayer.autoPlayerAnimator.enabled = isCureentSecne;
        autoPlayer.autoPlayerWeaponAnimator.enabled = isCureentSecne;
        autoPlayer.autoPlayerWeaponEffectAnimator.enabled = isCureentSecne;

        foreach (var item in autoBackgrounds)
        {
            item.SetActivate(isCureentSecne);
        }

        foreach(var obj in _activeEnemies)
        {
            obj.ActiveAutoEnemySprite(isCureentSecne);
        }
    }
//------------------------언어 설정 관련 -------------------------//
    private void OnEnable()
    {
        if (LanguageManager.Instance != null)
            LanguageManager.Instance.OnLanguageChanged += HandleLanguageChanged;
    }

    private void OnDisable()
    {
        if (LanguageManager.Instance != null)
            LanguageManager.Instance.OnLanguageChanged -= HandleLanguageChanged;
    }

    private void HandleLanguageChanged()
    {
        // 1. 현재 보고 있는 자동 사냥 업그레이드 UI 텍스트 갱신
        UpdateAutoOnlineUpgradeUI(currentViewedUpgradeID);

        // 2. 오프라인 보상 팝업이 떠 있는 상태에서 언어를 바꿨다면 팝업 텍스트도 즉시 갱신
        if (offlineRewardObj != null && offlineRewardObj.activeSelf)
        {
            offlineRewardTitle.text = $"{ColorPalette.Rare}{LanguageManager.Instance.GetText("AUTO_OFFLINE_TITLE")}{ColorPalette.End}";
            string coloredValue = $"{ColorPalette.Yellow}{totalClickReward}{ColorPalette.End}";
            offlineRewardContent.text = LanguageManager.Instance.GetText("AUTO_OFFLINE_CONTENT").ReplaceTags("GettenClick", coloredValue);
        }
    }
}
