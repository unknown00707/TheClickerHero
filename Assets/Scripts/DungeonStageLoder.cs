using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class GridStageList
{
    [Header("이름 규칙: [open] / [deopen] / [x-x]")]
    [Tooltip("예: open_01, deopen_01, 3-5")]
    public List<GameObject> gridStages;
}

public class DungeonStageLoder : MonoBehaviour
{
    public CameraManager cameraManager;
    public List<GridStageList> stagesByMain; // open . . . / deopen . . . / 0-5 . . .
    private const string OPENNAME = "open";
    private const string DEOPENNAME = "deopen";
    private readonly Dictionary<(int, int), List<GameObject>> stagesByMainToDict = new(); // main - type - objs

    private GameObject cureentStageObj = null;

    void Awake()
    {
        InitStageByTypeDict();
    }

    public void InitStageByTypeDict()
    {
        stagesByMainToDict.Clear();

        for (int i = 0; i < stagesByMain.Count; i++)
        {
            foreach (GameObject obj in stagesByMain[i].gridStages)
            {
                int type;

                // 반드시 먼저 검사 (대소문자 무시)
                if (obj.name.Contains(DEOPENNAME, StringComparison.OrdinalIgnoreCase))
                    type = 1;
                else if (obj.name.Contains(OPENNAME, StringComparison.OrdinalIgnoreCase))
                    type = 0;
                else
                    type = 2;

                var key = (i, type);

                if (!stagesByMainToDict.TryGetValue(key, out List<GameObject> list))
                    stagesByMainToDict[key] = new List<GameObject> { obj };
                else
                    list.Add(obj);
                

                obj.SetActive(false);

            }
        }
    }

    public void OpenStageByIDTypeSetCamera(int mainStage, string id, int type)
    {
        CloseCurrentStage();

         if (!stagesByMainToDict.TryGetValue((mainStage, type), 
                out List<GameObject> targetList) || targetList.Count == 0)
        {
            TestLogger.LogWarning($"해당 스테이지 리스트가 없습니다: Main {mainStage}, Type {type}");
            return;
        }

        if (type == 2)
        {
            foreach (GameObject obj in targetList)
            {
                if (obj.name == id)
                {
                    cureentStageObj = obj;
                    cameraManager.OpenCinemaCameraByInt(StageCamType.Boss);
                    break;
                }
            }
        }
        else
        {
            cureentStageObj = targetList[UnityEngine.Random.Range(0, targetList.Count)];
            cameraManager.OpenCinemaCameraByInt(StageCamType.Follow);
        }

        cureentStageObj.SetActive(true);

    }

    public void CloseCurrentStage()
    {
        if (cureentStageObj != null)
        {
            cureentStageObj.SetActive(false);
            cureentStageObj = null;
        }
    }
}
