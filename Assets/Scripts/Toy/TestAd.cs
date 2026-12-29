using System;
using UnityEngine;
using UnityEngine.UI;

namespace EmberHook
{
    /// <summary>Stands in for a real ad while no ad service is chosen. Store builds never show it.</summary>
    public sealed class TestAd : MonoBehaviour, IAdService
    {
        public const float Length = 3f;

        [SerializeField] private GameObject screen;
        [SerializeField] private Text time;
        [SerializeField] private Button closeEarly;
        [SerializeField] private Button closeAfter;

        private Action<bool> _done;
        private float _left;

        /// <summary>Only in the Editor and in test builds, whose app ID ends in .dev.</summary>
        public static bool Allowed => Application.isEditor || Application.identifier.EndsWith(".dev");

        public bool Ready => _done == null;

        private void Awake()
        {
            closeEarly.onClick.AddListener(() => Close(false));
            closeAfter.onClick.AddListener(() => Close(true));
            screen.SetActive(false);
        }

        public void Show(AdPlace place, Action<bool> done)
        {
            _done = done;
            _left = Length;
            screen.SetActive(true);
            Draw();
        }

        private void Update()
        {
            if (_done == null) return;
            _left -= Time.unscaledDeltaTime;
            Draw();
        }

        private void Draw()
        {
            bool over = _left <= 0f;
            time.text = over ? "THE END" : Mathf.CeilToInt(_left).ToString();
            closeEarly.gameObject.SetActive(!over);
            closeAfter.gameObject.SetActive(over);
        }

        private void Close(bool seen)
        {
            Action<bool> done = _done;
            _done = null;
            screen.SetActive(false);
            done?.Invoke(seen);
        }
    }
}
