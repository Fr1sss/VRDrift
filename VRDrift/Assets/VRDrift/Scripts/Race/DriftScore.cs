using UnityEngine;

[DefaultExecutionOrder(1), RequireComponent(typeof(DriftDetector))]
public sealed class DriftScore : MonoBehaviour
{
    private DriftDetector drift;
    private float score;
    public int DisplayedScore => Mathf.RoundToInt(score);

    private void Awake() => drift = GetComponent<DriftDetector>();

    // действительный угол равен нулю вне заноса; при 45° получаем 12 очков в секунду
    private void FixedUpdate() => score += drift.DriftAngle * (12f / 45f) * Time.fixedDeltaTime;

    private void OnCollisionEnter(Collision collision)
    {
        if (isActiveAndEnabled && collision.collider.name == "Fence")
            score = Mathf.Max(0f, score - 5f);
    }
}
