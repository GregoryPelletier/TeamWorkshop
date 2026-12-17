using UnityEngine;                                                                                       // Unity basics
using UnityEngine.UI;                                                                                    // RawImage, the screen the video shows on
using UnityEngine.Video;                                                                                 // VideoPlayer

// Plays the title screen video from StreamingAssets (WebGL cannot play a VideoClip asset).
// Keeps the video screen hidden until the first real frame arrives, so the browser never shows
// the render texture's leftover memory (the multicolored glitch square from QA, Build 3 WebGL).
[RequireComponent(typeof(VideoPlayer))]                                                                  // needs a VideoPlayer on the same object
public class WebTitleVideo : MonoBehaviour                                                               // the title video helper
{                                                                                                        // start of the class
    [SerializeField] private string videoFileName = "Dragons_Toll_Main_Menu_Loop_60FPS.mp4";             // the video inside Assets/StreamingAssets
    [Tooltip("The RawImage that shows the video. Left empty, it finds VideoBackground by name.")]        // Inspector hint
    [SerializeField] private RawImage videoScreen;                                                       // the full-screen picture the video plays on

    VideoPlayer videoPlayer;                                                                             // the player on this object

    void Awake()                                                                                         // runs as soon as the title screen loads
    {                                                                                                    // start of Awake
        videoPlayer = GetComponent<VideoPlayer>();                                                       // find the player
        if (videoScreen == null)                                                                         // no screen set in the Inspector
        {                                                                                                // start of the lookup
            GameObject screenObject = GameObject.Find("VideoBackground");                                // the video screen in TitleScreen
            videoScreen = screenObject != null ? screenObject.GetComponent<RawImage>() : null;           // its RawImage, if it is there
        }                                                                                                // end of the lookup
        if (videoScreen != null)                                                                         // only if a screen was found
        {                                                                                                // start of hiding
            videoScreen.enabled = false;                                                                 // hide it until a real frame is ready
        }                                                                                                // end of hiding
        ClearToBlack(videoPlayer.targetTexture);                                                         // wipe the leftover memory out of the render texture

        videoPlayer.source = VideoSource.Url;                                                            // WebGL can only play a video from a web address
        videoPlayer.url = System.IO.Path.Combine(Application.streamingAssetsPath, videoFileName);        // the video's address in StreamingAssets
        videoPlayer.isLooping = true;                                                                    // play it over and over
        videoPlayer.audioOutputMode = VideoAudioOutputMode.None;                                         // browsers block autoplay with sound; LevelMusic plays the music
        videoPlayer.errorReceived += VideoFailed;                                                        // if the video cannot play, keep the screen hidden
        videoPlayer.Play();                                                                              // start loading and playing
    }                                                                                                    // end of Awake

    // Shows the screen once the video has really drawn a frame (works in WebGL and on desktop).
    void Update()                                                                                        // runs every frame
    {                                                                                                    // start of Update
        if (videoScreen == null || videoScreen.enabled)                                                  // no screen, or already showing
        {                                                                                                // start of the early exit
            return;                                                                                      // nothing left to do
        }                                                                                                // end of the early exit
        if (videoPlayer.isPlaying && videoPlayer.frame > 0)                                              // a real frame is in the render texture
        {                                                                                                // start of showing
            videoScreen.enabled = true;                                                                  // the video is real now, show it
        }                                                                                                // end of showing
    }                                                                                                    // end of Update

    // The video could not load (wrong file name, blocked by the browser, and so on).
    void VideoFailed(VideoPlayer failedPlayer, string errorMessage)                                      // called if the video breaks
    {                                                                                                    // start of VideoFailed
        Debug.LogWarning("Title video could not play: " + errorMessage);                                 // note it in the console and keep the screen hidden
    }                                                                                                    // end of VideoFailed

    // Fills a render texture with black, so no leftover memory can ever show.
    static void ClearToBlack(RenderTexture targetTexture)                                                // used once, before the video starts
    {                                                                                                    // start of ClearToBlack
        if (targetTexture == null)                                                                       // no render texture set
        {                                                                                                // start of the early exit
            return;                                                                                      // nothing to clear
        }                                                                                                // end of the early exit
        RenderTexture lastActive = RenderTexture.active;                                                 // remember what was being drawn to
        RenderTexture.active = targetTexture;                                                            // draw into the video's render texture
        GL.Clear(true, true, Color.black);                                                               // fill it with black
        RenderTexture.active = lastActive;                                                               // put things back the way they were
    }                                                                                                    // end of ClearToBlack
}                                                                                                        // end of the class
