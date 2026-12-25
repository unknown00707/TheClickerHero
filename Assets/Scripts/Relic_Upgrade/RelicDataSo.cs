using UnityEngine;

public enum RelicEffectType
{
    // 1. 개별 스탯 강화 (해당 Stat의 relicMultiplier / relicFlat에 적용)
    PlayerAttackPercent,      // 공격력 % 증가 (예: 50 -> +50%)
    PlayerHealthPercent,      // 체력 % 증가
    PlayerDefensePercent,     // 방어력 % 증가
    PlayerCritChanceAdd,      // 치명타 확률 + 증가 (예: 5 -> +5%)
    PlayerCritDamagePercent,  // 치명타 데미지 % 증가
    PlayerClickPercent,       // 클릭 보상 % 증가
    PlayerSpeedPercent,       // 이동 속도 % 증가
    RareGoodsProbAdd,         // 유물/희귀 드롭 확률 + 증가 (예: 1 -> +1%)

    // 2. 전체/특수 보너스 (PlayerStasData의 benefitEffect, reincarnationBonus에 적용)
    AllBenefitPercent,        // 모든 능력치(이로운 효과) % 증가
    ReincarnationBonusAdd,    // 환생 보너스 % 증가

    // 3. 몬스터 & 던전 환경 제어 (EnemyManager 배율에 적용)
    CommonEnemyWeaken,        // 잡몹 약화 % (예: 10 -> 잡몹 스탯 10% 감소)
    BossEnemyWeaken,          // 보스 약화 % (예: 10 -> 보스 스탯 10% 감소)
    EnemyRewardPercent        // 몬스터 코인/클릭 드롭량 % 증가
}

[CreateAssetMenu(fileName = "RelicData", menuName = "GameData/Relic")]
public class RelicDataSo : ScriptableObject
{
    [Header("기본 정보")]
    public int relicId;              // 고유 ID (0, 1, 2... 중복 불가!)
    public string relicName;
    [TextArea] public string description;
    public Sprite icon;

    [Header("획득 조건")]
    [Tooltip("체크하면 일반 드롭 풀에서 제외되며, 최종 보스 초회 클리어 등 특수 조건으로만 획득합니다.")]
    public bool isBossExclusive = false;
    [Tooltip("보스 전용 유물일 경우 전시될 제단 번호 (0 ~ 9, 일반 유물은 -1)")]
    public int altarSlotIndex = -1;

    [Header("유물 효과")]
    public RelicEffectType effectType;
    public float effectValue;        // 직관적인 퍼센트 숫자 그대로 입력 (예: 50%면 50)

    private void OnValidate()
    {
        if (!isBossExclusive)
            altarSlotIndex = -1;
    }
}
