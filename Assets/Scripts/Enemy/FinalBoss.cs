using UnityEngine;

public class FinalBoss : MiddleBoss
{
    public override void TakeDamage(DamageInfo info)
    {
        base.TakeDamage(info);
        if (isDead || BossData == null) return;

        CheckPhaseTransition();
    }

    private void CheckPhaseTransition()
    {
        // currentPhase가 1이면 phaseConfigs[0] 검사 (2페이즈 진입 조건)
        screenEffectManager.ShakeCamera();
        
        int configIndex = currentPhase - 1;
        if (configIndex < BossData.phaseConfigs.Count)
        {
            BossPhaseConfig nextConfig = BossData.phaseConfigs[configIndex];
            if (currentHealth <= maxHealth * nextConfig.triggerHpRatio)
            {
                currentPhase++;
                runtimeStats.ApplyTempModifier(1f, nextConfig.attackMultiplier, nextConfig.speedMultiplier);
                nextSkillAvailableTime = Time.time; // 페이즈 전환 즉시 필살기를 쓸 수 있게 휴식 초기화!
                TestLogger.Log($"{ColorPalette.Epic}[보스 페이즈 {currentPhase} 돌입]{ColorPalette.End} {BossData.enemyName}");
            }
        }
    }

    public override void Die()
    {
        base.Die();

        if (BossData != null && BossData.firstClearRelicId >= 0)
        {
            if (RelicManager.Instance != null)
                RelicManager.Instance.UnlockRelicById(BossData.firstClearRelicId);
        }
    }
}
