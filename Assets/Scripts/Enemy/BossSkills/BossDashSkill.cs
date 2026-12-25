using System.Collections;
using UnityEngine;

public class BossDashSkill : BossSkillBase
{
    [Header("Dash Settings")]
    public float dashSpeed = 15f;
    public float dashDuration = 0.4f;
    public float damageMultiplier = 1.5f;

    protected override IEnumerator ExecuteSkillRoutine(MiddleBoss boss)
    {
        // 1. 기 모으는 애니메이션이 끝나고 실제 돌진 프레임 이벤트가 올 때까지 대기
        Vector2 dashDir = boss.DirToPlayer == Vector2.zero ? Vector2.down : boss.DirToPlayer;
        yield return new WaitUntil(() => isActionTriggered || boss.isDead);
        if (boss.isDead) yield break;

        // 2. 돌진 실행 및 실시간 충돌 판정
        boss.UnfreezePosPublic();
        float elapsed = 0f;
        bool hasHitPlayer = false;

        while (elapsed < dashDuration)
        {
            if (boss.isDead) break;

            boss.enemyRigidbody.linearVelocity = dashDir * dashSpeed;

            if (!hasHitPlayer && boss.hitboxCollider != null)
            {
                Collider2D hit = Physics2D.OverlapBox(
                    boss.hitboxCollider.bounds.center,
                    boss.hitboxCollider.bounds.size,
                    0f,
                    boss.PlayerLayer
                );

                if (hit != null)
                {
                    hasHitPlayer = true;
                    DamageInfo info = new()
                    {
                        damage = boss.runtimeStats.attackPower * damageMultiplier,
                        type = AttackType.Melee
                    };
                    boss.playerHealth.TakeDamage(info);
                }
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        boss.enemyRigidbody.linearVelocity = Vector2.zero;
        boss.FreezePosPublic();

        // 3. 돌진 후 브레이크 모션이 끝날 때까지 대기
        yield return new WaitUntil(() => isAnimFinished || boss.isDead);
    }

    protected override void OnDrawGizmosSelected()
    {
        base.OnDrawGizmosSelected();
        if (!showGizmo) return;

        // 예상 돌진 거리(속도 * 시간)를 파란색 선으로 표시
        Gizmos.color = Color.cyan;
        float dashDist = dashSpeed * dashDuration;
        Gizmos.DrawLine(transform.position, transform.position + Vector3.right * dashDist);
    }
}
