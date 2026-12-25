using UnityEngine;
using TMPro;

[RequireComponent(typeof(TextMeshProUGUI))] 
public class LocalizedText : MonoBehaviour
{
    [Header("엑셀에 적은 ID를 여기에 입력하세요")]
    public string textID; 

    private TextMeshProUGUI textMesh;

    void OnEnable()
    {
        if (LanguageManager.Instance != null)
        {
            LanguageManager.Instance.OnLanguageChanged += Refresh;
        }
        
        // 오브젝트가 활성화될 때마다 최신 언어로 새로고침
        Refresh();
    }

    void OnDisable()
    {
        if (LanguageManager.Instance != null)
        {
            LanguageManager.Instance.OnLanguageChanged -= Refresh;
        }
    }

    public void Refresh()
    {
        // 비활성화 상태에서 외부(ClickBTN 등)가 먼저 호출해도 안전하게 동작
        if (textMesh == null)
        {
            textMesh = GetComponent<TextMeshProUGUI>();
        }

        if (LanguageManager.Instance != null && textMesh != null)
        {
            if(textID == null)
            {
                TestLogger.LogError($"{ColorPalette.Red}[TEXT-ID 오류]{ColorPalette.End} 위치 : {gameObject.name} - {transform.parent.name}");
                return;
            }
            textMesh.text = LanguageManager.Instance.GetText(textID);
        }
    }
}
