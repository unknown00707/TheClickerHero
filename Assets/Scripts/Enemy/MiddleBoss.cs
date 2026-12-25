using System.Collections.Generic;
using UnityEngine;

public class MiddleBoss : EnemyBase
{
    [Header("Boss Data & Skills")]
    [SerializeField] protected BossDataSo bossData;
    [SerializeField] protected List<BossSkillBase> bossSkills = new(); // 장착된 스킬 부품들
    protected int currentPhase = 1;
    protected float basicAttackCoolTime = 0f;

    protected override void OnEnable()
    {
        base.OnEnable();
        currentPhase = 1;

        // 인스펙터에서 따로 안 넣었어도 같은 오브젝트에 붙은 스킬 부품을 자동 수집!
        if (bossSkills.Count == 0)
            GetComponents(bossSkills);

        PlayBossIntro();
    }

    protected virtual void PlayBossIntro()
    {
        TestLogger.Log($"{ColorPalette.Epic}[보스 등장]{ColorPalette.End} {bossData.enemyName}");
    }

    public override void SynchronizeBySo(EnemyDataSo data)
    {
        if (data is BossDataSo bData)
        {
            bossData = bData;
            spriteRenderer.sprite = bossData.enemySprite;
            animator.runtimeAnimatorController = bossData.enemyAnimatorOverride;
            hitboxCollider.size = bossData.hitboxSize;
            hitboxCollider.offset = bossData.hitboxOffset;
            groundCol2D.size = bossData.groundSize;
            groundCol2D.offset = bossData.groundOffset;
            transform.localPosition = new Vector3(0f, bossData.transformOffset, 0f);
        }
    }

    protected virtual void FixedUpdate()
    {
        if (bossData == null || isDead || isAttacking) return;

        float dist = vectorToPlayer.magnitude;

        // 1. 장착된 특수 스킬 중 지금 쓸 수 있는 스킬이 있는지 먼저 확인!
        foreach (var skill in bossSkills)
        {
            if (skill != null && skill.CanUseSkill(dist, currentPhase))
            {
                skill.StartSkill(this);
                return;
            }
        }

        // 2. 쓸 수 있는 특수 스킬이 없으면 기본 추적 및 기본 공격
        if (dist > bossData.attackRange || Time.time < basicAttackCoolTime)
        {
            enemyRigidbody.linearVelocity = runtimeStats.moveSpeed * vectorToPlayer.normalized;
        }
        else
        {
            isAttacking = true;
            FreezePos();
            animator.SetTrigger(AttackHash);
        }
    }

    public void OnBossBasicAttackEnd()
    {
        UnfreezePos();
        basicAttackCoolTime = Time.time + bossData.attackCooldown;
        isAttacking = false;
    }

    // 스킬 부품들이 호출할 수 있도록 열어둔 편의 메서드들
    public void SetAttackingState(bool state) => isAttacking = state;
    public void FreezePosPublic() => FreezePos();
    public void UnfreezePosPublic() => UnfreezePos();
    public Vector2 GetDirToPlayer() => dirToPlayer;

    public void FireBossAuraPublic(int count, float spreadAngle, float speed, float duration, float damageMult)
    {
        if (isDead || bossData.auraPrefab == null) return;

        float totalDamage = runtimeStats.attackPower * damageMult; // ★ runtimeStats 적용!
        AuraManager.Instance.FireSpreadAura(
            bossData.auraPrefab,
            spriteRenderer.bounds.center,
            dirToPlayer,
            count,
            spreadAngle,
            totalDamage,
            speed,
            duration,
            false
        );
    }

    public override void Die()
    {
        if (isDead) return;
        isDead = true;

        StopAllCoroutines(); // 진행 중이던 스킬 코루틴 즉시 중단
        FreezePos();
        isAttacking = false;
        groundCol2D.enabled = false;
        animator.enabled = false;
        spriteRenderer.sortingOrder = -10;
        if (bossData.deadSprite != null) spriteRenderer.sprite = bossData.deadSprite;

        // ★ runtimeStats 기준 보상 지급!
        dungeonManager.AddCoinAndClickByEnemy(runtimeStats.clickDrop, false);
        dungeonManager.AddCoinAndClickByEnemy(runtimeStats.coinDrop, true);
        dungeonManager.AddEnemyDieCount();
        if (RelicManager.Instance != null)
            RelicManager.Instance.TryDropRandomRelic(bossData.enemyGrade != EnemyGrade.Common);

        enemyManager.OnEnemyDead(this, true);
    }
}
