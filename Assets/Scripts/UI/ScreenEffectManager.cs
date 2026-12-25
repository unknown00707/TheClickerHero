using System;
using System.Collections;
using Cinemachine;
using UnityEngine;
using UnityEngine.UI;

public class ScreenEffectManager : MonoBehaviour
{
    [Header("Screen Overlay (Fade & Flash)")]
    [SerializeField] private Image overlayImage; // 기존 DungeonStageLoder의 fadeImage 연결
    [SerializeField] private float defaultFadeTime = 0.3f;

    [Header("Camera Reference")]
    public CameraManager cameraManager;

    private Coroutine overlayCoroutine;
    private Coroutine shakeCoroutine;

    void Awake()
    {
        if (overlayImage != null)
            overlayImage.gameObject.SetActive(false);
    }

    // 1. 던전 입장 / 메인 복귀 시 검은 화면 페이드 전환
    public void PlayTransitionFade(Action onDarkAction, float fadeDuration = -1f)
    {
        float duration = fadeDuration > 0f ? fadeDuration : defaultFadeTime;
        if (overlayImage == null)
        {
            onDarkAction?.Invoke();
            return;
        }

        if (overlayCoroutine != null) StopCoroutine(overlayCoroutine);
        overlayCoroutine = StartCoroutine(TransitionFadeRoutine(onDarkAction, duration));
    }

    private IEnumerator TransitionFadeRoutine(Action onDarkAction, float duration)
    {
        overlayImage.color = new Color(0f, 0f, 0f, 0f);
        overlayImage.gameObject.SetActive(true);

        yield return StartCoroutine(FadeAlpha(0f, 1f, duration));
        onDarkAction?.Invoke(); // 가장 어두울 때 맵/UI 교체
        yield return null;
        yield return StartCoroutine(FadeAlpha(1f, 0f, duration));

        overlayImage.gameObject.SetActive(false);
        overlayCoroutine = null;
    }

    // 2. 플레이어 피격(붉은색) / 보스 광폭화(흰색·보라색) 화면 플래시
    public void PlayScreenFlash(Color flashColor, float maxAlpha = 0.35f, float duration = 0.25f)
    {
        if (overlayImage == null) return;
        if (overlayCoroutine != null) StopCoroutine(overlayCoroutine);
        overlayCoroutine = StartCoroutine(FlashRoutine(flashColor, maxAlpha, duration));
    }

    private IEnumerator FlashRoutine(Color baseColor, float maxAlpha, float duration)
    {
        overlayImage.gameObject.SetActive(true);
        overlayImage.color = new Color(baseColor.r, baseColor.g, baseColor.b, maxAlpha);

        yield return StartCoroutine(FadeAlpha(maxAlpha, 0f, duration));

        overlayImage.gameObject.SetActive(false);
        overlayCoroutine = null;
    }

    // 3. 보스 등장 / 피격 시 시네머신 카메라 흔들림
    public void ShakeCamera(float intensity = 0.3f, float duration = 0.25f)
    {
        if (cameraManager == null) return;
        if (shakeCoroutine != null) StopCoroutine(shakeCoroutine);
        shakeCoroutine = StartCoroutine(ShakeCameraRoutine(intensity, duration));
    }

    private IEnumerator ShakeCameraRoutine(float intensity, float duration)
    {
        CinemachineVirtualCamera activeCam = null;
        foreach (var cam in cameraManager.cinemachineCameras)
        {
            if (cam != null && cam.gameObject.activeInHierarchy)
            {
                activeCam = cam;
                break;
            }
        }

        if (activeCam == null) yield break;

        Vector3 originalPos = activeCam.transform.localPosition;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float damper = 1f - (elapsed / duration);
            Vector2 offset = UnityEngine.Random.insideUnitCircle * (intensity * damper);
            activeCam.transform.localPosition = originalPos + new Vector3(offset.x, offset.y, 0f);
            yield return null;
        }

        activeCam.transform.localPosition = originalPos;
        shakeCoroutine = null;
    }

    private IEnumerator FadeAlpha(float start, float end, float duration)
    {
        float t = 0f;
        Color c = overlayImage.color;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            c.a = Mathf.Lerp(start, end, t / duration);
            overlayImage.color = c;
            yield return null;
        }
        c.a = end;
        overlayImage.color = c;
    }
}
