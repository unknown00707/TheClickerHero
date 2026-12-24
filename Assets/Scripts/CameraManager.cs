using Cinemachine;
using UnityEngine;

public enum StageCamType
{
    Follow = 0,
    Static = 1,
    Auto = 2
}

public class CameraManager : MonoBehaviour
{
    public CinemachineVirtualCamera[] cinemachineCameras; // 0->followPlayer 1->Boss 2->Auto(Basic)

    void Awake()
    {
        OpenCinemaCameraByInt(StageCamType.Auto);
    }

    /// <summary>
    /// 스테이지 타입에 맞는 시네마틱 카메라만 활성화하고 나머지는 끕니다.
    /// </summary>
    /// <param name="idx">0->followPlayer 1->Boss 2->Auto(Basic)</param>
    public void OpenCinemaCameraByInt(StageCamType camType, MapType mapType = MapType.Open, Collider2D bound = null)
    {
        for (int i = 0; i < cinemachineCameras.Length; i++)
        {
            bool isTarget = i == (int)camType;
            cinemachineCameras[i].gameObject.SetActive(isTarget);

            if (isTarget)
            {
                // 1. 메인 화면(Auto)이 아닐 때, 카메라 위치를 (0, 0, -10)으로 즉시 초기화!
                if (camType != StageCamType.Auto)
                {
                    cinemachineCameras[i].transform.position = new Vector3(0f, 0f, -10f);
                    
                    // 시네머신 내부 상태(이전 위치 기억 등)를 완전히 리셋하여 Damping 날아옴 방지
                    cinemachineCameras[i].PreviousStateIsValid = false; 
                }

                // 2. 폐쇄된 맵(Deopen, Boss)일 때 경계(Confiner) 갱신
                if ((mapType == MapType.Deopen || mapType == MapType.Boss) &&
                    cinemachineCameras[i].TryGetComponent(out CinemachineConfiner2D confiner))
                {
                    confiner.m_BoundingShape2D = bound;
                    confiner.InvalidateCache();
                }
            }
        }
    }
}
