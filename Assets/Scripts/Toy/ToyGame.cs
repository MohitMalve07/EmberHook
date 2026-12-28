using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.UI;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace EmberHook
{
    /// <summary>The gray-box toy: menu, run, result, and straight back in.</summary>
    public sealed class ToyGame : MonoBehaviour
    {
        private const string ControlKey = "toy_hook_control";
        private const float PanelDelay = 0.4f; // a panic tap must not skip the result
        private const float LongestFrame = 0.1f;

        [SerializeField] private ClimbTuning tuning;
        [SerializeField] private ToyView view;
        [SerializeField] private RectTransform hookButton;
        [SerializeField] private Text heightText;
        [SerializeField] private Text chainText;
        [SerializeField] private CanvasGroup panel;
        [SerializeField] private Text resultText;
        [SerializeField] private Button climbButton;
        [SerializeField] private Button controlButton;
        [SerializeField] private Text controlText;

        private ThumbControls _thumbs;
        private bool _playing;
        private bool _keyPressed;
        private float _unspent;
        private float _endedAt = -1f;
        private float _waitBefore;
        private int _shownHeight = -1;
        private int _shownChain = -1;

        public ClimbRun Run { get; private set; }
        public HookControl Control { get; private set; }
        public bool Playing => _playing;

        private void Awake()
        {
            Control = (HookControl)PlayerPrefs.GetInt(ControlKey, 0);
            climbButton.onClick.AddListener(Play);
            controlButton.onClick.AddListener(() => SetControl(Control == HookControl.Button ? HookControl.TapAnywhere : HookControl.Button));
            SetControl(Control);
            NewRun();
            resultText.text = "HOOK THE RINGS\nOUTRUN THE FIRE";
        }

        private void OnEnable()
        {
            EnhancedTouchSupport.Enable();
#if UNITY_EDITOR || UNITY_STANDALONE
            TouchSimulation.Enable(); // the mouse acts as a finger
#endif
        }

        private void OnDisable()
        {
#if UNITY_EDITOR || UNITY_STANDALONE
            TouchSimulation.Disable();
#endif
            EnhancedTouchSupport.Disable();
        }

        // Android often closes a paused game without a quit event, so a pause ends the run.
        private void OnApplicationPause(bool paused)
        {
            if (paused && _playing) End("paused");
        }

        private void OnApplicationQuit()
        {
            if (_playing) End("quit");
        }

        public void SetControl(HookControl control)
        {
            Control = control;
            PlayerPrefs.SetInt(ControlKey, (int)control);
            controlText.text = control == HookControl.Button ? "HOOK: BUTTON" : "HOOK: TAP ANYWHERE";
            hookButton.gameObject.SetActive(control == HookControl.Button);
        }

        public void Play()
        {
            if (_playing) return;
            _waitBefore = _endedAt < 0f ? -1f : Time.unscaledTime - _endedAt;
            if (Run.Ended || Run.Started) NewRun();
            _thumbs = new ThumbControls(Control, Screen.width, tuning.aimMemory);
            _keyPressed = false;
            _unspent = 0f;
            _playing = true;
            ShowPanel(false);
        }

        private void NewRun()
        {
            Run = new ClimbRun((uint)Guid.NewGuid().GetHashCode(), tuning);
            view.Begin(Run);
        }

        private void End(string cause)
        {
            _playing = false;
            _endedAt = Time.unscaledTime;
            if (Run.Started) PlaytestLog.Append(PlaytestLog.Row(Run, Control, cause, _waitBefore));
            resultText.text = $"{Run.Height} M\nLONGEST CHAIN {Run.Hero.LongestChain}";
            ShowPanel(true);
        }

        private void ShowPanel(bool shown)
        {
            panel.alpha = shown ? 1f : 0f;
            panel.blocksRaycasts = shown;
            panel.interactable = shown && _endedAt < 0f;
        }

        private void Update()
        {
            if (_playing) Advance();
            else if (!panel.interactable && Time.unscaledTime - _endedAt >= PanelDelay) panel.interactable = true;

            view.Draw(Run, _unspent / ClimbRun.StepTime);
            ShowNumbers();
        }

        private void Advance()
        {
            ReadTouches();
            float steer = _thumbs.Steer;
            float aim = _thumbs.Aim(Time.unscaledTime);
            bool held = _thumbs.HookHeld;

            Keyboard keys = Keyboard.current;
            if (keys != null)
            {
                float side = (keys.rightArrowKey.isPressed ? 1f : 0f) - (keys.leftArrowKey.isPressed ? 1f : 0f);
                if (side != 0f) steer = aim = side;
                _keyPressed |= keys.spaceKey.wasPressedThisFrame;
                held |= keys.spaceKey.isPressed;
            }

            _unspent += Mathf.Min(Time.deltaTime, LongestFrame);
            while (_unspent >= ClimbRun.StepTime && !Run.Ended)
            {
                _unspent -= ClimbRun.StepTime;
                view.BeforeStep(Run);
                // Non-short-circuit on purpose: both presses are used up by this step.
                bool pressed = _thumbs.TakePress() | _keyPressed;
                _keyPressed = false;
                Run.Step(new ClimbInput { Steer = steer, Aim = aim, HookPressed = pressed, HookHeld = held });
            }
            if (Run.Ended) End("line");
        }

        private void ReadTouches()
        {
            foreach (Touch touch in Touch.activeTouches)
            {
                int id = touch.touchId;
                Vector2 at = touch.screenPosition;
                float now = Time.unscaledTime;
                switch (touch.phase)
                {
                    case TouchPhase.Began:
                        _thumbs.Down(id, at, now, RectTransformUtility.RectangleContainsScreenPoint(hookButton, at));
                        break;
                    case TouchPhase.Moved:
                        _thumbs.Move(id, at);
                        break;
                    case TouchPhase.Ended:
                    case TouchPhase.Canceled:
                        _thumbs.Up(id, now, touch.phase == TouchPhase.Canceled);
                        break;
                }
            }
        }

        private void ShowNumbers()
        {
            if (Run.Height != _shownHeight)
            {
                _shownHeight = Run.Height;
                heightText.text = _shownHeight + " M";
            }
            if (Run.Hero.Chain == _shownChain) return;
            _shownChain = Run.Hero.Chain;
            chainText.text = _shownChain > 0 ? "X" + _shownChain : "";
        }
    }
}
