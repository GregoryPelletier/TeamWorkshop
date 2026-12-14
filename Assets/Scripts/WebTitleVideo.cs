using UnityEngine;
using UnityEngine.Video;

[RequireComponent(typeof(VideoPlayer))]
public class WebTitleVideo : MonoBehaviour
{
    [SerializeField] private string videoFileName = "Dragons_Toll_Main_Menu_Loop_60FPS.mp4";

    void Awake()
    {
        VideoPlayer vp = GetComponent<VideoPlayer>();
        vp.source = VideoSource.Url;
        vp.url = System.IO.Path.Combine(Application.streamingAssetsPath, videoFileName);
        vp.isLooping = true;

        // Browsers block unmuted video autoplay on load; your LevelMusic object handles menu music
        vp.audioOutputMode = VideoAudioOutputMode.None;
        vp.Play();
    }
}