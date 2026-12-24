using UnityEngine;

public enum MapType
{
    Open = 0,
    Deopen = 1,
    Boss = 2
}

public class GridMapSetting : MonoBehaviour
{
    [SerializeField] private MapType mapType;
    [SerializeField] private PolygonCollider2D polygonCollider2D;

    public MapType GetMapType() => mapType;
    public PolygonCollider2D GetPolygonCollider2D() => polygonCollider2D;
    
}
