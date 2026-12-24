using System.Collections;
using UnityEngine;

public abstract class BossSkillBase : MonoBehaviour
{
    [Header("Skill Basic Info")]
    public string skillName = "보스 스킬";
    public float cooldown = 5f;
    public float skillRange = 6f;
    [Range(1, 2)] public int minPhase = 1; // 1이면 1페이즈부터 사용, 2면 2페이즈 광폭화 때만 해금!

    protected float lastUsedTime = -999f;

    // 지금 이 스킬을 쓸 수 있는 상태인지 체크 (쿨타임 + 사거리 + 페이즈 조건)
    public bool CanUseSkill(float distanceToPlayer, int currentPhase)
    {
        if (currentPhase < minPhase) return false;
        if (Time.time < lastUsedTime + cooldown) return false;
        if (distanceToPlayer > skillRange) return false;
        return true;
    }

    public void StartSkill(MiddleBoss boss)
    {
        lastUsedTime = Time.time;
        StartCoroutine(ExecuteSkillRoutine(boss));
    }

    // ★ 각 스킬(돌진, 탄막, 소환 등)이 자신만의 연출과 공격을 구현할 코루틴
    protected abstract IEnumerator ExecuteSkillRoutine(MiddleBoss boss);
}
