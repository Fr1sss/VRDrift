using UnityEngine;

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
    private int next;

    public void RestartRace()
    {
        next = 0;
        score = 0f;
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

    private void Awake() => drift = GetComponent<DriftDetector>();

    // действительный угол равен нулю вне заноса; при 45° получаем 12 очков в секунду
    private void FixedUpdate() => score += drift.DriftAngle * (12f / 45f) * Time.fixedDeltaTime;

    private void OnCollisionEnter(Collision collision)
    {
        if (isActiveAndEnabled && collision.collider.name == "Fence")
            score = Mathf.Max(0f, score - 5f);
    }
}
