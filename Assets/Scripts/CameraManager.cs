using UnityEngine;

public enum StageCamType
{
    Follow = 0,
    Boss = 1,
    Auto = 2
}

public class CameraManager : MonoBehaviour
{
    public GameObject[] cinemachineCameras; // 0->followPlayer 1->Boss 2->Auto(Basic)

    void Awake()
    {
        OpenCinemaCameraByInt(StageCamType.Auto);
    }

    /// <summary>
    /// 스테이지 타입에 맞는 시네마틱 카메라만 활성화하고 나머지는 끕니다.
    /// </summary>
    /// <param name="idx">0->followPlayer 1->Boss 2->Auto(Basic)</param>
    public void OpenCinemaCameraByInt(StageCamType camType)
    {
        for(int i = 0; i < cinemachineCameras.Length; i++)
        {
            cinemachineCameras[i].SetActive(i == (int)camType);
        }
    }
}
