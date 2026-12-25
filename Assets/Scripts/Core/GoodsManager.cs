using System;
using System.IO;
using TMPro;
using UnityEngine;
[Serializable]
public class GoodsData
{
    [SerializeField] private int goodsCount;
    public int GoodsCount
    {
        get { return goodsCount; }
        set { goodsCount = Mathf.Max(0, value); }
    }

    [SerializeField] private int reincarnationGoods;
    public int ReincarnationGoods
    {
        get { return reincarnationGoods; }
        set { reincarnationGoods = Mathf.Max(0, value); }
    }
}

public class GoodsManager : MonoBehaviour
{
    public PlayerStatsManager playerStatsManager;
    public TextMeshProUGUI  GoodsCountTxt;
    private readonly GoodsData goodsData = new();
    private readonly string fileName = "SaveGoodsData.json";

    public int GOODS => goodsData.GoodsCount;
    public int REINCARNATION_GOODS => goodsData.ReincarnationGoods;
    void Awake()
    {
        LoadGoods();
        
    }
    void Start()
    {
        GoodTXTUpdate();
    }
//--------------ADD------------------//
    public void AddGoods()
    {
        goodsData.GoodsCount += (int)playerStatsManager.playerStats.Click;
        GoodTXTUpdate();
    }

    public void AddClickAndCoin(int click, int coin = 0)
    {
        int totalAddClick = click + coin * playerStatsManager.playerStats.coinMulitplier;
        goodsData.GoodsCount += totalAddClick;
        GoodTXTUpdate();

        GameManger.instance.SaveGame();
    }
    public void AddReincarnationGoods(int amount)
    {
        goodsData.ReincarnationGoods += Mathf.Max(0, amount);
        SaveGoods();
    }
//-------------SPEND--------------------//
    public bool SpendClick(int amount)
    {
        if (amount > goodsData.GoodsCount)
            return false;
        else
        {
            Debug.Log($"{ColorPalette.Legend}{name}{ColorPalette.End} spend : {amount}");
            goodsData.GoodsCount -= amount;
            return true;
        }
    }
    public bool SpendReincarnationGoods(int amount)
    {
        if (amount > goodsData.ReincarnationGoods) return false;
        goodsData.ReincarnationGoods -= amount;
        SaveGoods();
        return true;
    }
//------------------UI--------------------//
    public void GoodTXTUpdate()
    {
        GoodsCountTxt.text =  "Coins: " + goodsData.GoodsCount;
    }
//----------------Save-Load-환생----------------//
    public void ResetGoodsForReincarnation()
    {
        goodsData.GoodsCount = 0; // 일반 재화만 0으로 초기화 (reincarnationGoods는 유지!)
        GoodTXTUpdate();
        SaveGoods();
    }
    public void SaveGoods() => GameManger.instance.SaveData(goodsData, fileName);

    public void LoadGoods()
    {
        
        GameManger.instance.LoadData(goodsData, fileName);
        GoodTXTUpdate();
    }
}
