using System.Collections;
using UnityEngine;

public abstract class BossSkillBase : MonoBehaviour
{
    [Header("Skill Basic Info")]
    public string skillName = "보스 스킬";
    public string animTriggerName = "Skill1"; // 베이스 애니메이터 트리거 이름
    public float cooldown = 6f;
    public float skillRange = 6f;
    [Range(1, 5)] public int minPhase = 1; // 높을수록 최우선 사용

    [Header("Scene View Gizmo")]
    public bool showGizmo = true;
    public Color gizmoColor = new Color(1f, 0.5f, 0f, 0.35f);

    protected float lastUsedTime = -999f;
    protected bool isActionTriggered = false;
    protected bool isAnimFinished = false;

    protected virtual void OnEnable()
    {
        lastUsedTime = -999f;
    }

    public virtual bool CanUseSkill(float distanceToPlayer, int currentPhase)
    {
        if (currentPhase < minPhase) return false;
        if (Time.time < lastUsedTime + cooldown) return false;
        if (distanceToPlayer > skillRange) return false;
        return true;
    }

    public void StartSkill(MiddleBoss boss)
    {
        lastUsedTime = Time.time;
        isActionTriggered = false;
        isAnimFinished = false;
        boss.SetCurrentActiveSkill(this);
        StartCoroutine(SkillWrapperRoutine(boss));
    }

    // 애니메이션 클립에서 호출할 이벤트 수신기
    public void TriggerSkillAction() => isActionTriggered = true;
    public void FinishSkillAnimation() => isAnimFinished = true;

    private IEnumerator SkillWrapperRoutine(MiddleBoss boss)
    {
        boss.SetAttackingState(true);
        boss.FreezePosPublic();

        if (!string.IsNullOrEmpty(animTriggerName))
            boss.animator.SetTrigger(animTriggerName);

        yield return StartCoroutine(ExecuteSkillRoutine(boss));

        boss.UnfreezePosPublic();
        boss.SetAttackingState(false);
        boss.SetCurrentActiveSkill(null);
        boss.SetRandomSkillRestCooldown(); // ★ 스킬 종료 후 3~5초 랜덤 휴식!
    }

    protected abstract IEnumerator ExecuteSkillRoutine(MiddleBoss boss);

    // 씬 뷰에서 스킬 사거리 및 판정 영역 시각화
    protected virtual void OnDrawGizmosSelected()
    {
        if (!showGizmo) return;
        Gizmos.color = gizmoColor;
        Gizmos.DrawWireSphere(transform.position, skillRange);
    }
}
