using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public struct BossPhaseConfig
{
    [Range(0f, 1f)] public float triggerHpRatio; // 예: 0.6f (체력 60% 이하 시 진입)
    public float attackMultiplier;               // 해당 페이즈 진입 시 공격력 배율 (예: 1.2)
    public float speedMultiplier;                // 해당 페이즈 진입 시 이속 배율 (예: 1.15)
}

[CreateAssetMenu(fileName = "BossData", menuName = "GameData/Boss")]
public class BossDataSo : EnemyDataSo
{
    [Header("Boss Settings")]
    public GameObject bossPrefab;
    public float skillDamageMultiplier;

    [Header("Phase Settings (2페이즈부터 순서대로 등록)")]
    public List<BossPhaseConfig> phaseConfigs = new();


    [Header("First Clear Reward")]
    public int firstClearRelicId = -1; // -1이면 없음, 0 이상이면 해당 ID 유물 초회 확정 지급
}
