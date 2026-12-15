using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Bhaptics.SDK2;

public sealed class RaceMenu : MonoBehaviour
{
    [SerializeField, InspectorLabel("Основные звуки")] private Slider effects;
    [SerializeField, InspectorLabel("Фоновая музыка")] private Slider music;
    [SerializeField, InspectorLabel("Заголовок меню")] private Text heading;
    private CarController car;
    private DriftScore score;
    // загружаем громкость до открытия настроек
    private void Awake()
    {
        effects.SetValueWithoutNotify(PlayerPrefs.GetFloat("RaceMenu.Effects", effects.value));
        music.SetValueWithoutNotify(PlayerPrefs.GetFloat("RaceMenu.Music", music.value));
        music.onValueChanged.Invoke(music.value);
        car = FindFirstObjectByType<CarController>();
        score = car.GetComponent<DriftScore>();
        Time.timeScale = 0f; // до старта физика на паузе
    }

    // применяем громкость эффектов и запоминаем оба уровня громкости
    public void ApplyVolume()
    {
        AudioListener.volume = effects.value;
        PlayerPrefs.SetFloat("RaceMenu.Effects", effects.value);
        PlayerPrefs.SetFloat("RaceMenu.Music", music.value);
    }
    // ручное завершение не записывает рекорд
    public void FinishRace()
    {
        heading.text = "VR DRIFT";
        OpenFinishMenu();
    }

    // останавливаем подсчёт очков и возвращаем выбор на кнопку старта
    private void OpenFinishMenu()
    {
        car.Coasting = true; // машина продолжает катиться по инерции
        score.enabled = false;
        GetComponent<MozaMenuInput>().RacePanel.SetActive(false);
        var start = GetComponent<EventSystem>().firstSelectedGameObject;
        start.transform.parent.gameObject.SetActive(true);
        start.GetComponent<Button>().Select();
        enabled = true;
    }

    // сравниваем с сохранённым результатом на финише
    public void ShowResult(int score)
    {
        int best = PlayerPrefs.GetInt("Drift.Best");
        heading.text = $"Очки: {score}   Предыдущий рекорд: {best}";
        if (score > best)
        {
            PlayerPrefs.SetInt("Drift.Best", score);
            heading.text += "   Новый рекорд!";
        }
        OpenFinishMenu();
    }

    // кнопка старта выключает компонент и запускает физику
    private void OnDisable()
    {
        Time.timeScale = 1f;
        BhapticsLibrary.Play(BhapticsEvent.ENGINESTART);
        if (!car || !car.Coasting) return; // при первом старте сброс не нужен
        car.RestartRace();
        score.RestartRace();
    }
    // сохраняем настройки и возвращаем общую громкость
    private void OnDestroy()
    {
        PlayerPrefs.Save();
        AudioListener.volume = 1f;
    }

    // в редакторе останавливаем игру, в сборке закрываем приложение
    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
