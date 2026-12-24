using System.Collections;
using UnityEngine;

public class BossDashSkill : BossSkillBase
{
    [Header("Dash Settings")]
    public float chargeTime = 0.5f;   // 기 모으는 시간
    public float dashSpeed = 15f;     // 돌진 속도
    public float dashDuration = 0.4f; // 돌진 시간
    public float damageMultiplier = 1.5f;

    protected override IEnumerator ExecuteSkillRoutine(MiddleBoss boss)
    {
        boss.SetAttackingState(true);
        boss.FreezePosPublic();

        // 1. 기 모으기 (방향 고정)
        Vector2 dashDir = boss.GetDirToPlayer();
        yield return new WaitForSeconds(chargeTime);

        // 2. 돌진 실행!
        boss.UnfreezePosPublic();
        boss.enemyRigidbody.linearVelocity = dashDir * dashSpeed;

        yield return new WaitForSeconds(dashDuration);

        // 3. 정지 및 공격 종료
        boss.FreezePosPublic();
        boss.UnfreezePosPublic();
        boss.SetAttackingState(false);
    }
}
