using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace EmberHook.Tests
{
    /// <summary>Plays the real scene with a real touch device.</summary>
    public class ToySceneTests
    {
        private const string ControlKey = "toy_hook_control";
        private Touchscreen _screen;
        private Keyboard _keys;
        private InputSettings.BackgroundBehavior _background;
        private InputSettings.EditorInputBehaviorInPlayMode _editorInput;
        private string _realLog;
        private string _realLanterns;
        private string _realRuns;
        private string _realSwitches;
        private int _savedControl;
        private int _nextTouch = 1;
        private ToyGame _game;

        [UnitySetUp]
        public IEnumerator Load()
        {
            // Lets the test pass while the Editor window is in the background.
            _background = InputSystem.settings.backgroundBehavior;
            _editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            _screen = InputSystem.AddDevice<Touchscreen>();
            _keys = InputSystem.AddDevice<Keyboard>();

            _savedControl = PlayerPrefs.GetInt(ControlKey, 0);
            _realLog = PlaytestLog.FilePath;
            PlaytestLog.FilePath = Path.Combine(Application.temporaryCachePath, "test_playtest_log.csv");
            File.Delete(PlaytestLog.FilePath);
            _realLanterns = FallenLanterns.Key;
            FallenLanterns.Key = "test_fallen_lanterns";
            PlayerPrefs.DeleteKey(FallenLanterns.Key);
            _realRuns = ToyGame.RunsKey;
            ToyGame.RunsKey = "test_runs_finished";
            PlayerPrefs.DeleteKey(ToyGame.RunsKey);
            _realSwitches = GameSettings.KeyPrefix;
            GameSettings.KeyPrefix = "test_switch_";
            foreach (GameSwitch which in System.Enum.GetValues(typeof(GameSwitch))) PlayerPrefs.DeleteKey(GameSettings.KeyPrefix + which);

            yield return SceneManager.LoadSceneAsync("Game");
            yield return null;
            _game = Object.FindAnyObjectByType<ToyGame>();
        }

        [UnityTearDown]
        public IEnumerator Unload()
        {
            Object.Destroy(_game.gameObject); // so leaving Play mode does not log this run
            yield return null;
            PlaytestLog.FilePath = _realLog;
            PlayerPrefs.DeleteKey(FallenLanterns.Key);
            FallenLanterns.Key = _realLanterns;
            PlayerPrefs.DeleteKey(ToyGame.RunsKey);
            PlayerPrefs.DeleteKey(ToyGame.RunsKey + "_pending_row");
            ToyGame.RunsKey = _realRuns;
            foreach (GameSwitch which in System.Enum.GetValues(typeof(GameSwitch))) PlayerPrefs.DeleteKey(GameSettings.KeyPrefix + which);
            GameSettings.KeyPrefix = _realSwitches;
            PlayerPrefs.SetInt(ControlKey, _savedControl);
            InputSystem.RemoveDevice(_screen);
            InputSystem.RemoveDevice(_keys);
            InputSystem.settings.backgroundBehavior = _background;
            InputSystem.settings.editorInputBehaviorInPlayMode = _editorInput;
        }

        private void Touch(int id, TouchPhase phase, Vector2 at) =>
            InputSystem.QueueStateEvent(_screen, new TouchState { touchId = id, phase = phase, position = at });

        private void Hold(params Key[] keys) => InputSystem.QueueStateEvent(_keys, new KeyboardState(keys));

        private IEnumerator Tap(Vector2 at)
        {
            int id = _nextTouch++;
            Touch(id, TouchPhase.Began, at);
            yield return null;
            yield return null;
            Touch(id, TouchPhase.Ended, at);
            yield return null;
            yield return null;
        }

        private static Vector2 Middle(string name)
        {
            var rect = (RectTransform)GameObject.Find(name).transform;
            return rect.TransformPoint(rect.rect.center);
        }

        [UnityTest]
        public IEnumerator ButtonHooksTheFramedRingAndTheRunEndsAndRestarts()
        {
            _game.SetControl(HookControl.Button);
            yield return null;
            yield return Tap(Middle("Climb"));
            Assert.IsTrue(_game.Playing, "the Climb button starts the run");

            var view = Object.FindAnyObjectByType<ToyView>();
            yield return new WaitForSeconds(0.2f);
            Assert.IsTrue(view.FrameVisible);
            Vector2 framed = view.FramePosition;
            ClimbRun first = _game.Run;
            Assert.AreEqual(0, first.Hero.Hooks);

            int id = _nextTouch++;
            Touch(id, TouchPhase.Began, Middle("Hook Button"));
            for (int i = 0; i < 30 && first.Hero.Hooked == null; i++) yield return null;
            Assert.IsNotNull(first.Hero.Hooked, "the hook fires on touch, before the finger lifts");
            Assert.AreEqual(0f, Vector2.Distance(framed, first.Hero.Hooked.Position), 0.001f, "the tap hits the ring in the frame");
            Touch(id, TouchPhase.Ended, Middle("Hook Button"));

            for (float t = 0f; t < 20f && !first.Ended; t += Time.deltaTime) yield return null;
            Assert.IsTrue(first.Ended, "standing still loses all three flames to the Blaze");
            yield return null;
            Assert.IsFalse(_game.Playing);

            yield return Tap(Middle("Climb Again"));
            Assert.IsFalse(_game.Playing, "a panic tap does not skip the result");
            yield return new WaitForSeconds(0.9f);
            Assert.AreEqual(GameScreen.Results, _game.Shown);
            var effects = Object.FindAnyObjectByType<EffectView>();
            Assert.AreEqual(0, effects.BitsFlying, "the last hit leaves nothing on the results");
            Assert.IsFalse(effects.Flashing);
            Assert.AreEqual(Vector2.zero, effects.CameraShift);
            yield return Tap(Middle("Climb Again"));
            Assert.IsTrue(_game.Playing);
            Assert.AreNotSame(first, _game.Run);

            string[] log = File.ReadAllLines(PlaytestLog.FilePath);
            Assert.AreEqual(2, log.Length, "a header and one run");
            Assert.AreEqual(log[0].Split(',').Length, log[1].Split(',').Length);
            StringAssert.Contains(",1,True,Button,", log[1], "the first run uses the fixed opening");
            StringAssert.Contains(",Blaze,", log[1]);
        }

        [UnityTest]
        public IEnumerator HoldingTheButtonSwingsAndReleaseLaunches()
        {
            _game.SetControl(HookControl.Button);
            yield return null;
            yield return Tap(Middle("Climb"));
            yield return new WaitForSeconds(0.2f);
            Climber hero = _game.Run.Hero;

            int id = _nextTouch++;
            Touch(id, TouchPhase.Began, Middle("Hook Button"));
            for (float t = 0f; t < 2f && hero.State != HookState.Swinging; t += Time.deltaTime) yield return null;
            Assert.AreEqual(HookState.Swinging, hero.State);
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(HookState.Swinging, hero.State, "the swing lasts as long as the hold");

            Touch(id, TouchPhase.Ended, Middle("Hook Button"));
            for (int i = 0; i < 10 && hero.State != HookState.Ready; i++) yield return null;
            Assert.AreEqual(HookState.Ready, hero.State);
            Assert.AreEqual(12.5f, hero.Velocity.magnitude, 1.5f, "25% faster than 10, less a few steps of gravity");
        }

        [UnityTest]
        public IEnumerator TapAnywhereHooksWithoutTheButton()
        {
            _game.SetControl(HookControl.TapAnywhere);
            yield return null;
            yield return Tap(Middle("Climb"));
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(0, _game.Run.Hero.Hooks);
            yield return Tap(new Vector2(Screen.width * 0.3f, Screen.height * 0.4f));
            Assert.AreEqual(1, _game.Run.Hero.Hooks);
        }

        [UnityTest]
        public IEnumerator TheKeyboardSteersHooksAndSwingsButNeverPressesTheResultPanel()
        {
            _game.SetControl(HookControl.Button);
            yield return null;
            yield return Tap(Middle("Climb"));
            ClimbRun run = _game.Run;
            float before = run.Hero.Position.x;
            Hold(Key.RightArrow);
            yield return new WaitForSeconds(0.2f);
            Assert.Greater(run.Hero.Position.x, before + 0.1f);

            Hold(Key.Space);
            for (float t = 0f; t < 2f && run.Hero.State != HookState.Swinging; t += Time.deltaTime) yield return null;
            Assert.AreEqual(1, run.Hero.Hooks);
            Assert.AreEqual(HookState.Swinging, run.Hero.State);
            Hold();
            for (int i = 0; i < 10 && run.Hero.State == HookState.Swinging; i++) yield return null;
            Assert.AreEqual(HookState.Ready, run.Hero.State);

            GameObject body = GameObject.Find("Hero").transform.Find("Body").gameObject;
            bool blinked = false;
            for (float t = 0f; t < 20f && _game.Playing; t += Time.deltaTime)
            {
                blinked |= !body.activeSelf;
                yield return null;
            }
            Assert.IsFalse(_game.Playing);
            Assert.IsTrue(blinked, "the hero blinks while safe after a hit");
            yield return new WaitForSeconds(0.9f);
            foreach (Key key in new[] { Key.Space, Key.DownArrow, Key.Space, Key.UpArrow, Key.Space })
            {
                Hold(key);
                yield return new WaitForSeconds(0.05f);
                Hold();
                yield return new WaitForSeconds(0.05f);
            }
            Assert.IsFalse(_game.Playing, "keys still held from the climb must not skip the result");
            Assert.AreEqual(HookControl.Button, _game.Control);
        }

        [UnityTest]
        public IEnumerator APauseFreezesTheRunAndTheTapNeitherHooksNorSteers()
        {
            _game.SetControl(HookControl.TapAnywhere);
            yield return null;
            yield return Tap(Middle("Climb"));
            yield return new WaitForSeconds(0.2f);
            yield return Tap(new Vector2(Screen.width * 0.3f, Screen.height * 0.4f));
            ClimbRun run = _game.Run;
            Assert.AreEqual(1, run.Hero.Hooks);
            yield return Tap(Middle("Pause"));
            Assert.AreEqual(GameScreen.Pause, _game.Shown);
            float seconds = run.Seconds;
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(seconds, run.Seconds, "time stands still");

            yield return Tap(Middle("Resume"));
            Assert.AreEqual(GameScreen.Climb, _game.Shown);
            yield return new WaitForSeconds(0.1f);
            Assert.Greater(run.Seconds, seconds);
            Assert.AreEqual(1, run.Hero.Hooks, "neither the pause tap nor the resume tap hooks");
        }

        [UnityTest]
        public IEnumerator AFingerThatLiftsDuringAPauseDoesNotKeepHoldingTheHook()
        {
            _game.SetControl(HookControl.Button);
            yield return null;
            yield return Tap(Middle("Climb"));
            yield return new WaitForSeconds(0.2f);
            Climber hero = _game.Run.Hero;
            int id = _nextTouch++;
            Touch(id, TouchPhase.Began, Middle("Hook Button"));
            for (float t = 0f; t < 2f && hero.State != HookState.Swinging; t += Time.deltaTime) yield return null;
            Assert.AreEqual(HookState.Swinging, hero.State);

            Hold(Key.Escape);
            yield return null;
            yield return null;
            Hold();
            Assert.AreEqual(GameScreen.Pause, _game.Shown, "Android's back button pauses");
            Touch(id, TouchPhase.Ended, Middle("Hook Button"));
            yield return null;
            yield return Tap(Middle("Resume"));
            for (int i = 0; i < 10 && hero.State == HookState.Swinging; i++) yield return null;
            Assert.AreNotEqual(HookState.Swinging, hero.State);
        }

        [UnityTest]
        public IEnumerator LeavingTheAppPausesAndSavesTheRunOnlyOnce()
        {
            _game.SetControl(HookControl.Button);
            yield return null;
            yield return Tap(Middle("Climb"));
            yield return new WaitForSeconds(0.2f);
            yield return Tap(Middle("Hook Button"));
            Assert.IsTrue(_game.Run.Started);

            _game.SendMessage("OnApplicationPause", true);
            Assert.AreEqual(GameScreen.Pause, _game.Shown);
            Assert.AreEqual(1, PlayerPrefs.GetInt(ToyGame.RunsKey), "saved, in case the phone closes the app now");
            Assert.IsFalse(File.Exists(PlaytestLog.FilePath));

            yield return null;
            yield return Tap(Middle("End Run"));
            Assert.AreEqual(GameScreen.Results, _game.Shown);
            Assert.AreEqual(1, PlayerPrefs.GetInt(ToyGame.RunsKey), "the same run, not a second one");
            Assert.AreEqual(2, File.ReadAllLines(PlaytestLog.FilePath).Length, "a header and one run");

            yield return new WaitForSeconds(0.9f);
            yield return Tap(Middle("Back To Tower"));
            Assert.AreEqual(GameScreen.Menu, _game.Shown);
        }

        [UnityTest]
        public IEnumerator ARunThePhoneClosedIsLoggedAtTheNextStart()
        {
            _game.SetControl(HookControl.Button);
            yield return null;
            yield return Tap(Middle("Climb"));
            yield return new WaitForSeconds(0.2f);
            yield return Tap(Middle("Hook Button"));
            _game.SendMessage("OnApplicationPause", true);

            Object.DestroyImmediate(_game.gameObject); // closed without a word
            yield return SceneManager.LoadSceneAsync("Game");
            yield return null;
            _game = Object.FindAnyObjectByType<ToyGame>();
            string[] log = File.ReadAllLines(PlaytestLog.FilePath);
            Assert.AreEqual(2, log.Length, "a header and one run");
            StringAssert.Contains(",closed,", log[1]);
        }

        [UnityTest]
        public IEnumerator SettingsOpenFromTheMenuAndKeepASwitch()
        {
            yield return Tap(Middle("Menu Settings"));
            Assert.AreEqual(GameScreen.Settings, _game.Shown);
            Assert.IsTrue(GameSettings.IsOn(GameSwitch.Shake), "on at first");
            yield return Tap(Middle("Shake"));
            Assert.IsFalse(GameSettings.IsOn(GameSwitch.Shake));
            yield return Tap(Middle("Done"));
            Assert.AreEqual(GameScreen.Menu, _game.Shown);
        }

        [UnityTest]
        public IEnumerator HeatTurnsTheLayersUpAndTheyStayTogether()
        {
            var music = Object.FindAnyObjectByType<MusicPlayer>();
            Assert.AreEqual(Song.Menu, music.Playing);
            music.Play(Song.Kitchens);
            // The game sets the Heat every frame, so it has to rest while this test does.
            _game.enabled = false;
            yield return new WaitForSecondsRealtime(0.5f);
            foreach (Heat heat in new[] { Heat.Cold, Heat.White, Heat.Warm, Heat.Bright, Heat.Cold, Heat.White })
            {
                music.Heat = heat;
                yield return new WaitForSecondsRealtime(1f);
                for (Heat layer = Heat.Cold; layer <= Heat.White; layer++)
                    Assert.AreEqual(layer <= heat ? 1f : 0f, music.LayerLevel(layer), $"{layer} at {heat}");
                int[] at = Enumerable.Range(0, 4).Select(i => music.LayerPosition((Heat)i)).ToArray();
                Assert.Greater(at[0], 0);
                Assert.LessOrEqual(at.Max() - at.Min(), 1024, "one audio buffer, because they are read one after the other: " + string.Join(", ", at));
            }
            music.Play(Song.Boss);
            yield return new WaitForSecondsRealtime(1f);
            Assert.AreEqual(0f, music.LayerLevel(Heat.Cold));
            music.BackToKitchens();
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.AreEqual(1f, music.LayerLevel(Heat.White), "the Kitchens went on in silence");
        }

        [UnityTest]
        public IEnumerator APauseHoldsTheSoundsAndQuietsTheSong()
        {
            var player = Object.FindAnyObjectByType<SoundPlayer>();
            var music = Object.FindAnyObjectByType<MusicPlayer>();
            yield return Tap(Middle("Climb"));
            Assert.AreEqual(Song.Kitchens, music.Playing);
            player.Play(SoundId.BossBeaten);
            yield return null;
            Assert.AreEqual(1, player.Playing);
            yield return Tap(Middle("Pause"));
            Assert.AreEqual(0, player.Playing);
            Assert.IsTrue(music.Quiet);
            yield return new WaitForSeconds(2.5f);
            yield return Tap(Middle("Resume"));
            Assert.GreaterOrEqual(player.Playing, 1, "it goes on where it stopped");
            Assert.IsFalse(music.Quiet);
        }

        [UnityTest]
        public IEnumerator TheSameSoundStartsAgainInsteadOfPilingUp()
        {
            var player = Object.FindAnyObjectByType<SoundPlayer>();
            for (int i = 0; i < 6; i++)
            {
                player.Play(SoundId.HookHit);
                player.Play(SoundId.HookHit);
                yield return null;
            }
            Assert.LessOrEqual(player.Playing, 3, "never more than three hook hits at once");
            Assert.GreaterOrEqual(player.Playing, 1);
        }

        [UnityTest]
        public IEnumerator EffectsStayInsideTheLimitsAndTheSwitchesTurnThemOff()
        {
            var effects = Object.FindAnyObjectByType<EffectView>();
            var beaten = new[] { new Happening(RunEvent.BossBeaten, Vector2.zero) };
            effects.Take(beaten);
            int most = 0;
            float shift = 0f;
            bool flashed = false;
            for (float t = 0f; t < 1.5f; t += Time.deltaTime)
            {
                yield return null;
                most = Mathf.Max(most, effects.BitsFlying);
                shift = Mathf.Max(shift, Mathf.Abs(effects.CameraShift.y));
                Assert.AreEqual(0f, effects.CameraShift.x, "good news never shakes sideways");
                flashed |= effects.Flashing;
            }
            Assert.That(most, Is.InRange(40, 70));
            Assert.AreEqual(5f / 16f, shift, 0.001f);
            Assert.IsTrue(flashed);
            Assert.AreEqual(0, effects.BitsFlying);

            for (int i = 0; i < 12; i++) effects.Take(beaten);
            for (float t = 0f; t < 0.5f; t += Time.deltaTime)
            {
                yield return null;
                Assert.LessOrEqual(effects.BitsFlying, EffectView.MostBits);
            }
            effects.Clear();

            foreach (GameSwitch which in System.Enum.GetValues(typeof(GameSwitch))) GameSettings.Set(which, false);
            effects.Take(new[] { new Happening(RunEvent.Hurt, Vector2.zero) });
            for (float t = 0f; t < 0.4f; t += Time.deltaTime)
            {
                yield return null;
                Assert.AreEqual(Vector2.zero, effects.CameraShift);
                Assert.IsFalse(effects.Flashing);
            }
        }
    }
}
