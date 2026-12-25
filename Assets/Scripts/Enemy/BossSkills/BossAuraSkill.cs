using System.Collections;
using UnityEngine;

public class BossAuraSkill : BossSkillBase
{
    [Header("Aura Settings")]
    public int auraCount = 5;
    public float spreadAngle = 60f;
    public float auraSpeed = 8f;
    public float auraDuration = 3f;
    public float damageMultiplier = 1.2f;

    protected override IEnumerator ExecuteSkillRoutine(MiddleBoss boss)
    {
        // 애니메이션에서 발사 프레임(OnBossSkillActionEvent)이 올 때까지 대기
        yield return new WaitUntil(() => isActionTriggered || boss.isDead);
        if (boss.isDead) yield break;

        boss.FireBossAuraPublic(auraCount, spreadAngle, auraSpeed, auraDuration, damageMultiplier);

        // 마무리 모션(OnBossSkillEndEvent)이 끝날 때까지 대기
        yield return new WaitUntil(() => isAnimFinished || boss.isDead);
    }
}
