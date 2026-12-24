using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public class GridStageList
{
    [Header("이름 규칙: Boss -> [x-x]")]
    [Tooltip("예: 3-5")]
    public List<GridMapSetting> gridStages;
}

public class DungeonStageLoder : MonoBehaviour
{
    public CameraManager cameraManager;
    public List<GridStageList> stagesByMain; 

    [SerializeField] private Image fadeImage; 
    [SerializeField] private float fadeTime = 0.3f;

    private readonly Dictionary<(int, MapType), List<GridMapSetting>> stagesByMainToDict = new(); // main - type - objs

    private GridMapSetting cureentStageObj = null;

    void Awake()
    {
        InitStageByTypeDict();
    }

    public void InitStageByTypeDict()
    {
        stagesByMainToDict.Clear();

        for (int i = 0; i < stagesByMain.Count; i++)
        {
            foreach (GridMapSetting obj in stagesByMain[i].gridStages)
            {
                var key = (i, obj.GetMapType());

                if (!stagesByMainToDict.TryGetValue(key, out List<GridMapSetting> list))
                    stagesByMainToDict[key] = new List<GridMapSetting> { obj };
                else
                    list.Add(obj);
                

                obj.gameObject.SetActive(false);

            }
        }
    }

    private void OpenStageByIDTypeSetCamera(int mainStage, string id, MapType type)
    {
        CloseCurrentStage();

         if (!stagesByMainToDict.TryGetValue((mainStage, type), 
                out List<GridMapSetting> targetList) || targetList.Count == 0)
        {
            TestLogger.LogWarning($"해당 스테이지 리스트가 없습니다: Main {mainStage}, Type {type}");
            return;
        }

        if (type == MapType.Boss)
        {
            foreach (GridMapSetting obj in targetList)
            {
                if (obj.name == id)
                {
                    cureentStageObj = obj;
                    break;
                }
            }
        }
        else
        {
            cureentStageObj = targetList[UnityEngine.Random.Range(0, targetList.Count)];
        }

        if (cureentStageObj == null)
        {
            TestLogger.LogWarning($"스테이지를 찾을 수 없습니다: Main {mainStage}, ID {id}, Type {type}");
            return;
        }

        // 콜라이더 넣는 순서 때문에 먼저 켜야함
        cureentStageObj.gameObject.SetActive(true);
        
        if(type == MapType.Open)
            cameraManager.OpenCinemaCameraByInt(StageCamType.Follow);
        else
            cameraManager.OpenCinemaCameraByInt(StageCamType.Static, MapType.Deopen, cureentStageObj.GetPolygonCollider2D());


    }

    public void CloseCurrentStage()
    {
        if (cureentStageObj != null)
        {
            cureentStageObj.gameObject.SetActive(false);
            cureentStageObj = null;
        }
    }

    public void ChangeStageWithFade(int mainStage, string id, MapType type, Action onBeforeMapOpen = null)
    {
        if (fadeImage == null)
        {
            onBeforeMapOpen?.Invoke();
            OpenStageByIDTypeSetCamera(mainStage, id, type);
            return;
        }

        StartCoroutine(FadeRoutine(() =>
        {
            onBeforeMapOpen?.Invoke();

            OpenStageByIDTypeSetCamera(mainStage, id, type);
        }));
    }

    private IEnumerator FadeRoutine(Action onDarkAction)
    {
        fadeImage.gameObject.SetActive(true);

        // 1. 어두워짐 (Fade Out)
        yield return StartCoroutine(FadeAlpha(0f, 1f));

        // 2. 화면이 가장 까만 순간에 실제 맵 교체 로직 실행!
        onDarkAction?.Invoke();
        yield return null; // 카메라/맵 갱신 1프레임 대기

        // 3. 밝아짐 (Fade In)
        yield return StartCoroutine(FadeAlpha(1f, 0f));

        fadeImage.gameObject.SetActive(false);
    }

    private IEnumerator FadeAlpha(float start, float end)
    {
        float t = 0f;
        Color c = fadeImage.color;
        while (t < fadeTime)
        {
            t += Time.unscaledDeltaTime;
            c.a = Mathf.Lerp(start, end, t / fadeTime);
            fadeImage.color = c;
            yield return null;
        }
        c.a = end;
        fadeImage.color = c;
    }
}
