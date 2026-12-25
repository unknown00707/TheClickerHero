using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

[Serializable]
public class Stat
{
    public readonly float baseValue;
    public float flatUpgrade;
    public float multiplier = 0.0f;

    // ★ 유물로 얻는 영구 배율 & 고정치 (환생 시 초기화되지 않음, 세이브 중복 방지를 위해 NonSerialized)
    [NonSerialized] public float relicMultiplier = 0.0f;
    [NonSerialized] public float relicFlat = 0.0f;

    public Stat(float initialBase)
    {
        baseValue = initialBase;
    }

    public float GetFinalValue(float benefitEffect, float reincarnationBonus)
    {
        // 일반 업그레이드 배수 + 유물 배수 + 이로운 효과 + 환생 보너스 합산
        float totalPercent = multiplier + relicMultiplier + benefitEffect + reincarnationBonus;

        // (기본값 + 일반 고정업그레이드 + 유물 고정보너스) * (1 + 총 퍼센트)
        return (baseValue + flatUpgrade + relicFlat) * (1.0f + totalPercent);
    }

    public void Upgrade(bool isPercentage, float amount)
    {
        if (isPercentage)
            multiplier += amount / 100.0f;
        else
            flatUpgrade += amount;
    }

    // ★ 유물 효과 재계산 전 유물 보너스만 깨끗이 초기화하는 함수
    public void ClearRelicBonus()
    {
        relicMultiplier = 0.0f;
        relicFlat = 0.0f;
    }
}

[Serializable]
public class PlayerStasData
{
    public Stat health;
    public Stat attackPower;
    public Stat attackSpeed;
    public Stat defense;
    public Stat criticalChance;
    public Stat criticalDamage;
    public Stat click;
    public Stat speed;
    public Stat rareGoodsProbability;

    public int coinMulitplier = 1;
    public float benefitEffect = 0.0f;
    public float reincarnationBonus = 0.0f;
    public int reincarnationCount = 0; // 누적 환생 횟수

    public float Health => health.GetFinalValue(benefitEffect, reincarnationBonus);
    public float AttackPower => attackPower.GetFinalValue(benefitEffect, reincarnationBonus);
    public float AttackSpeed => attackSpeed.GetFinalValue(benefitEffect, reincarnationBonus);
    public float Defense => defense.GetFinalValue(benefitEffect, reincarnationBonus);
    public float CriticalChance => criticalChance.GetFinalValue(benefitEffect, reincarnationBonus);
    public float CriticalDamage => criticalDamage.GetFinalValue(benefitEffect, reincarnationBonus);
    public float Click => click.GetFinalValue(benefitEffect, reincarnationBonus);
    public float Speed => speed.GetFinalValue(benefitEffect, reincarnationBonus);
    public float RareGoodsProbability => rareGoodsProbability.GetFinalValue(benefitEffect, reincarnationBonus);
    public float ToTalbenefit => benefitEffect + reincarnationBonus;

    public PlayerStasData(Dictionary<string, float> baseStats)
    {
        InitializeStats(baseStats);
    }

    private void InitializeStats(Dictionary<string, float> baseStats)
    {
        health               = new Stat(baseStats.GetValueOrDefault("Health", 100f));
        attackPower          = new Stat(baseStats.GetValueOrDefault("AttackPower", 10f));
        attackSpeed          = new Stat(baseStats.GetValueOrDefault("AttackSpeed", 1f));
        defense              = new Stat(baseStats.GetValueOrDefault("Defense", 5f));
        criticalChance       = new Stat(baseStats.GetValueOrDefault("CriticalChance", 0f));
        criticalDamage       = new Stat(baseStats.GetValueOrDefault("CriticalDamage", 0.5f));
        click                = new Stat(baseStats.GetValueOrDefault("Click", 1f));
        speed                = new Stat(baseStats.GetValueOrDefault("Speed", 0.5f));
        rareGoodsProbability = new Stat(baseStats.GetValueOrDefault("RareGoodsProbability", 0.01f));
    }

    // ★ RelicManager가 유물 효과를 다시 계산하기 전에 호출할 일괄 초기화 함수
    public void ClearAllRelicBonuses()
    {
        health.ClearRelicBonus();
        attackPower.ClearRelicBonus();
        attackSpeed.ClearRelicBonus();
        defense.ClearRelicBonus();
        criticalChance.ClearRelicBonus();
        criticalDamage.ClearRelicBonus();
        click.ClearRelicBonus();
        speed.ClearRelicBonus();
        rareGoodsProbability.ClearRelicBonus();

        benefitEffect = 0.0f;
    }

    public void ResetStatsForReincarnation(Dictionary<string, float> baseStats, bool keepBonus)
    {
        InitializeStats(baseStats);

        if (!keepBonus)
        {
            benefitEffect = 0.0f;
            reincarnationBonus = 0.0f;
        }
    }
}

public class PlayerStatsManager : MonoBehaviour
{
    public PlayerStasData playerStats;
    public TextMeshProUGUI[] playerStatsText;
    private Dictionary<string, Func<float>> statGetters = new();
    private readonly Dictionary<string, float> baseStatsContainer = new(StringComparer.OrdinalIgnoreCase);
    private readonly string SAVE_FILE_NAME = "SavePlayerStatsData.json";

    void Awake()
    {
        LoadBaseStatsFromCSV();
        playerStats = new PlayerStasData(baseStatsContainer);

        LoadPlayerStats();

        InitStatGettersDict();

        CheckInspectorErrors();
        UpDatePlayerStatsText();
    }

    private void InitStatGettersDict()
    {
        statGetters = new Dictionary<string, Func<float>>(StringComparer.OrdinalIgnoreCase)
        {
            { "공격력", () => playerStats.AttackPower },
            { "체력", () => playerStats.Health },
            { "방어력", () => playerStats.Defense },
            { "크리티컬 확률", () => playerStats.CriticalChance },
            { "크리티컬 데미지", () => playerStats.CriticalDamage },
            { "클릭", () => playerStats.Click },
            { "클릭 배수", () => playerStats.click.multiplier },
            { "이동 속도", () => playerStats.Speed },
            { "희귀 확률", () => playerStats.RareGoodsProbability },
            { "이로운 효과", () => playerStats.benefitEffect },
            { "환생 보너스", () => playerStats.reincarnationBonus },
            { "총 혜택", () => playerStats.ToTalbenefit }
        };
    }

    public float GetStatValueInDict(string statName)
    {
        if (statGetters.TryGetValue(statName, out var getter))
        {
            return getter();
        }

        TestLogger.LogWarning($"[StatsManager] '{statName}'에 해당하는 스탯을 찾을 수 없습니다.");
        return 0f;
    }

    public void UpDatePlayerStatsText()
    {
        foreach (var startTxt in playerStatsText)
        {
            if (startTxt == null) continue;

            string statKey = startTxt.gameObject.name;
            float rawValue = GetStatValueInDict(statKey);

            startTxt.text = statKey switch
            {
                "크리티컬 확률" or "희귀 확률" or "이로운 효과" or "환생 보너스" or "총 혜택" => $"{rawValue * 100f:F1}%",
                "이동 속도" => rawValue.ToString("F1"),
                "공격력" => $"{rawValue:F0} + 무기 데미지 들어갈 예정",
                _ => rawValue.ToString("F0"),
            };
        }
    }

    private void CheckInspectorErrors()
    {
        if (playerStatsText == null) return;

        foreach (var startTxt in playerStatsText)
        {
            if (startTxt == null) continue;

            string objName = startTxt.gameObject.name;

            if (!statGetters.ContainsKey(objName))
            {
                TestLogger.LogError($"❌ [StatsManager 비상!] UI 오브젝트 이름 '{objName}'이(가) 스탯 딕셔너리에 존재하지 않습니다! 인스펙터 이름을 확인하세요. {startTxt.gameObject}");
            }
        }
    }

    public void ReincarnatePlayer(bool keepBonus)
    {
        playerStats.ResetStatsForReincarnation(baseStatsContainer, keepBonus);
        
        if (RelicManager.Instance != null)
            RelicManager.Instance.ApplyAllRelicEffects();
        
        UpDatePlayerStatsText();
        SavePlayerStats();
    }

    //------Save & Load Player Stats------//
    private void LoadBaseStatsFromCSV()
    {
        TextAsset csvFile = Resources.Load<TextAsset>("PlayerBaseStats");

        if (csvFile == null)
        {
            TestLogger.LogError("[StatsManager] CSV 파일을 Resources 폴더에서 찾을 수 없습니다!");
            return;
        }

        string[] lines = csvFile.text.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);

        for (int i = 1; i < lines.Length; i++)
        {
            string[] columns = lines[i].Split(',');

            if (columns.Length >= 2)
            {
                string statName = columns[0].Trim();
                if (float.TryParse(columns[1].Trim(), out float baseValue))
                {
                    baseStatsContainer[statName] = baseValue;
                }
            }
        }
    }

    public void SavePlayerStats() => GameManger.instance.SaveData(playerStats, SAVE_FILE_NAME);

    public void LoadPlayerStats()
    {
        GameManger.instance.LoadData(playerStats, SAVE_FILE_NAME);
    }
}
