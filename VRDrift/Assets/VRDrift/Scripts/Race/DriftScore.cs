using UnityEngine;
using UnityEngine.UI;

[DefaultExecutionOrder(1), RequireComponent(typeof(DriftDetector))]
public sealed class DriftScore : MonoBehaviour
{
    private DriftDetector drift;
    private float score;
    public int DisplayedScore => Mathf.RoundToInt(score);
    [SerializeField, InspectorLabel("Чекпоинты по порядку, затем финиш")] private Collider[] checkpoints;
    [SerializeField, InspectorLabel("Меню заезда")] private RaceMenu menu;
    [SerializeField, InspectorLabel("Модель финиша")] private GameObject finishModel;
    [SerializeField, InspectorLabel("Звук чекпоинта")] private AudioClip checkpointSound;
    [SerializeField, InspectorLabel("Текст счёта на руле")] private Text display;
    private string heading;
    private int next;

    public void RestartRace()
    {
        next = 0;
        score = 0f;
        UpdateDisplay();
        foreach (var checkpoint in checkpoints) checkpoint.gameObject.SetActive(true);
        finishModel.SetActive(false);
        enabled = true;
    }

    // засчитываем только очередной проезд
    private void OnTriggerEnter(Collider other)
    {
        if (!isActiveAndEnabled || next >= checkpoints.Length || other != checkpoints[next]) return;
        other.gameObject.SetActive(false);
        if (checkpointSound) AudioSource.PlayClipAtPoint(checkpointSound, transform.position);
        if (++next == checkpoints.Length)
            menu.ShowResult(DisplayedScore);
        else if (next == 1) finishModel.SetActive(true);
    }

    private void Awake()
    {
        drift = GetComponent<DriftDetector>();
        if (display) heading = display.text[..(display.text.LastIndexOf('\n') + 1)];
    }

    private void UpdateDisplay()
    {
        if (display) display.text = heading + DisplayedScore;
    }

    // действительный угол равен нулю вне заноса; при 45° получаем 12 очков в секунду
    private void FixedUpdate()
    {
        score += drift.DriftAngle * (12f / 45f) * Time.fixedDeltaTime;
        UpdateDisplay();
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (isActiveAndEnabled && collision.collider.name == "Fence")
        {
            score = Mathf.Max(0f, score - 5f);
            UpdateDisplay();
        }
    }
}
