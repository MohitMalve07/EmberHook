using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.UI;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace EmberHook
{
    /// <summary>The toy: menu, run, result, and straight back in.</summary>
    public sealed class ToyGame : MonoBehaviour
    {
        private const string ControlKey = "toy_hook_control";
        private const float ResultDelay = 0.4f; // the last flame goes out first
        private const float PanelDelay = 0.8f;  // a panic tap must not skip the result
        private const float LongestFrame = 0.1f;

        /// <summary>How many runs this player has finished. Tests point it elsewhere.</summary>
        public static string RunsKey { get; set; } = "runs_finished";

        [SerializeField] private ClimbTuning tuning;
        [SerializeField] private ToyView view;
        [SerializeField] private KitchenView kitchen;
        [SerializeField] private StockpotView stockpot;
        [SerializeField] private Image hookButton;
        [SerializeField] private Sprite hookUp;
        [SerializeField] private Sprite hookDown;
        [SerializeField] private ToyHud hud;
        [SerializeField] private CanvasGroup panel;
        [SerializeField] private Text resultText;
        [SerializeField] private Button climbButton;
        [SerializeField] private Button controlButton;
        [SerializeField] private Text controlText;

        private ThumbControls _thumbs;
        private bool _playing;
        private bool _keyPressed;
        private float _unspent;
        private float _slowLeft;
        private float _endedAt = -1f;
        private float _waitBefore;
        private List<FallenLantern> _lanterns;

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
            resultText.text = "HOOK THE RINGS\nOUTRUN THE BLAZE";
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
            _slowLeft = 0f;
            _playing = true;
            ShowPanel(false);
        }

        private void NewRun()
        {
            _lanterns = FallenLanterns.Load();
            Run = new ClimbRun((uint)Guid.NewGuid().GetHashCode(), tuning, _lanterns, PlayerPrefs.GetInt(RunsKey, 0) < tuning.openingRuns);
            view.Begin(Run);
            stockpot.Begin(Run);
            hud.Begin(Run);
        }

        private void End(string cause)
        {
            _playing = false;
            _endedAt = Time.unscaledTime;
            resultText.text = $"{Run.Height} M\n{Run.Pot.Banked} COINS, CHAIN {Run.Hero.LongestChain}";
            if (Run.Started)
            {
                int number = PlayerPrefs.GetInt(RunsKey, 0) + 1;
                PlayerPrefs.SetInt(RunsKey, number);
                PlaytestLog.Append(PlaytestLog.Row(Run, number, Control, cause, _waitBefore));
                FallenLanterns.Save(FallenLanterns.AfterRun(_lanterns, Run.Height, Run.Pot.Banked, tuning));
            }
            hookButton.sprite = hookUp;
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
            else if (_endedAt >= 0f)
            {
                float since = Time.unscaledTime - _endedAt;
                if (panel.alpha == 0f && since >= ResultDelay) ShowPanel(true);
                if (!panel.interactable && since >= PanelDelay) panel.interactable = true;
            }

            view.Draw(Run, _unspent / ClimbRun.StepTime);
            kitchen.Draw(Run);
            stockpot.Draw(Run);
            hud.Draw(Run);
        }

        private void Advance()
        {
            ReadTouches();
            float steer = _thumbs.Steer;
            float aim = _thumbs.Aim(Time.unscaledTime);
            bool held = _thumbs.HookHeld;
            hookButton.sprite = held ? hookDown : hookUp;

            Keyboard keys = Keyboard.current;
            if (keys != null)
            {
                float side = (keys.rightArrowKey.isPressed ? 1f : 0f) - (keys.leftArrowKey.isPressed ? 1f : 0f);
                if (side != 0f) steer = aim = side;
                _keyPressed |= keys.spaceKey.wasPressedThisFrame;
                held |= keys.spaceKey.isPressed;
            }

            float passed = Mathf.Min(Time.deltaTime, LongestFrame);
            float slow = Mathf.Min(passed, _slowLeft);
            _slowLeft -= slow;
            _unspent += passed - slow + slow * tuning.slowRate;
            while (_unspent >= ClimbRun.StepTime && !Run.Ended)
            {
                _unspent -= ClimbRun.StepTime;
                view.BeforeStep(Run);
                // Non-short-circuit on purpose: both presses are used up by this step.
                bool pressed = _thumbs.TakePress() | _keyPressed;
                _keyPressed = false;
                Run.Step(new ClimbInput { Steer = steer, Aim = aim, HookPressed = pressed, HookHeld = held });
                _slowLeft = Mathf.Max(_slowLeft, Run.TakeSlow());
            }
            if (Run.Ended) End(Run.EndCause);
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
                        _thumbs.Down(id, at, now, RectTransformUtility.RectangleContainsScreenPoint(hookButton.rectTransform, at));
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
    }
}
