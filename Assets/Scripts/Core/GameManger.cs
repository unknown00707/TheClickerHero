using System.IO;
using UnityEngine;

public class GameManger : MonoBehaviour
{
    public static GameManger instance;
    public UpgradManager upgradManager;
    public PlayerSkinManager playerSkinManager;
    public PlayerStatsManager playerStatsManager;
    public GoodsManager goodsManager;
    public WeaponManager weaponManager;
    public DungeonManager dungeonManager;
    public AutoManager autoManager;
    public AutoBackgroundManager autoBackgroundManager;
    public RelicManager relicManager;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        else
        {
            instance = this;
        }
    }

    public void SaveGame()
    {
        upgradManager.SaveUpgradData();
        playerSkinManager.SaveSkins();
        playerStatsManager.SavePlayerStats();
        goodsManager.SaveGoods();
        weaponManager.SaveWeaponData();
        dungeonManager.SaveDungeonDataToJson();
        autoManager.SaveUnlockAutoOnlineUpgrade();
        autoBackgroundManager.SaveSpriteData();
        relicManager.SaveRelicData();
    }

    public void SaveData<T>(T data, string fileName)
    {
        string jsonData = JsonUtility.ToJson(data, true);
        string path = Path.Combine(Application.persistentDataPath, fileName);
        File.WriteAllText(path, jsonData);
        TestLogger.Log($"{ColorPalette.Gray}[{name}]{ColorPalette.End} 저장 완료! 데이터: {data.GetType().Name} 경로: {path}");
    }

    public void LoadData<T>(T data, string fileName) 
    {
        if(!File.Exists(Path.Combine(Application.persistentDataPath, fileName)))
            SaveData(data, fileName); // 파일이 없으면 새로 저장
    
        string path = Path.Combine(Application.persistentDataPath, fileName);
        if (File.Exists(path))
        {
            string jsonData = File.ReadAllText(path);
            JsonUtility.FromJsonOverwrite(jsonData, data);
            TestLogger.Log($"{ColorPalette.Gray}[{name}]{ColorPalette.End} 불러오기 완료! 데이터: {data.GetType().Name} 경로: {path}");
        }
        else
        {
            TestLogger.LogError($"{ColorPalette.Gray}[{name}]{ColorPalette.End} 저장된 데이터/{data.GetType().Name}/가 없습니다. 경로: {path}");
        }
        
    }
}
