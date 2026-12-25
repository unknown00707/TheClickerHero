using System.Collections;
using UnityEngine;

public class EnemyAuto : MonoBehaviour
{
    [Header("Manager")]
    public AutoManager autoManager;
    [Header("Components")]
    public SpriteRenderer spriteRenderer;
    public Animator animator;
    public Transform enemyTransform;

    private Sprite deadSprite;
    private float moveSpeed = 0f;
    private float timeToDie = 0f;
    private float animeSpeed = 1f;
    private Coroutine myCoroutine;

    private static readonly int YHash = Animator.StringToHash("y");
    private static readonly int XHash = Animator.StringToHash("x");

    public void SynchronizeBySo(EnemyDataSo data, float speed, float animeSpeed, float timeToDie)
    {
        spriteRenderer.sprite = data.enemySprite;
        deadSprite = data.deadSprite;
        animator.runtimeAnimatorController = data.enemyAnimatorOverride;
        transform.localPosition = new Vector3(0f, data.transformOffset, 0f);

        this.animeSpeed = animeSpeed;
        this.moveSpeed = speed;
        this.timeToDie = timeToDie;
    }

    public void InitValues()
    {
        StopAutoEnemyCoroutine();
        enemyTransform.localPosition = Vector3.zero;
        moveSpeed = 0f;
        timeToDie = 0f;
        deadSprite = null;
        animator.runtimeAnimatorController = null;
        SetNormalStats(false, null);
    }

    void Update()
    {
        enemyTransform.Translate(moveSpeed * Time.deltaTime * Vector3.right);
    }

    public void ActiveAutoEnemySprite(bool isOpen) => spriteRenderer.enabled = isOpen;

    public void StartAutoEnemyCoroutine()
    {
        StopAutoEnemyCoroutine();
        myCoroutine = StartCoroutine(DieCoroutine(timeToDie));
    }

    IEnumerator DieCoroutine(float time)
    {
        yield return new WaitForSecondsRealtime(time);

        SetNormalStats(false, deadSprite); // 사망 스프라이트 표시

        float quarterTime = Mathf.Max(0.2f, time / 4f);
        yield return new WaitForSecondsRealtime(quarterTime);

        autoManager.ReleaseActiveEnemy();
        autoManager.ReleaseEnemy(this);
    }

    public void StopAutoEnemyCoroutine()
    {
        if (myCoroutine != null)
        {
            StopCoroutine(myCoroutine);
            myCoroutine = null;
        }
    }

    private void SetNormalStats(bool animatorEnabled, Sprite sprite)
    {
        animator.enabled = animatorEnabled;
        if (animatorEnabled)
        {
            animator.SetFloat(XHash, -1);
            animator.SetFloat(YHash, 0);
            animator.speed = animeSpeed;
        }
        spriteRenderer.sprite = sprite;
    }

    void OnEnable()
    {
        StopAutoEnemyCoroutine();
        SetNormalStats(true, null);
    }

    void OnDisable()
    {
        StopAutoEnemyCoroutine();
        SetNormalStats(false, null);
    }
}
