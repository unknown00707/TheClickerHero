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

    [Header("Runtime Stats")]
    public EnemyRuntimeStats runtimeStats = new(); // ★ 추가된 런타임 스탯!

    [Header("State & Direction")]
    [SerializeField] protected bool isAttacking = false;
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

    public abstract void SynchronizeBySo(EnemyDataSo data);

    // ★ 외부(EnemyManager)에서 배율을 적용해 스탯을 초기화할 때 부르는 공통 함수
    public virtual void InitRuntimeStats(EnemyDataSo data, float difficultyMult, float gradeMult, float rewardMult = 1f)
    {
        runtimeStats.Init(data, difficultyMult, gradeMult, rewardMult);
        HealthInit(runtimeStats.maxHp); // 배율이 적용된 최종 체력으로 세팅!
    }

    protected void FreezePos()
    {
        enemyRigidbody.linearVelocity = Vector2.zero;
        enemyRigidbody.constraints = RigidbodyConstraints2D.FreezePosition | RigidbodyConstraints2D.FreezeRotation;
    }

    protected void UnfreezePos()
    {
        enemyRigidbody.constraints = RigidbodyConstraints2D.FreezeRotation;
    }

    public void DisableSelf()
    {
        enemyTransform.gameObject.SetActive(false);
    }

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
                float finalX;
                float finalY;

                if (Mathf.Abs(vectorToPlayer.x) > Mathf.Abs(vectorToPlayer.y))
                {
                    finalX = vectorToPlayer.x > 0 ? 1f : -1f;
                    finalY = 0f;
                }
                else
                {
                    finalX = 0f;
                    finalY = vectorToPlayer.y > 0 ? 1f : -1f;
                }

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
}
