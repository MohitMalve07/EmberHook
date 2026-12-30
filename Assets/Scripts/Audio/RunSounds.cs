using System.Collections.Generic;
using UnityEngine;

namespace EmberHook
{
    /// <summary>Turns what happens in a climb into sound and picks the song. Reads the run and never changes it.</summary>
    public sealed class RunSounds : MonoBehaviour
    {
        private const float HealPitch = 1.5f; // a small flame
        private const float StreakTime = 0.6f;
        private const float GrowlLoudness = 0.4f;
        private const float GrowlEase = 6f;
        private const int GrowlRank = 140;
        private const float LetGoPitch = 0.7f;
        private const float TapPitch = 1.5f;
        private const float NoPitch = 0.55f;
        private const int BigPay = 10;

        [SerializeField] private SoundSet set;
        [SerializeField] private SoundPlayer player;
        [SerializeField] private MusicPlayer music;

        private AudioSource _growl;
        private bool _climbing;
        private int _streak;
        private float _sinceCoin;

        private void Awake()
        {
            _growl = SoundPlayer.NewSource(gameObject);
            _growl.clip = set.blazeGrowl;
            _growl.loop = true;
            _growl.priority = 255 - GrowlRank;
        }

        public void ShowMenu()
        {
            music.Quiet = false;
            if (music.Playing == Song.Menu) return;
            Silence();
            music.PlayMenu();
        }

        public void StartClimb(ClimbRun run)
        {
            Silence();
            _climbing = true;
            music.Quiet = false;
            music.Heat = Heat.Cold;
            music.PlayFloor(set.IndexOf(run.Floor.name));
        }

        public void Hold(bool paused)
        {
            player.Hold(paused);
            music.Quiet = paused;
            if (paused) _growl.Pause();
            else _growl.UnPause();
        }

        /// <summary>A button. A price he cannot pay clinks low.</summary>
        public void Tap(bool works)
        {
            if (works) player.Play(SoundId.Step, TapPitch);
            else player.Play(SoundId.HookHit, NoPitch);
        }

        /// <summary>He bought something.</summary>
        public void Sold()
        {
            player.Play(SoundId.CoinRun);
            player.Play(SoundId.Brazier);
        }

        /// <summary>The climb is over. Its last sounds ring out over a quiet song.</summary>
        public void EndClimb()
        {
            music.Quiet = true;
            _climbing = false;
        }

        private void Silence()
        {
            _climbing = false;
            player.StopAll();
            _growl.Stop();
        }

        public void Draw(ClimbRun run, IReadOnlyList<Happening> happenings)
        {
            _sinceCoin += Time.deltaTime;
            for (int i = 0; i < happenings.Count; i++) Hear(run, happenings[i]);

            music.Heat = run.Heat;
            bool fighting = run.Fight != null && !run.Ended;
            int floor = set.IndexOf(run.Floor.name);
            if (!fighting && music.Playing == Song.Boss) music.BackToFloor();
            if (floor != music.Floor) music.PlayFloor(floor);
            if (fighting && music.Playing == Song.Floor) music.PlayBoss();
            Growl(run);
        }

        private void Hear(ClimbRun run, Happening happening)
        {
            switch (happening.What)
            {
                case RunEvent.HookHit:
                case RunEvent.CleanCatch:
                    player.Play(SoundId.HookHit, SoundRules.HookPitch(happening.Count));
                    break;
                case RunEvent.LetGo:
                    player.Play(SoundId.HookHit, LetGoPitch);
                    break;
                case RunEvent.Hurt when !run.Ended:
                    player.Play(SoundId.Hurt);
                    break;
                case RunEvent.LastFlameOut:
                    player.Play(SoundId.LastFlameOut);
                    break;
                case RunEvent.BossBeaten:
                    player.Play(SoundId.BossBeaten);
                    break;
                case RunEvent.BrazierLit:
                    player.Play(SoundId.Brazier);
                    if (happening.Count > 0) player.Play(SoundId.CoinRun, 1f, EffectView.FirstCoinLands);
                    break;
                case RunEvent.Healed:
                    player.Play(SoundId.Brazier, HealPitch);
                    break;
                case RunEvent.Warning:
                    player.Play(SoundId.WarningSoup + 3 * (int)run.Floor.boss + happening.Count - 1);
                    break;
                case RunEvent.EnemyWarning:
                    player.Play((EnemyKind)happening.Count switch
                    {
                        EnemyKind.PageMoth => SoundId.WarningMoth,
                        EnemyKind.FalseRing => SoundId.WarningFalseRing,
                        _ => SoundId.WarningImp
                    });
                    break;
                case RunEvent.Coin when happening.Count >= BigPay && run.Note == NoteKind.Treasure: // a chest
                    player.Play(SoundId.CoinRun);
                    break;
                case RunEvent.Coin:
                    _streak = _sinceCoin < StreakTime ? _streak + 1 : 0;
                    _sinceCoin = 0f;
                    player.Play(SoundId.Coin, SoundRules.CoinPitch(_streak));
                    break;
                case RunEvent.Fusion:
                    player.Play(SoundId.FusionLightning + happening.Count - 1);
                    break;
                case RunEvent.Spark:
                    player.Play(SoundId.Spark);
                    break;
                case RunEvent.Step:
                    player.Play(SoundId.Step);
                    break;
            }
        }

        private void Growl(ClimbRun run)
        {
            float goal = !_climbing || !run.Started ? 0f : SoundRules.Growl(run.Hero.FeetY - run.Blaze.Y) * GrowlLoudness;
            _growl.volume = Mathf.Lerp(_growl.volume, goal, 1f - Mathf.Exp(-GrowlEase * Time.deltaTime));
            if (goal > 0f && !_growl.isPlaying) _growl.Play();
            else if (goal <= 0f && _growl.volume < 0.005f && _growl.isPlaying) _growl.Stop();
        }
    }
}
