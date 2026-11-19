using UnityEngine;

[DefaultExecutionOrder(1)]
[DisallowMultipleComponent, RequireComponent(typeof(DriftDetector))]
public sealed class DriftScore : MonoBehaviour
{
    [SerializeField, InspectorName("Очков в секунду при 45°"), Min(0f)]
    private float pointsPerSecond = 100f;

    private DriftDetector drift;
    private float score;
    private int logNumber;
    public int DisplayedScore => Mathf.FloorToInt(score + 0.5f);

    private void Awake()
    {
        drift = GetComponent<DriftDetector>();
    }

    // начисляем очки по углу после обновления детектора на этом шаге физики
    private void FixedUpdate()
    {
        if (!drift.IsDrifting)
            return;

        int previousScore = DisplayedScore;
        score += pointsPerSecond * (drift.DriftAngle / 45f) * Time.fixedDeltaTime;
        if (DisplayedScore != previousScore)
            LogScore();
    }

    // списываем очки при первом контакте с ограждением трассы
    private void OnCollisionEnter(Collision collision)
    {
        if (!isActiveAndEnabled || collision.collider.name != "Fence")
            return;

        score = Mathf.Max(0f, score - 5f);
        LogScore();
    }

    // номер записи не даёт Console свернуть повторный счёт после штрафа
    private void LogScore() => Debug.Log($"Очки за дрифт: {DisplayedScore} (#{++logNumber})", this);
}
