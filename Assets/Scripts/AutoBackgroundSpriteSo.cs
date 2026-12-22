using UnityEngine;

[CreateAssetMenu(fileName = "AutoBackgroundSpriteSo", menuName = "GameData/AutoBackgroundSpriteSo")]
public class AutoBackgroundSpriteSo : ScriptableObject
{
   public int id; // 분별을 위한 id

   public Sprite topSp;
   public Sprite lockTopSp;
   public Sprite midSp;
   public Sprite lockMidSp;
   public Sprite btSp;
   public Sprite lockBtsp;
}
