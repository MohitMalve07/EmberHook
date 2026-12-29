using UnityEngine;
using UnityEngine.UI;

namespace EmberHook
{
    /// <summary>Loops a clip on an interface picture.</summary>
    [RequireComponent(typeof(Image))]
    public sealed class ClipImage : MonoBehaviour
    {
        [SerializeField] private SpriteClip clip;

        private Image _image;

        private void Awake() => _image = GetComponent<Image>();

        private void Update() => _image.sprite = clip.Loop(Time.time);
    }
}
