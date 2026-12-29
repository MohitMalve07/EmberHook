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
    /// <summary>In the order of the groups in ToyGame.</summary>
    public enum GameScreen { Menu, Climb, Pause, Settings, Results }

    /// <summary>Runs the climb and decides which screen shows.</summary>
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
        [SerializeField] private ResultsView results;
        [SerializeField] private EffectView effects;
        [SerializeField] private RunSounds sounds;

        [Header("Screens")]
        [Tooltip("In the order of the GameScreen enum.")]
        [SerializeField] private CanvasGroup[] screens;
        [Tooltip("The night and the tower. Outside the safe area, so it fills the display.")]
        [SerializeField] private GameObject menuBackdrop;
        [SerializeField] private Button climbButton;
        [SerializeField] private Button menuSettingsButton;
        [SerializeField] private Button pauseButton;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button pauseSettingsButton;
        [SerializeField] private Button endRunButton;
        [SerializeField] private Button controlButton;
        [SerializeField] private Text controlText;
        [SerializeField] private Button settingsDoneButton;
        [SerializeField] private Button climbAgainButton;
        [SerializeField] private Button resultsMenuButton;

        private readonly RunWatcher _watcher = new();
        private ThumbControls _thumbs;
        private bool _playing;
        private bool _keyPressed;
        private float _unspent;
        private float _slowLeft;
        private float _endedAt = -1f;
        private float _waitBefore;
        private int _runsBefore;
        private List<FallenLantern> _lanterns;

        public ClimbRun Run { get; private set; }
        public HookControl Control { get; private set; }
        public GameScreen Shown { get; private set; }
        /// <summary>A run is on, paused or not.</summary>
        public bool Playing => _playing;

        private static string PendingKey => RunsKey + "_pending_row";

        private void Awake()
        {
            Control = (HookControl)PlayerPrefs.GetInt(ControlKey, 0);
            climbButton.onClick.AddListener(Play);
            climbAgainButton.onClick.AddListener(Play);
            pauseButton.onClick.AddListener(Pause);
            resumeButton.onClick.AddListener(Resume);
            endRunButton.onClick.AddListener(GiveUp);
            resultsMenuButton.onClick.AddListener(() => Show(GameScreen.Menu));
            menuSettingsButton.onClick.AddListener(() => Show(GameScreen.Settings));
            pauseSettingsButton.onClick.AddListener(() => Show(GameScreen.Settings));
            settingsDoneButton.onClick.AddListener(CloseSettings);
            controlButton.onClick.AddListener(() => SetControl(Control == HookControl.Button ? HookControl.TapAnywhere : HookControl.Button));
            SetControl(Control);
            LogPendingRow(); // from a run the phone closed
            NewRun();
        }

        private void Start() => Show(GameScreen.Menu); // the songs are ready by now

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

        private void OnApplicationPause(bool paused)
        {
            if (!paused) return;
            PlayerPrefs.Save(); // the settings
            if (!_playing) return;
            if (Run.Started) SaveProgress("closed"); // Android often closes a paused game without a quit event
            Pause();
        }

        private void OnApplicationQuit()
        {
            if (_playing && Run.Started) End("quit");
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
            _unspent = 0f;
            _slowLeft = 0f;
            _playing = true;
            sounds.StartClimb();
            Resume();
        }

        public void Pause()
        {
            if (_playing && Shown == GameScreen.Climb) Show(GameScreen.Pause);
        }

        private void Resume()
        {
            // Fresh, because a finger that lifted during the pause was never seen to lift.
            _thumbs = new ThumbControls(Control, Screen.width, tuning.aimMemory);
            _keyPressed = false;
            Show(GameScreen.Climb);
        }

        private void GiveUp()
        {
            if (Run.Started)
            {
                End("gave up");
                Show(GameScreen.Results);
                return;
            }
            _playing = false;
            Show(GameScreen.Menu);
        }

        private void CloseSettings() => Show(_playing ? GameScreen.Pause : GameScreen.Menu);

        /// <summary>Escape, which is also Android's back button.</summary>
        private void Back()
        {
            if (Shown == GameScreen.Climb) Pause();
            else if (Shown == GameScreen.Pause) Resume();
            else if (Shown == GameScreen.Settings) CloseSettings();
            else if (Shown == GameScreen.Results && ScreenOf(GameScreen.Results).interactable) Show(GameScreen.Menu);
        }

        private void NewRun()
        {
            _lanterns = FallenLanterns.Load();
            _runsBefore = PlayerPrefs.GetInt(RunsKey, 0);
            Run = new ClimbRun((uint)Guid.NewGuid().GetHashCode(), tuning, _lanterns, _runsBefore < tuning.openingRuns);
            view.Begin(Run);
            stockpot.Begin(Run);
            hud.Begin(Run);
            effects.Clear();
            _watcher.Begin(Run);
        }

        private void End(string cause)
        {
            _playing = false;
            _endedAt = Time.unscaledTime;
            sounds.EndClimb();
            results.Fill(Run, SaveProgress(cause));
            LogPendingRow();
            hookButton.sprite = hookUp;
        }

        /// <summary>
        /// Saves the run as if it ended now, and returns the lanterns that wait for the next one.
        /// Always counted from what was saved before the run, so saving again replaces the first save.
        /// </summary>
        private List<FallenLantern> SaveProgress(string cause)
        {
            List<FallenLantern> waiting = FallenLanterns.AfterRun(_lanterns, Run.Height, Run.Pot.Banked, tuning);
            PlayerPrefs.SetInt(RunsKey, _runsBefore + 1);
            PlayerPrefs.SetString(PendingKey, PlaytestLog.Row(Run, _runsBefore + 1, Control, cause, _waitBefore));
            FallenLanterns.Save(waiting); // writes all of it to the disk
            return waiting;
        }

        private static void LogPendingRow()
        {
            string row = PlayerPrefs.GetString(PendingKey, "");
            if (row == "") return;
            PlaytestLog.Append(row);
            PlayerPrefs.DeleteKey(PendingKey);
            PlayerPrefs.Save();
        }

        private CanvasGroup ScreenOf(GameScreen screen) => screens[(int)screen];

        private void Show(GameScreen next)
        {
            Shown = next;
            view.CoverPlay(next == GameScreen.Results);
            if (next == GameScreen.Results) effects.Clear();
            if (next == GameScreen.Menu) sounds.ShowMenu();
            else if (_playing) sounds.Hold(next != GameScreen.Climb);
            menuBackdrop.SetActive(next == GameScreen.Menu || next == GameScreen.Settings && !_playing);
            foreach (GameScreen screen in Enum.GetValues(typeof(GameScreen)))
            {
                CanvasGroup group = ScreenOf(screen);
                bool front = screen == next;
                group.alpha = front || screen == GameScreen.Climb && _playing ? 1f : 0f; // the readouts stay up behind a pause
                group.blocksRaycasts = front;
                group.interactable = front && next != GameScreen.Results;
            }
        }

        private void Update()
        {
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true) Back();
            if (_playing)
            {
                if (Shown != GameScreen.Climb) return; // paused: the picture stands still too
                Advance();
            }
            else if (Shown == GameScreen.Climb && Time.unscaledTime - _endedAt >= ResultDelay) Show(GameScreen.Results);
            else if (Shown == GameScreen.Results && Time.unscaledTime - _endedAt >= PanelDelay) ScreenOf(GameScreen.Results).interactable = true;

            effects.Take(_watcher.New); // first, because a brazier dims the room before it is drawn
            view.Draw(Run, _unspent / ClimbRun.StepTime);
            kitchen.Draw(Run);
            stockpot.Draw(Run);
            hud.Draw(Run);
            sounds.Draw(Run, _watcher.New);
            effects.Draw(view.HeroAt, Run.Blaze.Y);
            view.Shake(effects.CameraShift);
            _watcher.Clear();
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
                _watcher.AfterStep(Run);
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
                    case TouchPhase.Began when RectTransformUtility.RectangleContainsScreenPoint((RectTransform)pauseButton.transform, at):
                        break; // for the button alone: it must neither steer nor hook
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
