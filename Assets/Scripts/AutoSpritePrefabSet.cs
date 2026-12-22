using System;
using UnityEngine;
using UnityEngine.UI;

public class AutoSpritePrefabSet : MonoBehaviour
{
    public Button button;
    public SpriteRenderer spriteRenderer;
    // TODO: 여기에 public SpriteRenderer targetRenderer; 선언 후 아래 SetSprite에서 적용

    // Action<BackgroundPos, int, AutoSpritePrefabSet> 형태로 콜백을 받음
    public void SetupBTN(Action<AutoBackgroundPos, int, AutoSpritePrefabSet> callbackFunc, AutoBackgroundPos pos, int id)
    {
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() => callbackFunc(pos, id, this));
    }

    // 매니저가 골라준 스프라이트를 실제 렌더러에 적용하는 함수
    public void ApplySprite(Sprite sprite)
    {
        // TODO: targetRenderer.sprite = sprite; 등 직접 구현하실 부분
        spriteRenderer.sprite = sprite;
        Debug.Log($"{gameObject.name}에 {sprite.name} 적용 완료!");
    }
}
