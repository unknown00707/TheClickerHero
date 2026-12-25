using UnityEngine;

public class EnemyComme : EnemyBase
{
    protected override void GrantDeathRewards()
    {
        dungeonManager.AddCoinAndClickByEnemy(runtimeStats.clickDrop, false);
        // 잡몹은 확률적으로 코인 드롭
        if (dungeonManager.RollRareResourceDrop())
        {
            dungeonManager.AddCoinAndClickByEnemy(runtimeStats.coinDrop, true);
        }
    }

    public override void Die()
    {
        base.Die();
        Invoke(nameof(DisableSelf), deadTime); // 풀링 반환 예약
    }
}

