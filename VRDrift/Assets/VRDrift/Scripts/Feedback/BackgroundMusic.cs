using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class BackgroundMusic : MonoBehaviour
{
    [SerializeField, InspectorLabel("Музыкальные треки")]
    private AudioClip[] tracks;

    private AudioSource source;
    private int currentTrack;

    // отделяем громкость музыки от общей громкости эффектов
    private void Start()
    {
        source = GetComponent<AudioSource>();
        source.ignoreListenerVolume = true;
    }

    // запускаем следующий трек после окончания предыдущего
    private void Update()
    {
        if (source.isPlaying || tracks == null || tracks.Length == 0) return;

        source.clip = tracks[currentTrack];
        source.Play();
        currentTrack = (currentTrack + 1) % tracks.Length; // после последнего трека возвращаемся к первому
    }
}
