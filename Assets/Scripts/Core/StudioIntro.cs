using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

namespace EmberHook
{
    /// <summary>The first scene: the 48Bit Studios video, from black to black, and the game loads behind it.</summary>
    public sealed class StudioIntro : MonoBehaviour
    {
        /// <summary>Seconds. A phone that cannot play the video gets the game without it.</summary>
        private const float Patience = 2f;

        /// <summary>From this second on the logo stands still, so loading cannot make it stutter.</summary>
        private const float Still = 2.35f;

        [SerializeField] private VideoPlayer video;
        [Tooltip("Covers the screen and cuts off what does not fit. Only plain red is near the edges.")]
        [SerializeField] private RawImage picture;

        private bool _over;

        private IEnumerator Start()
        {
            picture.enabled = false; // white until there is a frame
            video.loopPointReached += _ => _over = true;
            video.errorReceived += (_, _) => _over = true;
            video.Prepare();
            // deltaTime, because it hardly moves while the app is in the background. The video waits then too.
            for (float t = 0f; !video.isPrepared && !_over && t < Patience; t += Time.deltaTime) yield return null;

            AsyncOperation game = null;
            if (video.isPrepared)
            {
                picture.texture = video.texture;
                video.Play();
                for (float t = 0f; !_over && t < video.length + Patience; t += Time.deltaTime)
                {
                    picture.enabled = video.frame >= 0;
                    if (game == null && video.time >= Still)
                    {
                        game = SceneManager.LoadSceneAsync("Game");
                        game.allowSceneActivation = false;
                    }
                    yield return null;
                }
            }
            picture.enabled = false;
            if (game == null) SceneManager.LoadScene("Game");
            else game.allowSceneActivation = true;
        }
    }
}
