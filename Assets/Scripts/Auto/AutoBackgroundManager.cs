using System;
using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;

public enum AutoBackgroundPos
{
    Top = 0,
    Mid = 1,
    Bottom = 2
}

[Serializable]
public class AutoBackgroundSpriteData
{
    public int unlockedMaxID;
}

public class AutoBackgroundManager : MonoBehaviour
{
    public AutoManager autoManager;
    public List<AutoBackgroundSpriteSo> autoBackgroundSos;
    public GameObject[] selectWindowObjs; // top - mid - bt 순
    public GameObject spriteBTNPrefab;
    private readonly AutoBackgroundSpriteData autoBackgroundSpriteData = new();
    private readonly Dictionary<(AutoBackgroundPos, int), AutoSpritePrefabSet> prefabsByPosEnum = new();
    private readonly string FILENAME = "AutoBackgroundSpriteData";


    void Awake()
    {
        LodeSpriteData();
        InitSpritePrefabs();
    }

    private void InitSpritePrefabs()
    {
        for (int posIndex = 0; posIndex < selectWindowObjs.Length; posIndex++)
        {
            AutoBackgroundPos currentPos = (AutoBackgroundPos)posIndex;
            GameObject parentObj = selectWindowObjs[posIndex];

            for (int i = 0; i < autoBackgroundSos.Count; i++)
            {
                GameObject prefab = Instantiate(spriteBTNPrefab, parentObj.transform);
                AutoSpritePrefabSet prefabSet = prefab.GetComponent<AutoSpritePrefabSet>();

                prefabsByPosEnum.Add((currentPos, i), prefabSet);

                AutoBackgroundSpriteSo so = autoBackgroundSos[i];
                bool isLock = so.id > autoBackgroundSpriteData.unlockedMaxID;

                // 초기 생성 시 기본 스프라이트 세팅 
                Sprite initSprite = GetPosSpriteBySO(currentPos, so, isLock);
                prefabSet.ApplySprite(initSprite);

                // 이벤트 연결
                prefabSet.SetupBTN(OnClickSpriteButton, currentPos, so.id);
            }
        }
    }

    public void OnClickSpriteButton(AutoBackgroundPos pos, int id, AutoSpritePrefabSet clickedPrefabSet)
    {
        AutoBackgroundSpriteSo targetSo = GetAutoBackgroundSoByID(id);
        bool isLock = targetSo.id > autoBackgroundSpriteData.unlockedMaxID;

        if (isLock)
        {
            TestLogger.Log($"[{name}] ID {id}번 배경은 아직 잠겨 있습니다.");
            return;
        }

        // 스프라이트 가져오기
        Sprite selectedSprite = GetPosSpriteBySO(pos, targetSo, isLock);

        autoManager.autoBackgrounds[(int)pos].SetNewSpriteSmooth(selectedSprite);
    }

    public void SetPrefabsSpriteUpdateData(int id)
    {
        if (id <= autoBackgroundSpriteData.unlockedMaxID) return;
        
        // 데이터 업데이트
        autoBackgroundSpriteData.unlockedMaxID++;
        SaveSpriteData();

        // 프리팹 스프라이트 업데이트
        for(int i = 0; i < selectWindowObjs.Count(); i++)
        {
            AutoBackgroundPos pos = (AutoBackgroundPos)i;
            prefabsByPosEnum[(pos, id)].ApplySprite(GetPosSpriteBySO(pos, GetAutoBackgroundSoByID(id), false));  
        }
    }

    private Sprite GetPosSpriteBySO(AutoBackgroundPos pos, AutoBackgroundSpriteSo so, bool isLock)
    {
        switch (pos)
        {
            case AutoBackgroundPos.Top:
                return isLock ? so.lockTopSp : so.topSp;
            case AutoBackgroundPos.Mid:
                return isLock ? so.lockMidSp : so.midSp;
            case AutoBackgroundPos.Bottom:
                return isLock ? so.lockBtsp : so.btSp;
            default:
                TestLogger.LogError($"GetPosSpriteBySO-{ColorPalette.Red}POS{ColorPalette.End} 오류");
                return null;
        }
    }

    private AutoBackgroundSpriteSo GetAutoBackgroundSoByID(int id)
    {
        for (int i = 0; i < autoBackgroundSos.Count; i++)
        {
            if (autoBackgroundSos[i].id == id)
            {
                return autoBackgroundSos[i];
            }
        }
        TestLogger.LogWarning($"{ColorPalette.Red}오토배경SO 인덱스 오류{ColorPalette.End}");
        return autoBackgroundSos[0];
    }

    public void SaveSpriteData() => GameManger.instance.SaveData(autoBackgroundSpriteData, FILENAME);
    public void LodeSpriteData() => GameManger.instance.LoadData(autoBackgroundSpriteData, FILENAME);
}
