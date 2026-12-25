using System.Collections;
using UnityEngine;

public class BossSummonSkill : BossSkillBase
{
    [Header("Summon Settings")]
    public int summonMinionId = 0;
    public int summonCount = 2;
    public float spawnRadius = 2.5f;

    protected override IEnumerator ExecuteSkillRoutine(MiddleBoss boss)
    {
        // 소환 영창 모션 후 소환 프레임 이벤트 대기
        yield return new WaitUntil(() => isActionTriggered || boss.isDead);
        if (boss.isDead) yield break;

        for (int i = 0; i < summonCount; i++)
        {
            float angle = (360f / summonCount) * i * Mathf.Deg2Rad;
            Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * spawnRadius;
            boss.enemyManager.SpawnMinionForBoss(summonMinionId, (Vector2)boss.enemyTransform.position + offset);
        }

        yield return new WaitUntil(() => isAnimFinished || boss.isDead);
    }

    protected override void OnDrawGizmosSelected()
    {
        base.OnDrawGizmosSelected();
        if (!showGizmo) return;

        // 쫄몹 소환 반경을 노란색 원으로 표시
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, spawnRadius);
    }
}
