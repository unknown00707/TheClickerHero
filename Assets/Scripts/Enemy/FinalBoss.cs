using UnityEngine;

public class FinalBoss : MiddleBoss
{
    [Header("Final Boss Specific")]
    [SerializeField] private int summonMinionId = 0;

    public override void TakeDamage(DamageInfo info)
    {
        base.TakeDamage(info);

        // 체력이 설정된 비율(예: 50%) 이하로 떨어지면 2페이즈 진입!
        if (!isDead && currentPhase == 1 && currentHealth <= maxHealth * bossData.phase2HpRatio)
        {
            EnterPhase2();
        }
    }

    private void EnterPhase2()
    {
        currentPhase = 2; // ★ 이제 minPhase = 2인 필살기 스킬 부품들이 자동 해금됨!
        runtimeStats.ApplyTempModifier(1f, 1.3f, 1.2f); // 공격력 30%, 이속 20% 광폭화!

        // 부하 몬스터 2마리 소환
        enemyManager.SpawnMinionForBoss(summonMinionId, (Vector2)enemyTransform.position + Vector2.left * 2f);
        enemyManager.SpawnMinionForBoss(summonMinionId, (Vector2)enemyTransform.position + Vector2.right * 2f);
    }

    public override void Die()
    {
        base.Die(); // MiddleBoss의 기본 사망 & 보상 처리 실행

        // 초회 클리어 전용 유물 확정 지급 (이미 보유 중이면 UnlockRelicById 내부에서 자동 무시됨)
        if (bossData.firstClearRelicId >= 0)
        {
            if (RelicManager.Instance != null)
                RelicManager.Instance.UnlockRelicById(bossData.firstClearRelicId);
        }
    }
}
