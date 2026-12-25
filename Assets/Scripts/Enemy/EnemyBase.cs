using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(BoxCollider2D))]
public abstract class EnemyBase : Entity
{
    [Header("Basic Settings")]
    public EnemyManager enemyManager;
    public DungeonManager dungeonManager;
    public Transform enemyTransform;
    public Rigidbody2D enemyRigidbody;
    public Transform playerTransform;
    public PlayerHealth playerHealth;
    public SpriteRenderer spriteRenderer;
    public Animator animator;
    public BoxCollider2D groundCol2D;
    public BoxCollider2D hitboxCollider;
    public Transform auraSpawnTransform; // 없으면 spriteRenderer.bounds.center 자동 사용
    public ScreenEffectManager screenEffectManager;

    [Header("Data & Runtime Stats")]
    [SerializeField] protected EnemyDataSo baseData;
    public EnemyRuntimeStats runtimeStats = new();

    [Header("State & Direction")]
    [SerializeField] protected bool isAttacking = false;
    protected float basicAttackCoolTime = 0f;
    protected Vector2 vectorToPlayer = new();
    protected Vector2 dirToPlayer = new();
    [SerializeField] protected LayerMask playerLayer;

    [Header("Animation & Death")]
    public float deadTime = 1.5f;
    protected Coroutine trackCoroutine;
    protected static readonly int AttackHash = Animator.StringToHash("Attack");
    protected static readonly int YHash = Animator.StringToHash("y");
    protected static readonly int XHash = Animator.StringToHash("x");
    private static readonly WaitForSeconds _waitForSeconds0_1 = new(0.1f);

    public LayerMask PlayerLayer => playerLayer;
    public Vector2 DirToPlayer => dirToPlayer;
    public Vector2 VectorToPlayer => vectorToPlayer;

    // 1. 공통 SO 동기화 (잡몹, 보스 공통)
    public virtual void SynchronizeBySo(EnemyDataSo data)
    {
        baseData = data;
        if (baseData == null) return;

        spriteRenderer.sprite = baseData.enemySprite;
        animator.runtimeAnimatorController = baseData.enemyAnimatorOverride;
        hitboxCollider.size = baseData.hitboxSize;
        hitboxCollider.offset = baseData.hitboxOffset;
        groundCol2D.size = baseData.groundSize;
        groundCol2D.offset = baseData.groundOffset;
        transform.localPosition = new Vector3(0f, baseData.transformOffset, 0f);
    }

    public virtual void InitRuntimeStats(EnemyDataSo data, float difficultyMult, float gradeMult, float rewardMult = 1f)
    {
        runtimeStats.Init(data, difficultyMult, gradeMult, rewardMult);
        HealthInit(runtimeStats.maxHp);
    }

    // 2. 공통 기본 추적 및 기본 공격 루틴
    protected virtual void FixedUpdate()
    {
        if (baseData == null || isDead || isAttacking) return;

        // 보스라면 여기서 스킬 먼저 체크 (자식에서 오버라이드)
        if (TryExecuteSpecialAction()) return;

        if (vectorToPlayer.magnitude > baseData.attackRange || Time.time < basicAttackCoolTime)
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

    // 잡몹은 false 반환, 보스는 스킬 발동 시 true 반환
    protected virtual bool TryExecuteSpecialAction() => false;

    // 3. 공통 애니메이션 이벤트 (근접 타격 / 원거리 오라 / 공격 종료)
    public virtual void OnAttackHitTrigger()
    {
        if (isDead || spriteRenderer == null || baseData == null) return;

        CalculateAttackBox(out Vector2 attackPos, out Vector2 boxSize, out Vector2 direction);
        RaycastHit2D hit = Physics2D.BoxCast(attackPos, boxSize, 0f, direction, 0.01f, playerLayer);

        if (hit.collider != null)
        {
            playerHealth.TakeDamage(new DamageInfo
            {
                damage = runtimeStats.attackPower,
                type = AttackType.Melee
            });
        }
    }

    public virtual void OnRangedAttack()
    {
        if (isDead || baseData == null || baseData.auraPrefab == null) return;
        FireAura(baseData.auraCount, baseData.auraSpreadAngle, baseData.auraSpeed, baseData.auraDuration, baseData.auraDamageToAttackMultipule);
    }

    public void FireAura(int count, float spreadAngle, float speed, float duration, float damageMult)
    {
        if (isDead || baseData == null || baseData.auraPrefab == null) return;

        Vector2 spawnPos = auraSpawnTransform != null ? (Vector2)auraSpawnTransform.position : (Vector2)spriteRenderer.bounds.center;
        float totalDamage = runtimeStats.attackPower * damageMult;

        AuraManager.Instance.FireSpreadAura(
            baseData.auraPrefab, spawnPos, dirToPlayer,
            count, spreadAngle, totalDamage, speed, duration, false
        );
    }

    public virtual void OnAttackAnimationEnd()
    {
        UnfreezePos();
        if (baseData != null)
            basicAttackCoolTime = Time.time + baseData.attackCooldown;
        isAttacking = false;
    }

    // 4. 공통 사망 처리
    public override void Die()
    {
        if (isDead) return;
        isDead = true;

        FreezePos();
        isAttacking = false;
        groundCol2D.enabled = false;
        animator.enabled = false;
        spriteRenderer.sortingOrder = -10;
        if (baseData != null && baseData.deadSprite != null)
            spriteRenderer.sprite = baseData.deadSprite;

        GrantDeathRewards();
        dungeonManager.AddEnemyDieCount();

        if (RelicManager.Instance != null && baseData != null)
            RelicManager.Instance.TryDropRandomRelic(baseData.enemyGrade != EnemyGrade.Common);

        enemyManager.OnEnemyDead(this, true);
    }

    protected virtual void GrantDeathRewards()
    {
        dungeonManager.AddCoinAndClickByEnemy(runtimeStats.clickDrop, false);
        dungeonManager.AddCoinAndClickByEnemy(runtimeStats.coinDrop, true);
    }

    // (기존 FreezePos, UnfreezePos, DisableSelf, UpdateTargetDirectionRoutine, OnEnable, OnDisable 동일)
    protected void FreezePos()
    {
        enemyRigidbody.linearVelocity = Vector2.zero;
        enemyRigidbody.constraints = RigidbodyConstraints2D.FreezePosition | RigidbodyConstraints2D.FreezeRotation;
    }

    protected void UnfreezePos()
    {
        enemyRigidbody.constraints = RigidbodyConstraints2D.FreezeRotation;
    }

    public void DisableSelf() => enemyTransform.gameObject.SetActive(false);

    protected IEnumerator UpdateTargetDirectionRoutine()
    {
        yield return null;
        yield return null;

        while (true)
        {
            if (playerTransform != null && spriteRenderer != null && !isAttacking)
            {
                Vector2 enemyCenter = spriteRenderer.bounds.center;
                Vector2 playerCenter = (Vector2)playerTransform.position + new Vector2(0f, 0.5f);

                vectorToPlayer = playerCenter - enemyCenter;
                float finalX = Mathf.Abs(vectorToPlayer.x) > Mathf.Abs(vectorToPlayer.y) ? (vectorToPlayer.x > 0 ? 1f : -1f) : 0f;
                float finalY = Mathf.Abs(vectorToPlayer.x) > Mathf.Abs(vectorToPlayer.y) ? 0f : (vectorToPlayer.y > 0 ? 1f : -1f);

                animator.SetFloat(XHash, finalX);
                animator.SetFloat(YHash, finalY);
                dirToPlayer = new Vector2(finalX, finalY);
            }
            yield return _waitForSeconds0_1;
        }
    }

    protected virtual void OnEnable()
    {
        isDead = false;
        isAttacking = false;
        basicAttackCoolTime = 0f;
        if (groundCol2D != null) groundCol2D.enabled = true;
        if (animator != null) animator.enabled = true;
        if (spriteRenderer != null) spriteRenderer.sortingOrder = 0;

        UnfreezePos();
        if (trackCoroutine != null) StopCoroutine(trackCoroutine);
        trackCoroutine = StartCoroutine(UpdateTargetDirectionRoutine());
    }

    protected virtual void OnDisable()
    {
        if (trackCoroutine != null)
        {
            StopCoroutine(trackCoroutine);
            trackCoroutine = null;
        }
    }

    // 5. 공통 씬 뷰 기즈모 (발 기준선 + 근접 공격 범위 + 사거리)
    protected void CalculateAttackBox(out Vector2 finalAttackPos, out Vector2 finalHitboxSize, out Vector2 direction)
    {
        Vector2 centerPos = spriteRenderer.bounds.center;
        finalAttackPos = centerPos;

        direction = dirToPlayer == Vector2.zero ? Vector2.down : dirToPlayer.normalized;
        if (Mathf.Abs(direction.x) > Mathf.Abs(direction.y))
            direction = new Vector2(Mathf.Sign(direction.x), 0f);
        else
            direction = new Vector2(0f, Mathf.Sign(direction.y));

        if (Mathf.Abs(direction.y) > Mathf.Abs(direction.x))
        {
            finalHitboxSize = new Vector2(baseData.attackBoxSize.y, baseData.attackBoxSize.x);
            finalAttackPos.y += direction.y * baseData.attackOffsetPos;
        }
        else
        {
            finalHitboxSize = new Vector2(baseData.attackBoxSize.x, baseData.attackBoxSize.y);
            finalAttackPos.x += direction.x * baseData.attackOffsetPos;
        }
    }

    protected virtual void OnDrawGizmosSelected()
    {
        if (baseData == null || spriteRenderer == null) return;

        // 발 위치 기준선 (초록색 - transformOffset 조절용)
        Gizmos.color = Color.green;
        Vector3 footPos = transform.parent != null ? transform.parent.position : transform.position;
        Gizmos.DrawLine(footPos + Vector3.left * 0.8f, footPos + Vector3.right * 0.8f);

        // 공격 박스 (빨간색)
        CalculateAttackBox(out Vector2 finalAttackPos, out Vector2 finalHitboxSize, out Vector2 direction);
        Gizmos.DrawLine(spriteRenderer.bounds.center, (Vector2)spriteRenderer.bounds.center + direction * baseData.attackRange);

        Gizmos.color = new Color(1f, 0f, 0f, 0.3f);
        Gizmos.DrawCube(finalAttackPos, finalHitboxSize);
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(finalAttackPos, finalHitboxSize);
    }
}

