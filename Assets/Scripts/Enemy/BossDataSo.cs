using UnityEngine;

[CreateAssetMenu(fileName = "BossData", menuName = "GameData/Boss")]
public class BossDataSo : EnemyDataSo
{
    [Header("Boss Settings")]
    public GameObject bossPrefab;
    public float phase2HpRatio;
    public float skillDamageMultiplier;

    [Header("First Clear Reward")]
    public int firstClearRelicId = -1; // -1이면 없음, 0 이상이면 해당 ID 유물 초회 확정 지급
}
