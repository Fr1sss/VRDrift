using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR;
using UnityEngine.XR.Management;

[DisallowMultipleComponent]
[AddComponentMenu("VR Drift/VR Race Menu")]
public sealed class VrRaceMenu : MonoBehaviour
{
    [SerializeField, Min(0.5f), InspectorLabel("Расстояние до меню, м")]
    private float distance = 1.25f;

    [SerializeField, Min(0.1f), InspectorLabel("Ширина меню, м")]
    private float width = 0.95f;

    private XRDisplaySubsystem display;

    // сохраняем обычное меню, если XR не инициализировался при запуске
    private void Start()
    {
        var loader = XRGeneralSettings.Instance?.Manager?.activeLoader;
        display = loader?.GetLoadedSubsystem<XRDisplaySubsystem>();
        enabled = display != null;
    }

    // ждём запуска дисплея шлема и появления камеры
    private void Update()
    {
        if (!display.running) return;

        var camera = Camera.main;
        if (camera == null) return;

        PlaceMenus(camera);
        enabled = false; // размещаем меню только один раз
    }

    // сохраняем раскладку кнопок и закрепляем панели относительно места водителя
    private void PlaceMenus(Camera camera)
    {
        foreach (var canvas in GetComponentsInChildren<Canvas>(true))
        {
            if (canvas.renderMode != RenderMode.ScreenSpaceOverlay ||
                !canvas.TryGetComponent<CanvasScaler>(out var scaler)) continue;

            // переносим экранное меню в пространство сцены
            var size = scaler.referenceResolution;
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = camera;

            var rect = (RectTransform)canvas.transform;
            rect.SetParent(camera.transform.parent, false); // панель не повторяет повороты головы
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.localScale = Vector3.one * (width / size.x); // подгоняем ширину меню в метрах
            rect.SetLocalPositionAndRotation(Vector3.forward * distance, Quaternion.identity);
        }
    }
}
