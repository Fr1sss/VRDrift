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
        int lastLine = label.text.LastIndexOf('\n');
        heading = lastLine >= 0 ? label.text.Substring(0, lastLine + 1) : "";
    }

    // обновляем число на руле из общего счёта
    private void LateUpdate()
    {
        label.text = heading + score.DisplayedScore;
    }
}
