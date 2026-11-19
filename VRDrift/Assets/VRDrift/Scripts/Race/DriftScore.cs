using UnityEngine;

[DefaultExecutionOrder(1)]
[DisallowMultipleComponent, RequireComponent(typeof(DriftDetector))]
public sealed class DriftScore : MonoBehaviour
{
    [SerializeField, InspectorName("Очков в секунду при 45°"), Min(0f)]
    private float pointsPerSecond = 100f;

    private DriftDetector drift;
    private float score;

    private void Awake()
    {
        drift = GetComponent<DriftDetector>();
    }

    // начисляем очки по углу после обновления детектора на этом шаге физики
    private void FixedUpdate()
    {
        if (!drift.IsDrifting)
            return;

        int previousScore = Mathf.RoundToInt(score);
        score += pointsPerSecond * (drift.DriftAngle / 45f) * Time.fixedDeltaTime;

        int currentScore = Mathf.RoundToInt(score);
        if (currentScore != previousScore)
            Debug.Log($"Очки за дрифт: {currentScore}", this);
    }
}
