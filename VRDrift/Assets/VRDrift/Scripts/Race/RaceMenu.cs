using UnityEngine;
using UnityEngine.UI;

public sealed class RaceMenu : MonoBehaviour
{
    [SerializeField, InspectorName("Основные звуки")] private Slider effects;
    [SerializeField, InspectorName("Источник музыки")] private AudioSource soundtrack;

    // музыка регулируется своим ползунком напрямую в Inspector
    private void Awake() => soundtrack.ignoreListenerVolume = true;
    public void ApplyVolume() => AudioListener.volume = effects.value;
    // новый заезд начинается с исходной позиции и нулевого счёта
    public void FinishRace() => UnityEngine.SceneManagement.SceneManager.LoadScene(gameObject.scene.buildIndex);

    // кнопка старта выключает компонент и запускает физику
    private void OnEnable() => Time.timeScale = 0f;
    private void OnDisable() => Time.timeScale = 1f;
    private void OnDestroy() => AudioListener.volume = 1f;

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
