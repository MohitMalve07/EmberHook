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
using UnityEngine.Video;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace EmberHook.Tests
{
    internal static class RunTuning
    {
        /// <summary>The numbers this run climbs with.</summary>
        public static ClimbTuning Tuning(this ClimbRun run) =>
            (ClimbTuning)typeof(ClimbRun).GetField("_tuning", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(run);
    }

    /// <summary>Plays the real scene with a real touch device.</summary>
    public class ToySceneTests
    {
        private Touchscreen _screen;
        private Keyboard _keys;
        private InputSettings.BackgroundBehavior _background;
        private InputSettings.EditorInputBehaviorInPlayMode _editorInput;
        private string _realLog;
        private string _realLanterns, _realSave;
        private string _realRuns;
        private string _realSwitches;
        private Accelerometer _sensor;
        private int _nextTouch = 1;
        private ToyGame _game;
        private RewardOffers _offers;
        private IAdService _testAd;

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
            _sensor = InputSystem.AddDevice<Accelerometer>();
            InputSystem.DisableDevice(_sensor); // as on a phone, where the game has to ask for it

            _realLog = PlaytestLog.FilePath;
            PlaytestLog.FilePath = Path.Combine(Application.temporaryCachePath, "test_playtest_log.csv");
            File.Delete(PlaytestLog.FilePath);
            _realSave = SaveFile.Folder;
            SaveFile.Folder = Path.Combine(Application.temporaryCachePath, "test_scene_save");
            ForgetSave();
            Directory.CreateDirectory(SaveFile.Folder);
            _realLanterns = FallenLanterns.Key;
            FallenLanterns.Key = "test_fallen_lanterns";
            PlayerPrefs.DeleteKey(FallenLanterns.Key);
            _realRuns = ToyGame.RunsKey;
            ToyGame.RunsKey = "test_runs_finished";
            PlayerPrefs.DeleteKey(ToyGame.RunsKey);
            _realSwitches = GameSettings.KeyPrefix;
            GameSettings.KeyPrefix = "test_switch_";
            ForgetSettings();

            yield return SceneManager.LoadSceneAsync("Game");
            yield return null;
            _game = Object.FindAnyObjectByType<ToyGame>();
            _offers = Object.FindAnyObjectByType<RewardOffers>();
            _testAd = Object.FindAnyObjectByType<TestAd>();
        }

        [UnityTearDown]
        public IEnumerator Unload()
        {
            Object.Destroy(_game.gameObject); // so leaving Play mode does not log this run
            yield return null;
            PlaytestLog.FilePath = _realLog;
            ForgetSave();
            SaveFile.Folder = _realSave;
            PlayerPrefs.DeleteKey(FallenLanterns.Key);
            FallenLanterns.Key = _realLanterns;
            PlayerPrefs.DeleteKey(ToyGame.RunsKey);
            PlayerPrefs.DeleteKey(ToyGame.RunsKey + "_pending_row");
            ToyGame.RunsKey = _realRuns;
            ForgetSettings();
            GameSettings.KeyPrefix = _realSwitches;
            InputSystem.RemoveDevice(_screen);
            InputSystem.RemoveDevice(_keys);
            InputSystem.RemoveDevice(_sensor);
            InputSystem.settings.backgroundBehavior = _background;
            InputSystem.settings.editorInputBehaviorInPlayMode = _editorInput;
        }

        private static void ForgetSave()
        {
            if (Directory.Exists(SaveFile.Folder)) Directory.Delete(SaveFile.Folder, true);
        }

        private static void ForgetSettings()
        {
            foreach (GameSwitch which in System.Enum.GetValues(typeof(GameSwitch))) PlayerPrefs.DeleteKey(GameSettings.KeyPrefix + which);
            PlayerPrefs.DeleteKey(GameSettings.KeyPrefix + "tilt_level");
            PlayerPrefs.DeleteKey(GameSettings.KeyPrefix + "tilt_center");
        }

        /// <summary>Leans a phone that is held 40 degrees back. Right edge down is positive.</summary>
        private IEnumerator Lean(float degrees)
        {
            Vector3 back = Quaternion.Euler(40f, 0f, 0f) * Vector3.down;
            float lean = degrees * Mathf.Deg2Rad;
            InputSystem.QueueDeltaStateEvent(_sensor.acceleration, back * Mathf.Cos(lean) + Vector3.right * Mathf.Sin(lean));
            yield return new WaitForSecondsRealtime(0.5f);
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

            var flame = GameObject.Find("Flame 3").GetComponent<Image>();
            Sprite lit = flame.sprite;
            int flips = 0;
            bool burned = true;
            for (float t = 0f; t < 20f && !first.Ended; t += Time.deltaTime)
            {
                yield return null;
                if (flame.sprite == lit == burned) continue;
                burned = !burned;
                flips++;
            }
            Assert.IsTrue(first.Ended, "standing still loses all three flames to the Blaze");
            Assert.IsFalse(burned);
            Assert.GreaterOrEqual(flips, 3, "a lost flame blinks before it stays dark");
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
            StringAssert.Contains(",1,True,Tilt 3,", log[1], "the first run uses the fixed opening");
            StringAssert.Contains(",Blaze,", log[1]);
        }

        [UnityTest]
        public IEnumerator EveryFingerOnTheButtonCountsAlsoBesideItAndWhileAnotherIsDown()
        {
            yield return Tap(Middle("Climb"));
            yield return new WaitForSeconds(0.2f);
            Climber hero = _game.Run.Hero;
            var button = Object.FindAnyObjectByType<HookButton>();
            Assert.IsTrue(button.Bright, "a ring is framed");
            var corners = new Vector3[4];
            ((RectTransform)button.transform).GetWorldCorners(corners);
            float unit = (corners[2].x - corners[0].x) / 48f;
            Vector2 middle = Middle("Hook Button");

            int first = _nextTouch++, second = _nextTouch++;
            Touch(first, TouchPhase.Began, new Vector2(corners[0].x - 10f * unit, middle.y)); // a thumb that slipped to the left
            for (int i = 0; i < 5 && hero.Hooks == 0; i++) yield return null;
            Assert.AreEqual(1, hero.Hooks, "just beside the button is close enough");

            for (float t = 0f; t < 2f && hero.State != HookState.Swinging; t += Time.deltaTime) yield return null;
            Touch(first, TouchPhase.Ended, middle);
            for (float t = 0f; t < 1f && !hero.TapHooks; t += Time.deltaTime) yield return null;
            Touch(first = _nextTouch++, TouchPhase.Began, new Vector2(Screen.width - 1f, 1f)); // the corner of the screen
            for (int i = 0; i < 5 && hero.Hooks == 1; i++) yield return null;
            Assert.AreEqual(2, hero.Hooks, "the corner behind the button counts");

            // The first thumb stays down while the other one taps.
            for (float t = 0f; t < 2f && hero.State != HookState.Swinging; t += Time.deltaTime) yield return null;
            Assert.AreEqual(HookState.Swinging, hero.State);
            Touch(second, TouchPhase.Began, middle);
            yield return null;
            yield return null;
            Touch(second, TouchPhase.Ended, middle);
            for (int i = 0; i < 10 && hero.State == HookState.Swinging; i++) yield return null;
            Assert.AreEqual(HookState.Ready, hero.State, "the newest finger lifted");
            for (float t = 0f; t < 1f && !hero.TapHooks; t += Time.deltaTime) yield return null;
            Assert.IsTrue(hero.TapHooks);
            Touch(second = _nextTouch++, TouchPhase.Began, middle);
            for (int i = 0; i < 5 && hero.Hooks == 2; i++) yield return null;
            Assert.AreEqual(3, hero.Hooks, "a second thumb is never ignored");
            Touch(first, TouchPhase.Ended, middle);
            Touch(second, TouchPhase.Ended, middle);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ATapShorterThanAFrameStillHooksOnASlowPhone()
        {
            yield return Tap(Middle("Climb"));
            yield return new WaitForSeconds(0.2f);
            Climber hero = _game.Run.Hero;
            int vSync = QualitySettings.vSyncCount;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 20;
            try
            {
                for (int tap = 1; tap <= 3; tap++)
                {
                    for (float t = 0f; t < 2f && !hero.TapHooks; t += Time.deltaTime) yield return null;
                    Assert.IsTrue(hero.TapHooks, "a ring is in reach");
                    int id = _nextTouch++;
                    Touch(id, TouchPhase.Began, Middle("Hook Button"));
                    Touch(id, TouchPhase.Ended, Middle("Hook Button"));
                    for (int i = 0; i < 5 && hero.Hooks + hero.CleanCatches < tap; i++) yield return null; // right after a launch a tap is a clean catch
                    Assert.AreEqual(tap, hero.Hooks + hero.CleanCatches, "down and up between two frames is a tap");
                }
                Assert.Greater(Time.unscaledDeltaTime, 0.04f, "the frames really were slow");
            }
            finally
            {
                QualitySettings.vSyncCount = vSync;
                Application.targetFrameRate = 60;
            }
        }

        [UnityTest]
        public IEnumerator TheButtonShowsWhenATapHooksNothing()
        {
            yield return Tap(Middle("Climb"));
            Climber hero = _game.Run.Hero;
            var button = Object.FindAnyObjectByType<HookButton>();
            var face = button.GetComponent<Image>();
            yield return new WaitForSeconds(0.2f);
            Sprite ready = face.sprite;
            yield return Lean(20f);
            for (float t = 0f; t < 3f && hero.TapHooks; t += Time.deltaTime) yield return null;
            yield return null;
            Assert.IsFalse(button.Bright, "at the wall, the first ring is too far to the side");
            Sprite dim = face.sprite;
            Assert.AreNotSame(ready, dim);

            Touch(_nextTouch, TouchPhase.Began, Middle("Hook Button"));
            for (int i = 0; i < 5 && hero.EmptyTaps == 0; i++) yield return null;
            Assert.AreEqual(1, hero.EmptyTaps);
            Assert.AreNotSame(dim, face.sprite, "a failed tap is answered too");
            Image fill = button.transform.GetChild(0).GetComponent<Image>();
            Assert.IsTrue(fill.enabled, "the hand fills up again");
            float before = fill.fillAmount;
            yield return new WaitForSeconds(0.2f);
            Assert.Greater(fill.fillAmount, before);
            Touch(_nextTouch++, TouchPhase.Ended, Middle("Hook Button"));
            yield return new WaitForSeconds(0.6f);
            Assert.IsFalse(fill.enabled);
        }

        [UnityTest]
        public IEnumerator HoldingTheButtonSwingsAndReleaseLaunches()
        {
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
        public IEnumerator TiltingThePhoneSteersFromTheChosenCenterAndTapsBesideTheButtonDoNothing()
        {
            var tilt = Object.FindAnyObjectByType<TiltInput>();
            yield return Lean(0f);
            Assert.IsTrue(_sensor.enabled, "the game switches the sensor on");
            yield return Tap(Middle("Climb"));
            Climber hero = _game.Run.Hero;
            float x = hero.Position.x;
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(x, hero.Position.x, "a level phone stands still");
            yield return Tap(new Vector2(Screen.width * 0.3f, Screen.height * 0.4f));
            Assert.AreEqual(0, hero.Hooks + hero.EmptyTaps, "only the button hooks");
            yield return Lean(10f);
            Assert.Greater(hero.Position.x, x + 0.1f);
            Assert.That(tilt.Steer, Is.InRange(0.2f, 0.9f), "half a lean is half the speed");

            yield return Tap(Middle("Pause"));
            yield return Tap(Middle("Pause Settings"));
            yield return Tap(Middle("Set Center"));
            Assert.AreEqual(0f, tilt.Steer, "the way he holds it now is straight");
            yield return Tap(Middle("Tilt Speed"));
            Assert.AreEqual(3, GameSettings.TiltLevel);
            yield return Tap(Middle("Done"));
            yield return Tap(Middle("Resume"));
            yield return new WaitForSeconds(0.3f);
            x = hero.Position.x;
            yield return Lean(0f);
            Assert.Less(hero.Position.x, x - 0.1f, "from the new center this is to the left");

            yield return Tap(Middle("Pause"));
            yield return Tap(Middle("Pause Settings"));
            yield return Tap(Middle("Reset Center"));
            Assert.AreEqual(0f, tilt.Steer);
            Assert.AreEqual(0f, GameSettings.TiltCenter);
        }

        [UnityTest]
        public IEnumerator TheKeyboardSteersHooksAndSwingsButNeverPressesTheResultPanel()
        {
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
        }

        [UnityTest]
        public IEnumerator APauseFreezesTheRunAndTheTapNeitherHooksNorSteers()
        {
            yield return Tap(Middle("Climb"));
            yield return new WaitForSeconds(0.2f);
            yield return Tap(Middle("Hook Button"));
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
            yield return Tap(Middle("Climb"));
            yield return new WaitForSeconds(0.2f);
            yield return Tap(Middle("Hook Button"));
            Assert.IsTrue(_game.Run.Started);

            _game.SendMessage("OnApplicationPause", true);
            Assert.AreEqual(GameScreen.Pause, _game.Shown);
            _game.Run.Pot.Bank(40);
            _game.SendMessage("OnApplicationPause", true);
            Assert.AreEqual((1, 40), (SaveFile.Load().runs, SaveFile.Load().coins), "saved, in case the phone closes the app now");
            Assert.IsFalse(File.Exists(PlaytestLog.FilePath));

            yield return null;
            yield return Tap(Middle("End Run"));
            Assert.AreEqual(GameScreen.Results, _game.Shown);
            Assert.AreEqual((1, 40), (SaveFile.Load().runs, SaveFile.Load().coins), "the same run, not a second one");
            Assert.AreEqual(2, File.ReadAllLines(PlaytestLog.FilePath).Length, "a header and one run");

            yield return new WaitForSeconds(0.9f);
            yield return Tap(Middle("Back To Tower"));
            Assert.AreEqual(GameScreen.Menu, _game.Shown);
        }

        [UnityTest]
        public IEnumerator CoinsAddUpOverRunsAlsoWhenTheDiskRefusedOnce()
        {
            string good = SaveFile.Folder;
            int earned = 0;
            for (int run = 1; run <= 3; run++)
            {
                yield return Tap(Middle(run == 1 ? "Climb" : "Climb Again"));
                yield return new WaitForSeconds(0.2f);
                yield return Tap(Middle("Hook Button"));
                Assert.IsTrue(_game.Run.Started);
                _game.Run.Pot.Bank(10);
                if (run == 2)
                {
                    SaveFile.Folder = Path.Combine(good, "missing");
                    LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("Progress not saved"));
                }
                yield return Tap(Middle("Pause"));
                yield return Tap(Middle("End Run"));
                SaveFile.Folder = good;
                Assert.AreEqual(GameScreen.Results, _game.Shown);
                Assert.AreEqual(run == 2 ? 1 : run, SaveFile.Load().runs);
                earned += _game.Run.Pot.Banked; // he may also reach a lantern of the run before
                yield return new WaitForSeconds(0.9f);
            }
            Assert.GreaterOrEqual(earned, 30);
            Assert.AreEqual(earned, FromRuns(SaveFile.Load()));
        }

        /// <summary>His coins without what the windows paid.</summary>
        private static int FromRuns(PlayerSave save)
        {
            var tuning = Resources.FindObjectsOfTypeAll<ClimbTuning>()[0];
            return save.coins - save.windows.Sum(window => Windows.Coins(window, tuning));
        }

        [UnityTest]
        public IEnumerator ALanternBoughtBeforeTheFirstClimbIsCarriedAndStaysPaid()
        {
            SaveFile.Write(new PlayerSave { coins = 300, bestHeight = 250, runs = 5, windows = { 0 }, windowsShown = 1 });
            yield return Restart();
            yield return Tap(Middle("Lanterns"));
            Assert.AreEqual(GameScreen.Lanterns, _game.Shown);
            yield return Tap(Middle("Firework Button"));
            Assert.AreEqual(300, SaveFile.Load().coins, "too high up still");
            yield return Tap(Middle("Fan Button"));
            yield return Tap(Middle("Fan Button"));
            Assert.AreEqual(50, SaveFile.Load().coins, "bought once");
            yield return Tap(Middle("Lanterns Done"));

            yield return Tap(Middle("Climb"));
            Assert.AreEqual(LanternKind.Fan, _game.Run.Lantern.Kind);
            yield return new WaitForSeconds(0.2f);
            yield return Tap(Middle("Hook Button"));
            yield return new WaitForSeconds(0.2f);
            Assert.GreaterOrEqual(_game.Run.Lantern.Sparks.Count, 3);
            yield return Tap(Middle("Pause"));
            yield return Tap(Middle("End Run"));
            int earned = _game.Run.Pot.Banked;
            StringAssert.Contains(",Fan,,,", File.ReadAllLines(PlaytestLog.FilePath).Last());

            yield return Restart();
            Assert.AreEqual((30 + earned, LanternKind.Fan), (FromRuns(SaveFile.Load()), SaveFile.Load().Carried)); // the 20 of his first window are in the 300
            Assert.AreEqual(LanternKind.Fan, _game.Run.Lantern.Kind);
        }

        [UnityTest]
        public IEnumerator AFlameBoughtInTheShopIsThereInTheNextRunAndStaysPaid()
        {
            SaveFile.Write(new PlayerSave { coins = 200, runs = 5 });
            yield return Restart();
            yield return Tap(Middle("Upgrades"));
            Assert.AreEqual(GameScreen.Upgrades, _game.Shown);
            yield return Tap(Middle("LongArm Button"));
            Assert.AreEqual(200, SaveFile.Load().coins, "not earned yet");
            yield return Tap(Middle("ExtraFlame Button"));
            yield return Tap(Middle("ExtraFlame Button"));
            Assert.AreEqual(50, SaveFile.Load().coins, "the second level costs more than he has");
            yield return Tap(Middle("Upgrades Done"));
            yield return Tap(Middle("Climb"));
            Assert.AreEqual((4, 4), (_game.Run.Flames, _game.Run.MostFlames));
            Assert.AreEqual(4, Enumerable.Range(1, 6).Count(i => GameObject.Find("Flame " + i).GetComponent<UnityEngine.UI.Image>().enabled));

            yield return Restart();
            Assert.AreEqual((50, 4), (SaveFile.Load().coins, _game.Run.Flames));
        }

        [UnityTest]
        public IEnumerator NewAvatarsAreShownOneByOneWornAndKept()
        {
            // One earned already, and one a single meter away.
            SaveFile.Write(new PlayerSave { runs = 5, climbed = 4999, bosses = 1 });
            yield return Restart();
            Assert.AreEqual(GameScreen.NewAvatar, _game.Shown, "one was earned but never shown");
            Assert.AreEqual(Song.Menu, Object.FindAnyObjectByType<MusicPlayer>().Playing);
            yield return Tap(Middle("New Avatar Screen/Panel"));
            Assert.IsNull(GameObject.Find("Wear New"), "a panic tap does not skip the show");
            yield return new WaitForSecondsRealtime(1.6f);
            yield return Tap(Middle("Wear Later"));
            Assert.AreEqual(GameScreen.Menu, _game.Shown);
            Assert.AreEqual((1, AvatarKind.Lamplighter), (SaveFile.Load().avatarsShown, SaveFile.Load().Worn));

            yield return Tap(Middle("Climb"));
            yield return new WaitForSeconds(0.2f);
            yield return Tap(Middle("Hook Button"));
            for (float t = 0f; t < 5f && _game.Run.Height < 1; t += Time.deltaTime) yield return null;
            yield return Tap(Middle("Pause"));
            yield return Tap(Middle("End Run"));
            Assert.AreEqual(GameScreen.NewAvatar, _game.Shown, "also when he gives up");
            ClimbRun run = _game.Run;
            var sounds = Object.FindAnyObjectByType<SoundPlayer>();
            int heard = 0;
            for (float t = 0f; t < 1.6f; t += Time.unscaledDeltaTime)
            {
                heard = Mathf.Max(heard, sounds.Playing);
                yield return null;
            }
            Assert.Greater(heard, 0, "the pause before does not hold its sounds");
            yield return Tap(Middle("Wear New"));
            Assert.AreEqual(GameScreen.Results, _game.Shown);
            Assert.AreSame(run, _game.Run, "the results are of the same run");
            Assert.AreEqual(4999 + run.Height, SaveFile.Load().climbed, "counted once");

            yield return Restart();
            Assert.AreEqual(GameScreen.Menu, _game.Shown, "never shown twice");
            Assert.AreEqual(AvatarKind.Sweep, SaveFile.Load().Worn);
            yield return Tap(Middle("Climb"));
            yield return null;
            StringAssert.StartsWith("hero_sweep_", GameObject.Find("Hero/Body/Figure").GetComponent<SpriteRenderer>().sprite.name);
        }

        [UnityTest]
        public IEnumerator AnOldSaveShowsAllItEarnedOneAfterTheOther()
        {
            const string json = "{\"version\":1,\"number\":3,\"coins\":7000,\"bestHeight\":1700,\"runs\":20}";
            File.WriteAllText(SaveFile.PathOf(0), Hash128.Compute(json) + "\n" + json);
            yield return Restart();
            Assert.AreEqual(GameScreen.NewAvatar, _game.Shown);
            Assert.AreEqual("COOK", GameObject.Find("New Avatar Screen/Panel").GetComponentsInChildren<Text>(true).First(t => t.name == "Name").text);
            yield return new WaitForSecondsRealtime(1.6f);
            yield return Tap(Middle("Wear Later"));
            Assert.AreEqual(GameScreen.NewAvatar, _game.Shown, "the next one");
            yield return new WaitForSecondsRealtime(1.6f);
            yield return Tap(Middle("Wear New"));
            Assert.AreEqual(GameScreen.Menu, _game.Shown);

            yield return Restart();
            Assert.AreEqual(GameScreen.Menu, _game.Shown);
            PlayerSave save = SaveFile.Load();
            Assert.AreEqual((AvatarKind.Librarian, 2, 7000, 1700), (save.Worn, save.avatars.Count, FromRuns(save), save.bestHeight));
        }

        [UnityTest]
        public IEnumerator TheAvatarScreenWearsOnlyWhatIsHis()
        {
            SaveFile.Write(new PlayerSave { runs = 5, climbed = 6000, avatars = { AvatarKind.Sweep }, avatarsShown = 1 });
            yield return Restart();
            yield return Tap(Middle("Avatars"));
            Assert.AreEqual(GameScreen.Avatars, _game.Shown);
            yield return Tap(Middle("Knight Alcove"));
            Assert.AreEqual("KNIGHT", GameObject.Find("Avatars Screen/Panel/Name").GetComponent<Text>().text);
            Assert.AreEqual("0/50", GameObject.Find("Avatars Screen/Panel/Progress").GetComponent<Text>().text);
            yield return Tap(Middle("Wear"));
            Assert.AreEqual(AvatarKind.Lamplighter, SaveFile.Load().Worn, "still locked");
            yield return Tap(Middle("Sweep Alcove"));
            yield return Tap(Middle("Wear"));
            Assert.AreEqual(AvatarKind.Sweep, SaveFile.Load().Worn);
            yield return Tap(Middle("Avatars Done"));
            Assert.AreEqual(GameScreen.Menu, _game.Shown);
        }

        [UnityTest]
        public IEnumerator TheStudioVideoPlaysInItsOwnShapeAndLeadsToTheMenu()
        {
            yield return SceneManager.LoadSceneAsync("Intro");
            var video = Object.FindAnyObjectByType<VideoPlayer>();
            var picture = Object.FindAnyObjectByType<RawImage>();
            for (float t = 0f; t < 4f && !(picture.enabled && video.time > 1.6f); t += Time.deltaTime) yield return null;
            Assert.IsTrue(picture.enabled);
            Rect rect = picture.rectTransform.rect, screen = ((RectTransform)picture.transform.parent).rect;
            Assert.AreEqual((float)video.width / video.height, rect.width / rect.height, 0.001f);
            Assert.IsTrue(rect.width >= screen.width - 0.01f && rect.height >= screen.height - 0.01f, "no bars beside it");
            yield return UntilTheGame(6f);
            Assert.AreEqual(GameScreen.Menu, _game.Shown);
        }

        [UnityTest]
        public IEnumerator APhoneThatCannotPlayTheVideoGetsTheGame()
        {
            LogAssert.ignoreFailingMessages = true; // the player complains about the file, as it should
            void Break(Scene scene, LoadSceneMode mode)
            {
                var video = Object.FindAnyObjectByType<VideoPlayer>();
                video.source = VideoSource.Url;
                video.url = "file:///nowhere.mp4";
            }
            SceneManager.sceneLoaded += Break; // comes before its Start
            AsyncOperation loading = SceneManager.LoadSceneAsync("Intro");
            loading.completed += _ => SceneManager.sceneLoaded -= Break;
            yield return loading;
            yield return UntilTheGame(3.5f);
            LogAssert.ignoreFailingMessages = false;
        }

        private IEnumerator UntilTheGame(float most)
        {
            for (float t = 0f; t < most && SceneManager.GetActiveScene().name != "Game"; t += Time.deltaTime) yield return null;
            Assert.AreEqual("Game", SceneManager.GetActiveScene().name);
            yield return null;
            _game = Object.FindAnyObjectByType<ToyGame>();
        }

        private IEnumerator Restart()
        {
            Object.DestroyImmediate(_game.gameObject);
            yield return SceneManager.LoadSceneAsync("Game");
            yield return null;
            _game = Object.FindAnyObjectByType<ToyGame>();
        }

        /// <summary>Hooks once and hangs about until the last flame is out.</summary>
        private IEnumerator ClimbUntilTheEnd()
        {
            yield return Tap(Middle("Hook Button"));
            for (float t = 0f; t < 20f && !_game.Run.Ended; t += Time.deltaTime) yield return null;
            Assert.IsTrue(_game.Run.Ended);
            yield return new WaitForSeconds(1.3f);
        }

        private IEnumerator WatchTheAd()
        {
            Assert.IsNull(GameObject.Find("Close Ad"), "the reward waits for the end of the ad");
            yield return new WaitForSecondsRealtime(TestAd.Length + 0.2f);
            yield return Tap(Middle("Close Ad"));
        }

        [UnityTest]
        public IEnumerator ASecondWindGoesOnWithTheSameRunOnceAndItCountsOnce()
        {
            _offers.Ads = _testAd;
            yield return Tap(Middle("Climb"));
            ClimbRun run = _game.Run;
            yield return ClimbUntilTheEnd();
            Assert.AreEqual(GameScreen.SecondWind, _game.Shown);
            Assert.AreEqual(1, SaveFile.Load().runs, "saved already, he may never come back from the ad");

            yield return Tap(Middle("Go On"));
            yield return Tap(Middle("Close Ad Early"));
            Assert.AreEqual(GameScreen.SecondWind, _game.Shown, "an ad closed early gives nothing");
            Assert.IsTrue(run.Ended);

            yield return Tap(Middle("Go On"));
            Hold(Key.Escape);
            yield return null;
            Hold();
            yield return WatchTheAd();
            Assert.AreEqual(GameScreen.Climb, _game.Shown);
            Assert.AreSame(run, _game.Run);
            Assert.IsFalse(run.Ended);
            Assert.AreEqual(1, run.Flames);

            yield return ClimbUntilTheEnd();
            Assert.AreEqual(GameScreen.Results, _game.Shown, "once per run");
            Assert.AreEqual(1, SaveFile.Load().runs);
            Assert.AreEqual(2, File.ReadAllLines(PlaytestLog.FilePath).Length, "a header and one run");
        }

        /// <summary>Answers at once, and twice.</summary>
        private sealed class HastyAds : IAdService
        {
            public bool Seen = true;
            public bool Ready => true;
            public int Shown;

            public void Show(AdPlace place, System.Action<bool> done)
            {
                Shown++;
                done(Seen);
                done(true);
            }
        }

        [UnityTest]
        public IEnumerator AnAdPaysOnceAlsoWhenItsServiceAnswersTwiceAndNothingWhenItFailed()
        {
            var ads = new HastyAds { Seen = false };
            _offers.Ads = ads;
            yield return Tap(Middle("Upgrades"));
            yield return Tap(Middle("Upgrades Done")); // the menu fills its buttons as it opens
            yield return Tap(Middle("Night Crate"));
            Assert.AreEqual((1, 0, false), (ads.Shown, SaveFile.Load().coins, _offers.Watching));
            ads.Seen = true;
            yield return Tap(Middle("Night Crate"));
            Assert.AreEqual((2, 150), (ads.Shown, SaveFile.Load().coins));
            Assert.IsNull(GameObject.Find("Night Crate"), "until tomorrow");
        }

        /// <summary>The game as it ships: no service, so no button and no offer anywhere.</summary>
        [UnityTest]
        public IEnumerator WithoutAnAdServiceNothingAsksForAnAd()
        {
            Assert.IsNull(_offers.Ads);
            AdButton[] all = Object.FindObjectsByType<AdButton>(FindObjectsInactive.Include);
            Assert.AreEqual(8, all.Length);
            void None() => Assert.IsFalse(all.Any(button => button.isActiveAndEnabled), _game.Shown.ToString());
            None();
            yield return Tap(Middle("Lanterns"));
            None();
            yield return Tap(Middle("Lanterns Done"));
            yield return Tap(Middle("Climb"));
            yield return ClimbUntilTheEnd();
            Assert.AreEqual(GameScreen.Results, _game.Shown);
            None();
        }

        [UnityTest]
        public IEnumerator HowToPlayOpensFromTheMenuTurnsItsPagesAndCloses()
        {
            Image dot = GameObject.Find("How To Play/Dot").GetComponent<Image>();
            Assert.IsTrue(dot.enabled, "a new player is told where help is");
            Assert.IsEmpty(Object.FindObjectsByType<FlipBook>());
            var pages = (HowToPage[])System.Enum.GetValues(typeof(HowToPage));
            for (int time = 0; time < 2; time++)
            {
                yield return Tap(Middle("How To Play"));
                Assert.AreEqual(GameScreen.HowTo, _game.Shown);
                Assert.IsNull(GameObject.Find("Help Back"));
                foreach (HowToPage page in pages)
                {
                    Assert.AreEqual(HowToWords.Title(page), GameObject.Find("Topic").GetComponent<Text>().text);
                    Assert.AreEqual(1, Object.FindObjectsByType<FlipBook>().Length);
                    Assert.IsNotNull(GameObject.Find(page + " Page"));
                    if (page != pages[^1]) yield return Tap(Middle("Help Next"));
                }
                Assert.IsNull(GameObject.Find("Help Next"));
                yield return Tap(Middle("Help Back"));
                Assert.IsNotNull(GameObject.Find(pages[^2] + " Page"));
                if (time == 0) yield return Tap(Middle("Help Done"));
                else
                {
                    Hold(Key.Escape);
                    yield return null;
                    Hold();
                    yield return null;
                }
                Assert.AreEqual(GameScreen.Menu, _game.Shown);
                Assert.IsFalse(dot.enabled);
                Assert.IsEmpty(Object.FindObjectsByType<FlipBook>(), "nothing moves behind the other screens");
            }
        }

        [UnityTest]
        public IEnumerator AStepOfMasteryIsPaidInTheLanternShopAndFiresFaster()
        {
            ClimbTuning tuning = _game.Run.Tuning();
            SaveFile.Write(new PlayerSave { runs = 5, coins = 300, sparked = { 30 }, windows = Enumerable.Range(0, 40).ToList(), windowsShown = 40 });
            yield return Restart();
            float slow = tuning.lanterns[0].interval;
            Assert.IsTrue(GameObject.Find("Lanterns/Dot").GetComponent<Image>().enabled);
            yield return Tap(Middle("Lanterns"));
            yield return Tap(Middle("Mastery Button"));
            yield return Tap(Middle("Mastery Button"));
            Assert.AreEqual((50, 1), (SaveFile.Load().coins, SaveFile.Load().mastery[0]), "the next step needs more foes");
            Assert.Less(_game.Run.Tuning().lanterns[0].interval, slow);
        }

        [UnityTest]
        public IEnumerator SayingNoToASecondWindShowsTheResults()
        {
            _offers.Ads = _testAd;
            yield return Tap(Middle("Climb"));
            yield return ClimbUntilTheEnd();
            yield return Tap(Middle("No Second Wind"));
            Assert.AreEqual(GameScreen.Results, _game.Shown);
            Assert.IsFalse(_game.Playing);
            StringAssert.Contains(",Blaze,", File.ReadAllLines(PlaytestLog.FilePath)[1]);
        }

        [UnityTest]
        public IEnumerator TheNightCratePaysOnceADayAndAHeadStartBurnsFromTheStart()
        {
            _offers.Ads = _testAd;
            SaveFile.Write(new PlayerSave { runs = 5 });
            Object.Destroy(_game.gameObject);
            yield return null;
            yield return SceneManager.LoadSceneAsync("Game");
            yield return null;
            _game = Object.FindAnyObjectByType<ToyGame>();
            Object.FindAnyObjectByType<RewardOffers>().Ads = Object.FindAnyObjectByType<TestAd>();
            yield return Tap(Middle("Upgrades"));
            yield return Tap(Middle("Upgrades Done")); // the menu fills its buttons as it opens

            yield return Tap(Middle("Night Crate"));
            yield return WatchTheAd();
            Assert.AreEqual(150, SaveFile.Load().coins);
            Assert.IsNull(GameObject.Find("Night Crate"), "until tomorrow");

            yield return Tap(Middle("Head Start"));
            Assert.AreEqual(GameScreen.HeadStart, _game.Shown);
            Wick wanted = Rewards.FirstWicks(SaveFile.Load(), Rewards.Today)[1];
            yield return Tap(Middle("Panel/Wick 1")); // the play screen has labels of that name
            yield return WatchTheAd();
            Assert.IsTrue(_game.Playing);
            CollectionAssert.AreEqual(new[] { wanted }, _game.Run.Wicks.Burning);
            Assert.AreEqual(150, SaveFile.Load().coins, "the crate is still there");
        }

        [UnityTest]
        public IEnumerator WithThePassTheResultsDoubleTheCoinsAtOnceAndOnlyOnce()
        {
            SaveFile.Write(new PlayerSave { pass = true, runs = 5, lanterns = { new FallenLantern { height = 8, bonus = 40, runsLeft = 2 } } });
            Object.Destroy(_game.gameObject);
            yield return null;
            yield return SceneManager.LoadSceneAsync("Game");
            yield return null;
            _game = Object.FindAnyObjectByType<ToyGame>();

            yield return Tap(Middle("Climb"));
            for (float t = 0f; t < 10f && _game.Run.Pot.Banked == 0; t += Time.deltaTime) yield return Tap(Middle("Hook Button"));
            int coins = _game.Run.Pot.Banked;
            Assert.Greater(coins, 0);
            _game.Pause();
            yield return null;
            yield return Tap(Middle("End Run"));
            yield return new WaitForSeconds(0.9f);
            coins = _game.Run.Pot.Banked;
            Assert.AreEqual(coins, FromRuns(SaveFile.Load()));
            yield return Tap(Middle("Double Coins"));
            Assert.AreEqual(2 * coins, FromRuns(SaveFile.Load()));
            Assert.IsNull(GameObject.Find("Double Coins"));
            yield return Tap(Middle("Climb Again"));
            Assert.IsTrue(_game.Playing);
            Assert.AreEqual(2 * coins, FromRuns(SaveFile.Load()));
        }

        [UnityTest]
        public IEnumerator ARunThePhoneClosedIsLoggedAtTheNextStart()
        {
            yield return Tap(Middle("Climb"));
            yield return new WaitForSeconds(0.2f);
            yield return Tap(Middle("Hook Button"));
            _game.Run.Pot.Bank(40);
            _game.SendMessage("OnApplicationPause", true);

            Object.DestroyImmediate(_game.gameObject); // closed without a word
            yield return SceneManager.LoadSceneAsync("Game");
            yield return null;
            _game = Object.FindAnyObjectByType<ToyGame>();
            string[] log = File.ReadAllLines(PlaytestLog.FilePath);
            Assert.AreEqual(2, log.Length, "a header and one run");
            StringAssert.Contains(",closed,", log[1]);

            yield return Tap(Middle("Climb"));
            yield return new WaitForSeconds(0.2f);
            yield return Tap(Middle("Hook Button"));
            _game.SendMessage("OnApplicationPause", true);
            Assert.AreEqual((2, 40 + _game.Run.Pot.Banked), (SaveFile.Load().runs, SaveFile.Load().coins), "it goes on from the closed run");
        }

        [UnityTest]
        public IEnumerator NewWindowsLightUpOnTheMenuOnceAndTheGoalsTellWhatLightsTheOthers()
        {
            SaveFile.Write(new PlayerSave { runs = 5, bestHeight = 600 });
            yield return Restart();
            var tower = Object.FindAnyObjectByType<MenuTower>();
            Assert.AreEqual(0, tower.Lit, "they wait until he looks");
            yield return new WaitForSecondsRealtime(1.3f);
            Assert.AreEqual(2, tower.Lit, "150 m and 500 m");
            Assert.AreEqual((2, 40), (SaveFile.Load().windowsShown, SaveFile.Load().coins));

            Assert.IsTrue(GameObject.Find("Goals/Dot").GetComponent<Image>().enabled, "today's tasks are new");
            yield return Tap(Middle("Goals"));
            Assert.AreEqual(GameScreen.Goals, _game.Shown);
            Assert.AreEqual(SaveFile.Load().tasks[0].Words, GameObject.Find("Task 1").GetComponent<Text>().text);
            Assert.AreEqual("LIBRARY 0/10", GameObject.Find("Floor").GetComponent<Text>().text, "1,000 m is the closest");
            yield return Tap(Middle("Lower Floor"));
            Assert.AreEqual("KITCHENS 2/10", GameObject.Find("Floor").GetComponent<Text>().text);
            yield return Tap(Middle("Goal 2"));
            Assert.AreEqual("X8 CHAIN", GameObject.Find("Goal Words").GetComponent<Text>().text);
            yield return Tap(Middle("Goal 1"));
            Assert.AreEqual("LIT", GameObject.Find("Goal Count").GetComponent<Text>().text);
            yield return Tap(Middle("Higher Floor"));
            Assert.AreEqual("REACH 1,000 M", GameObject.Find("Goal Words").GetComponent<Text>().text);
            yield return Tap(Middle("Goals Done"));
            Assert.AreEqual(GameScreen.Menu, _game.Shown);
            Assert.IsFalse(GameObject.Find("Goals/Dot").GetComponent<Image>().enabled, "he looked");
            Assert.AreEqual(2, tower.Lit, "shown once");
        }

        [UnityTest]
        public IEnumerator TheResultsCountUpAndLeadToTheShop()
        {
            yield return Tap(Middle("Climb"));
            yield return new WaitForSeconds(0.2f);
            yield return Tap(Middle("Hook Button"));
            _game.Run.Pot.Bank(60);
            yield return Tap(Middle("Pause"));
            yield return Tap(Middle("End Run"));
            Text coins = GameObject.Find("Results Screen/Stats").GetComponentsInChildren<Text>(true).Where(t => t.name == "Value").ElementAt(3);
            Assert.AreNotEqual(AvatarWords.Number(_game.Run.Pot.Banked), coins.text, "it runs up");
            yield return new WaitForSecondsRealtime(1f);
            Assert.AreEqual(AvatarWords.Number(_game.Run.Pot.Banked), coins.text);
            Assert.AreEqual("YOU CAN BUY", GameObject.Find("Next Goal/Head").GetComponent<Text>().text);
            yield return Tap(Middle("Goal Shop"));
            Assert.AreEqual(GameScreen.Upgrades, _game.Shown);

            // A price he cannot pay: the button shakes and stays where it was.
            var button = (RectTransform)GameObject.Find("ExtraFlame Button").transform;
            float home = button.anchoredPosition.x;
            int had = SaveFile.Load().coins;
            yield return Tap(Middle("ExtraFlame Button"));
            Assert.AreNotEqual(home, button.anchoredPosition.x);
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.AreEqual((home, had), (button.anchoredPosition.x, SaveFile.Load().coins));
            yield return Tap(Middle("Upgrades Done"));
            Assert.AreEqual(GameScreen.Menu, _game.Shown);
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
            music.PlayFloor(0);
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
            music.PlayBoss();
            yield return new WaitForSecondsRealtime(1f);
            Assert.AreEqual(0f, music.LayerLevel(Heat.Cold));
            music.BackToFloor();
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.AreEqual(1f, music.LayerLevel(Heat.White), "the floor's song went on in silence");
        }

        [UnityTest]
        public IEnumerator ANewFloorFadesToItsOwnSongAndTheOldOneStops()
        {
            var music = Object.FindAnyObjectByType<MusicPlayer>();
            _game.enabled = false;
            music.Heat = Heat.White;
            foreach (int floor in new[] { 0, 1, 2, 0 })
            {
                music.PlayFloor(floor);
                yield return new WaitForSecondsRealtime(1.5f);
                Assert.AreEqual(floor, music.Floor);
                Assert.AreEqual(1f, music.LayerLevel(Heat.White));
                AudioSource[] heard = music.GetComponents<AudioSource>().Where(s => s.isPlaying).ToArray();
                Assert.AreEqual(4, heard.Length, "only the layers of this floor still run");
                music.PlayBoss();
                yield return new WaitForSecondsRealtime(1.2f);
                Assert.AreEqual(0f, music.LayerLevel(Heat.White));
                Assert.AreEqual(5, music.GetComponents<AudioSource>().Count(s => s.isPlaying), "the boss and the silent layers");
                int[] at = Enumerable.Range(0, 4).Select(i => music.LayerPosition((Heat)i)).ToArray();
                Assert.Greater(at.Min(), 44100);
                Assert.LessOrEqual(at.Max() - at.Min(), 1024);
            }
        }

        [UnityTest]
        public IEnumerator TheSongComesBackAfterAHeadsetComesOrGoes()
        {
            var music = Object.FindAnyObjectByType<MusicPlayer>();
            _game.enabled = false;
            foreach (Song song in new[] { Song.Menu, Song.Floor, Song.Boss })
            {
                if (song == Song.Menu) music.PlayMenu();
                else if (song == Song.Floor) music.PlayFloor(1);
                else music.PlayBoss();
                yield return new WaitForSecondsRealtime(1.2f);
                Assert.IsTrue(AudioSettings.Reset(AudioSettings.GetConfiguration())); // what a new audio device does
                yield return new WaitForSecondsRealtime(0.5f);
                Assert.AreEqual(song, music.Playing);
                Assert.AreEqual(song == Song.Menu ? 1 : song == Song.Floor ? 4 : 5, music.GetComponents<AudioSource>().Count(s => s.isPlaying), song.ToString());
                if (song == Song.Menu) continue;
                int[] at = Enumerable.Range(0, 4).Select(i => music.LayerPosition((Heat)i)).ToArray();
                Assert.Greater(at.Min(), 0);
                Assert.LessOrEqual(at.Max() - at.Min(), 1024);
            }
        }

        [UnityTest]
        public IEnumerator APauseHoldsTheSoundsAndQuietsTheSong()
        {
            var player = Object.FindAnyObjectByType<SoundPlayer>();
            var music = Object.FindAnyObjectByType<MusicPlayer>();
            yield return Tap(Middle("Climb"));
            Assert.AreEqual(Song.Floor, music.Playing);
            player.Play(SoundId.BossBeaten);
            yield return null;
            bool Roars() => player.GetComponents<AudioSource>().Any(s => s.isPlaying && s.clip.name == "sound_boss-beaten");
            Assert.IsTrue(Roars());
            yield return Tap(Middle("Pause"));
            Assert.AreEqual(0, player.Playing);
            Assert.IsTrue(music.Quiet);
            yield return Tap(Middle("Pause Settings"));
            Assert.AreEqual(1, player.Playing, "a button still sounds");
            yield return Tap(Middle("Done"));
            yield return new WaitForSeconds(2.5f);
            Assert.IsFalse(Roars());
            yield return Tap(Middle("Resume"));
            Assert.IsTrue(Roars(), "it goes on where it stopped");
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
            effects.Take(beaten, "Stockpot");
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

            for (int i = 0; i < 12; i++) effects.Take(beaten, "Overdue");
            for (float t = 0f; t < 0.5f; t += Time.deltaTime)
            {
                yield return null;
                Assert.LessOrEqual(effects.BitsFlying, EffectView.MostBits);
            }
            effects.Clear();

            foreach (GameSwitch which in System.Enum.GetValues(typeof(GameSwitch))) GameSettings.Set(which, false);
            effects.Take(new[] { new Happening(RunEvent.Hurt, Vector2.zero) }, null);
            for (float t = 0f; t < 0.4f; t += Time.deltaTime)
            {
                yield return null;
                Assert.AreEqual(Vector2.zero, effects.CameraShift);
                Assert.IsFalse(effects.Flashing);
            }
        }
    }
}
