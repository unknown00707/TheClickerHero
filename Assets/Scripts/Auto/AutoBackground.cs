using UnityEngine;

public class AutoBackground : MonoBehaviour
{
    [Header("Data")]
    public int Id; // 검사용
    public SpriteRenderer spriteRenderer;
    public AutoBackground secondSelf;
    private Vector3 startPos;
    private Vector3 endPos;
    private float moveSpeed; // 이동 속도

    private bool isSetReady;
    private bool isSecond;

    void Awake()
    {
        isSecond = secondSelf == this;
    }
    // Update is called once per frame  
    void Update()
    {
        if(transform.position.x > endPos.x)
        {
            transform.position = startPos;
            
        }
        if(isSetReady)
            transform.position += moveSpeed * Time.deltaTime * Vector3.right;
    }

    public void SetMoveSpeed(float speed)
    {
        moveSpeed = speed;
        if(!isSecond)
            secondSelf.SetMoveSpeed(speed);
    }

    public void SetNewSprite(Sprite newSptire)
    {
        spriteRenderer.sprite = newSptire;
        if(!isSecond)
            secondSelf.SetNewSprite(newSptire);
    }
    public void SetActivate(bool isAct)
    {
        gameObject.SetActive(isAct);
        if(!isSecond)
            secondSelf.gameObject.SetActive(isAct);
    }
    public void InitPos(Vector3 start, Vector3 end, float offsetx, bool isInit = false)
    {
        startPos = start;
        endPos = end;
        if(!isSecond)
            secondSelf.InitPos(start, end, offsetx, isInit);

        if (isInit)
        {
            transform.position = new (start.x + offsetx, start.y, start.z);
            if(isSecond)
                transform.position = start;
        }
    }

    public void SetReady(bool ready)
    {
        isSetReady = ready;
        if(!isSecond)
            secondSelf.SetReady(ready);
    }

    public void SetNewSpriteSmooth(Sprite newSprite, float fadeDuration = 0.25f)
    {
        StopAllCoroutines();
        StartCoroutine(CrossFadeRoutine(newSprite, fadeDuration));
        if (!isSecond && secondSelf != null)
            secondSelf.SetNewSpriteSmooth(newSprite, fadeDuration);
    }

    private System.Collections.IEnumerator CrossFadeRoutine(Sprite newSprite, float duration)
    {
        float half = duration * 0.5f;
        Color c = spriteRenderer.color;

        for (float t = 0; t < half; t += Time.unscaledDeltaTime)
        {
            c.a = Mathf.Lerp(1f, 0.2f, t / half);
            spriteRenderer.color = c;
            yield return null;
        }

        spriteRenderer.sprite = newSprite;

        for (float t = 0; t < half; t += Time.unscaledDeltaTime)
        {
            c.a = Mathf.Lerp(0.2f, 1f, t / half);
            spriteRenderer.color = c;
            yield return null;
        }

        c.a = 1f;
        spriteRenderer.color = c;
    }
}
