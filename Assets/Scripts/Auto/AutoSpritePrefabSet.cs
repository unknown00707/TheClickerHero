using System;
using UnityEngine;
using UnityEngine.UI;

public class AutoSpritePrefabSet : MonoBehaviour
{
    public Button button;
    public Image img;

    // Action<BackgroundPos, int, AutoSpritePrefabSet> 형태로 콜백을 받음
    public void SetupBTN(Action<AutoBackgroundPos, int, AutoSpritePrefabSet> callbackFunc, AutoBackgroundPos pos, int id)
    {
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() => callbackFunc(pos, id, this));
    }

    // 매니저가 골라준 스프라이트를 실제 렌더러에 적용하는 함수
    public void ApplySprite(Sprite sprite)
    {
        img.sprite = sprite;

        string spriteName = sprite != null ? sprite.name : "None(null)";
        TestLogger.Log($"{gameObject.name}에 {spriteName} 적용 완료!");
    }
}
