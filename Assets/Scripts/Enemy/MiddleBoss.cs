using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class MiddleBoss : EnemyBase
{
    [Header("Boss Skills & Rest")]
    [SerializeField] protected List<BossSkillBase> bossSkills = new();
    [SerializeField] protected float minSkillRestTime = 3f;
    [SerializeField] protected float maxSkillRestTime = 5f;

    protected BossDataSo BossData => baseData as BossDataSo;
    protected float nextSkillAvailableTime = 0f;
    protected int currentPhase = 1;
    protected BossSkillBase currentActiveSkill;

    protected override void OnEnable()
    {
        base.OnEnable();
        currentPhase = 1;
        nextSkillAvailableTime = Time.time + Random.Range(1.5f, 3f);

        if (bossSkills.Count == 0)
            GetComponents(bossSkills);

        if (BossData != null)
            TestLogger.Log($"{ColorPalette.Epic}[보스 등장]{ColorPalette.End} {BossData.enemyName}");
    }

    // ★ EnemyBase의 FixedUpdate에서 기본 공격 전에 먼저 호출됨!
    protected override bool TryExecuteSpecialAction()
    {
        if (Time.time < nextSkillAvailableTime) return false;

        BossSkillBase nextSkill = SelectNextSkill(vectorToPlayer.magnitude);
        if (nextSkill != null)
        {
            nextSkill.StartSkill(this);
            return true; // 스킬을 썼으므로 이번 프레임 기본 이동/공격 스킵
        }
        return false;
    }

    protected virtual BossSkillBase SelectNextSkill(float dist)
    {
        var usableSkills = bossSkills
            .Where(s => s != null && s.CanUseSkill(dist, currentPhase))
            .ToList();

        if (usableSkills.Count == 0) return null;

        int highestPhase = usableSkills.Max(s => s.minPhase);
        var priorityPool = usableSkills.Where(s => s.minPhase == highestPhase).ToList();

        return priorityPool[Random.Range(0, priorityPool.Count)];
    }

    public void SetRandomSkillRestCooldown() => nextSkillAvailableTime = Time.time + Random.Range(minSkillRestTime, maxSkillRestTime);
    public void SetCurrentActiveSkill(BossSkillBase skill) => currentActiveSkill = skill;
    public void OnBossSkillActionEvent()
    {
        if (currentActiveSkill != null)
            currentActiveSkill.TriggerSkillAction();
    }

    public void OnBossSkillEndEvent()
    {
        if (currentActiveSkill != null)
            currentActiveSkill.FinishSkillAnimation();
    }

    // 스킬 부품용 공용 헬퍼
    public void SetAttackingState(bool state) => isAttacking = state;
    public void FreezePosPublic() => FreezePos();
    public void UnfreezePosPublic() => UnfreezePos();

    public void FireBossAuraPublic(int count, float spreadAngle, float speed, float duration, float damageMult)
    {
        float bossSkillMult = BossData != null ? BossData.skillDamageMultiplier : 1f;
        FireAura(count, spreadAngle, speed, duration, bossSkillMult * damageMult);
    }

    public override void Die()
    {
        StopAllCoroutines();
        foreach (var skill in bossSkills)
            if (skill != null)
                skill.StopAllCoroutines();

        base.Die();
    }
}

