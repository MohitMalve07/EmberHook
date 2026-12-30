using UnityEngine;

namespace EmberHook
{
    /// <summary>Shows one picture after the other, again and again. From the first one each time it opens.</summary>
    public sealed class FlipBook : MonoBehaviour
    {
        [SerializeField] private GameObject[] pictures;
        [SerializeField] private float seconds = 0.8f;

        private float _age;

        private void OnEnable()
        {
            _age = 0f;
            Draw();
        }

        private void Update()
        {
            _age += Time.unscaledDeltaTime;
            Draw();
        }

        private void Draw()
        {
            int now = (int)(_age / seconds) % pictures.Length;
            for (int i = 0; i < pictures.Length; i++) pictures[i].SetActive(i == now);
        }
    }
}
