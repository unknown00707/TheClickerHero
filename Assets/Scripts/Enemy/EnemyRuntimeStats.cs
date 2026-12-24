using System;
using UnityEngine;

[Serializable]
public class EnemyRuntimeStats
{
    public float maxHp;
    public float attackPower;
    public float moveSpeed;
    public int coinDrop;
    public int clickDrop;

    // SO 기본 스탯 + 스테이지 난이도 배율 + 등급/유물 배율을 합산하여 실제 전투 스탯 초기화
    public void Init(EnemyDataSo baseData, float difficultyMult, float gradeMult, float rewardMult = 1f)
    {
        float combatMult = difficultyMult * gradeMult;

        maxHp = baseData.maxHp * combatMult;
        attackPower = baseData.attackPower * combatMult;
        moveSpeed = baseData.moveSpeed;
        coinDrop = Mathf.RoundToInt(baseData.coinDrop * difficultyMult * rewardMult);
        clickDrop = Mathf.RoundToInt(baseData.clickDrop * difficultyMult * rewardMult);
    }

    // 전투 중 일시적 버프/디버프 적용 (예: 최종 보스 2페이즈 광폭화)
    public void ApplyTempModifier(float hpMult, float atkMult, float speedMult)
    {
        maxHp *= hpMult;
        attackPower *= atkMult;
        moveSpeed *= speedMult;
    }
}
