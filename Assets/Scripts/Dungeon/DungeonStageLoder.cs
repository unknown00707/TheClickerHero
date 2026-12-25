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
    public ScreenEffectManager screenEffectManager;
    public List<GridStageList> stagesByMain; 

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
        if (screenEffectManager != null)
        {
            screenEffectManager.PlayTransitionFade(() =>
            {
                onBeforeMapOpen?.Invoke();
                OpenStageByIDTypeSetCamera(mainStage, id, type);
            }, fadeTime);
        }
        else
        {
            onBeforeMapOpen?.Invoke();
            OpenStageByIDTypeSetCamera(mainStage, id, type);
        }
    }
}
