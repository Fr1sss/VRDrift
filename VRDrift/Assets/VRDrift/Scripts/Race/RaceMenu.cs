using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class RaceMenu : MonoBehaviour
{
    [SerializeField, InspectorLabel("Основные звуки")] private Slider effects;
    [SerializeField, InspectorLabel("Фоновая музыка")] private Slider music;
    // загружаем громкость до открытия настроек
    private void Awake()
    {
        effects.SetValueWithoutNotify(PlayerPrefs.GetFloat("RaceMenu.Effects", effects.value));
        music.SetValueWithoutNotify(PlayerPrefs.GetFloat("RaceMenu.Music", music.value));
        music.onValueChanged.Invoke(music.value);
    }

    public void ApplyVolume()
    {
        AudioListener.volume = effects.value;
        PlayerPrefs.SetFloat("RaceMenu.Effects", effects.value);
        PlayerPrefs.SetFloat("RaceMenu.Music", music.value);
    }
    // новый заезд начинается с исходной позиции и нулевого счёта
    public void FinishRace() => SceneManager.LoadScene(gameObject.scene.buildIndex);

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
