using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Text))]
public sealed class DriftScoreDisplay : MonoBehaviour
{
    private DriftScore score;
    private Text label;
    private string heading;

    private void Awake()
    {
        score = GetComponentInParent<DriftScore>();
        label = GetComponent<Text>();
        heading = label.text[..(label.text.LastIndexOf('\n') + 1)];
    }

    // обновляем число на руле из общего счёта
    private void LateUpdate() => label.text = heading + score.DisplayedScore;
}
