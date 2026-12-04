using UnityEngine;
using UnityEngine.UI;

public sealed class RaceMenu : MonoBehaviour
{
    [SerializeField, InspectorName("Основные звуки")] private Slider effects;
    [SerializeField, InspectorName("Фоновая музыка")] private Slider music;
    [SerializeField, InspectorName("Экран заезда")] private Canvas raceHud;

    // загружаем громкость до открытия настроек
    private void Awake()
    {
        if (!UnityEngine.XR.XRSettings.isDeviceActive)
        {
            raceHud.renderMode = RenderMode.ScreenSpaceOverlay;
            foreach (var canvas in GetComponentsInChildren<Canvas>(true))
            {
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.worldCamera = null;
            }
        }
        effects.SetValueWithoutNotify(PlayerPrefs.GetFloat("RaceMenu.Effects", effects.value));
        music.value = PlayerPrefs.GetFloat("RaceMenu.Music", music.value);
        ApplyVolume();
    }

    public void ApplyVolume()
    {
        AudioListener.volume = effects.value;
        PlayerPrefs.SetFloat("RaceMenu.Effects", effects.value);
        PlayerPrefs.SetFloat("RaceMenu.Music", music.value);
    }
    // новый заезд начинается с исходной позиции и нулевого счёта
    public void FinishRace() => UnityEngine.SceneManagement.SceneManager.LoadScene(gameObject.scene.buildIndex);

    // кнопка старта выключает компонент и запускает физику
    private void OnEnable() => Time.timeScale = 0f;
    private void OnDisable() => Time.timeScale = 1f;
    private void OnDestroy()
    {
        PlayerPrefs.Save();
        AudioListener.volume = 1f;
    }

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
