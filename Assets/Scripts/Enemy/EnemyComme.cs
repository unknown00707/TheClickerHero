using UnityEngine;

public class EnemyComme : EnemyBase
{
    [Header("Common Enemy Specific")]
    public Transform auraSpwanTransform;
    [SerializeField] private EnemyDataSo enemyData;
    private float attackCoolTime = 0;

    void FixedUpdate()
    {
        if (enemyData == null || isDead || isAttacking) return;

        if (vectorToPlayer.magnitude > enemyData.attackRange || Time.time < attackCoolTime)
        {
            // ★ 이동 속도는 runtimeStats에서 가져옴
            enemyRigidbody.linearVelocity = runtimeStats.moveSpeed * vectorToPlayer.normalized;
        }
        else
        {
            AttackSign();
        }
    }

    void AttackSign()
    {
        if (Time.time < attackCoolTime || isAttacking) return;

        isAttacking = true;
        FreezePos();
        animator.SetTrigger(AttackHash);
    }

    public void OnAttackHitTrigger()
    {
        if (spriteRenderer == null) return;

        Vector2 centerPos = spriteRenderer.bounds.center;
        Vector2 finalHitboxSize;
        Vector2 finalAttackPos = centerPos;

        Vector2 direction = dirToPlayer == Vector2.zero ? Vector2.down : dirToPlayer.normalized;
        if (Mathf.Abs(direction.x) > Mathf.Abs(direction.y))
            direction = new Vector2(Mathf.Sign(direction.x), 0f);
        else
            direction = new Vector2(0f, Mathf.Sign(direction.y));

        if (Mathf.Abs(direction.y) > Mathf.Abs(direction.x))
        {
            finalHitboxSize = new Vector2(enemyData.attackBoxSize.y, enemyData.attackBoxSize.x);
            finalAttackPos.y += direction.y * enemyData.attackOffsetPos;
        }
        else
        {
            finalHitboxSize = new Vector2(enemyData.attackBoxSize.x, enemyData.attackBoxSize.y);
            finalAttackPos.x += direction.x * enemyData.attackOffsetPos;
        }

        RaycastHit2D hit = Physics2D.BoxCast(finalAttackPos, finalHitboxSize, 0f, direction, 0.01f, playerLayer);

        if (hit.collider != null)
        {
            DamageInfo damageInfo = new()
            {
                damage = runtimeStats.attackPower, // ★ 배율이 적용된 공격력 사용!
                type = AttackType.Melee
            };
            playerHealth.TakeDamage(damageInfo);
        }
    }

    public void OnRangedAttack()
    {
        if (isDead) return;

        // ★ 배율이 적용된 공격력 기준 오라 데미지 계산!
        float totalDamage = runtimeStats.attackPower * enemyData.auraDamageToAttackMultipule;
        AuraManager.Instance.FireSpreadAura(
            enemyData.auraPrefab,
            auraSpwanTransform.position,
            dirToPlayer,
            enemyData.auraCount,
            enemyData.auraSpreadAngle,
            totalDamage,
            enemyData.auraSpeed,
            enemyData.auraDuration,
            false
        );
    }

    public void OnAttackAnimationEnd()
    {
        UnfreezePos();
        attackCoolTime = Time.time + enemyData.attackCooldown;
        isAttacking = false;
    }

    public override void SynchronizeBySo(EnemyDataSo data)
    {
        enemyData = data;
        spriteRenderer.sprite = enemyData.enemySprite;
        // (참고: 체력 초기화는 EnemyManager가 InitRuntimeStats를 호출할 때 자동 세팅됩니다)
        animator.runtimeAnimatorController = enemyData.enemyAnimatorOverride;
        hitboxCollider.size = enemyData.hitboxSize;
        hitboxCollider.offset = enemyData.hitboxOffset;
        groundCol2D.size = enemyData.groundSize;
        groundCol2D.offset = enemyData.groundOffset;
        transform.localPosition = new Vector3(0f, enemyData.transformOffset, 0f);
    }

    public override void Die()
    {
        isDead = true;
        FreezePos();
        isAttacking = false;
        groundCol2D.enabled = false;
        animator.enabled = false;
        spriteRenderer.sortingOrder = -10;
        spriteRenderer.sprite = enemyData.deadSprite;

        // ★ 배율이 적용된 보상(runtimeStats) 지급!
        dungeonManager.AddCoinAndClickByEnemy(runtimeStats.clickDrop, false);
        if (dungeonManager.RollRareResourceDrop())
        {
            dungeonManager.AddCoinAndClickByEnemy(runtimeStats.coinDrop, true);
        }
        dungeonManager.AddEnemyDieCount();

        if (RelicManager.Instance != null)
            RelicManager.Instance.TryDropRandomRelic(enemyData.enemyGrade != EnemyGrade.Common);

        enemyManager.OnEnemyDead(this, isDead);
        Invoke(nameof(DisableSelf), deadTime);
    }

    private void OnDrawGizmos()
    {
        if (enemyData == null || spriteRenderer == null) return;

        Vector2 direction = dirToPlayer == Vector2.zero ? Vector2.down : dirToPlayer.normalized;
        if (Mathf.Abs(direction.x) > Mathf.Abs(direction.y))
            direction = new Vector2(Mathf.Sign(direction.x), 0f);
        else
            direction = new Vector2(0f, Mathf.Sign(direction.y));

        Vector2 centerPos = spriteRenderer.bounds.center;
        Vector2 finalHitboxSize;
        Vector2 finalAttackPos = centerPos;

        if (Mathf.Abs(direction.y) > Mathf.Abs(direction.x))
        {
            finalHitboxSize = new Vector2(enemyData.attackBoxSize.y, enemyData.attackBoxSize.x);
            finalAttackPos.y += direction.y * enemyData.attackOffsetPos;
        }
        else
        {
            finalHitboxSize = new Vector2(enemyData.attackBoxSize.x, enemyData.attackBoxSize.y);
            finalAttackPos.x += direction.x * enemyData.attackOffsetPos;
        }

        Gizmos.color = Color.green;
        Gizmos.DrawLine(centerPos, centerPos + (direction * enemyData.attackRange));

        Vector2 castCenterPos = finalAttackPos + (direction * 0.005f);
        Gizmos.color = new Color(1f, 0f, 0f, 0.3f);
        Gizmos.DrawCube(castCenterPos, finalHitboxSize);
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(castCenterPos, finalHitboxSize);
    }
}
