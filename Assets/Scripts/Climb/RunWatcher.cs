using System.Collections.Generic;
using UnityEngine;

namespace EmberHook
{
    /// <summary>What can be heard, seen or felt during a climb.</summary>
    public enum RunEvent
    {
        HookHit, Strike, Hurled, Burst, BlazeMeal, BrazierLit, HeatUp, Singed, Hurt, LastFlameOut, BossBeaten, Warning, Coin, Spark, Step,
        CleanCatch, LetGo, EnemyWarning, Fusion, Healed
    }

    public readonly struct Happening
    {
        public readonly RunEvent What;
        public readonly Vector2 At;
        /// <summary>HookHit and CleanCatch: the chain with it. Warning: which attack of the boss, from 1. EnemyWarning: the EnemyKind. BrazierLit and Coin: the coins paid. Fusion: which one did its trick.</summary>
        public readonly int Count;
        /// <summary>Hurled: the body, which keeps falling.</summary>
        public readonly HurledBody Body;

        public Happening(RunEvent what, Vector2 at, int count = 0, HurledBody body = null)
        {
            What = what;
            At = at;
            Count = count;
            Body = body;
        }
    }

    /// <summary>
    /// Compares the run before and after each step and lists what happened, for sound and effects. It never changes the run.
    /// It has to look after every step, because a slow frame holds several and some facts last for one step only.
    /// </summary>
    public sealed class RunWatcher
    {
        private const float StepLength = 1.1f;

        private readonly List<Happening> _new = new();
        private readonly RunStats _seen = new();
        private HookState _state;
        private Heat _heat;
        private Vector2 _heroAt;
        private int _meals, _sparks, _banked;
        private float _walked;
        private bool _grounded, _warned, _ended, _beaming;

        /// <summary>Everything since the last Clear, in order.</summary>
        public IReadOnlyList<Happening> New => _new;

        public void Begin(ClimbRun run)
        {
            _new.Clear();
            Remember(run);
        }

        public void Clear() => _new.Clear();

        public void AfterStep(ClimbRun run)
        {
            Climber hero = run.Hero;
            RunStats now = run.Stats;
            if (_state == HookState.Flying && hero.State == HookState.Zipping) Add(RunEvent.HookHit, hero.Hooked.Position, hero.Chain + 1);
            if (hero.CaughtClean) Add(RunEvent.CleanCatch, hero.Position, hero.Chain);
            if (hero.LetGo) Add(RunEvent.LetGo, hero.Position);
            if (hero.ArrivedAt != null && IsStrike(hero.ArrivedAt.Kind)) Add(RunEvent.Strike, hero.ArrivedAt.Position);
            for (int i = run.Bodies.Count - (now.HookKills - _seen.HookKills); i < run.Bodies.Count; i++)
                _new.Add(new Happening(RunEvent.Hurled, run.Bodies[i].Position, 0, run.Bodies[i]));
            foreach (Vector2 at in run.Burst) Add(RunEvent.Burst, at);
            if (run.Blaze.Meals != _meals) Add(RunEvent.BlazeMeal, run.MealAt);
            if (run.Heat > _heat) Add(RunEvent.HeatUp, hero.Position);
            if (now.Singed != _seen.Singed) Add(RunEvent.Singed, hero.Position);
            // Not the flames: the Spare Candle and the Warm Heart can give one back in the same step.
            if (now.Hurts != _seen.Hurts) Add(RunEvent.Hurt, hero.Position);
            if (run.Ended && !_ended) Add(RunEvent.LastFlameOut, hero.Position);
            if (now.BossesBeaten != _seen.BossesBeaten) Add(RunEvent.BossBeaten, run.Tower.Boss.Center);
            bool warned = run.Fight != null && run.Fight.Warning;
            if (warned && !_warned) Add(RunEvent.Warning, run.Fight.Center, run.Fight.AttackNumber);
            foreach (Enemy enemy in run.Tower.Enemies)
                if (enemy.WarnsNow && !enemy.Gone) Add(RunEvent.EnemyWarning, enemy.Position, (int)enemy.Type);

            int paid = run.Pot.Banked - _banked;
            if (now.BraziersLit != _seen.BraziersLit) Add(RunEvent.BrazierLit, hero.LandedOn.Top, paid);
            else if (paid > 0) Add(RunEvent.Coin, hero.Position, paid);
            if (now.CandlesTaken != _seen.CandlesTaken) Add(RunEvent.Healed, hero.Position);
            if (run.Lantern.Fired != _sparks) Add(RunEvent.Spark, hero.Position);
            Fusions(run);
            Walk(hero);
            Remember(run);
        }

        /// <summary>Only when one does something, not each time it could.</summary>
        private void Fusions(ClimbRun run)
        {
            if (run.SinceArc == 0f && run.Arc.Count > 1) Tell(Fusion.ChainLightning, run.Arc[0]);
            if (run.Stats.HurlHits != _seen.HurlHits && run.Wicks.Has(Fusion.WreckingBall)) Tell(Fusion.WreckingBall, run.Hero.Position);
            if (run.Fished) Tell(Fusion.GoldFishing, run.Hero.Position);
            if (run.Lantern.Beaming && !_beaming) Tell(Fusion.Lighthouse, run.Hero.Position);

            void Tell(Fusion fusion, Vector2 at) => Add(RunEvent.Fusion, at, (int)fusion);
        }

        private void Walk(Climber hero)
        {
            _walked = hero.Grounded && _grounded ? _walked + Mathf.Abs(hero.Position.x - _heroAt.x) : 0f;
            if (hero.LandedOn == null && _walked < StepLength) return;
            _walked = 0f;
            Add(RunEvent.Step, hero.Position);
        }

        private void Remember(ClimbRun run)
        {
            _state = run.Hero.State;
            _heat = run.Heat;
            _heroAt = run.Hero.Position;
            _grounded = run.Hero.Grounded;
            _meals = run.Blaze.Meals;
            _sparks = run.Lantern.Fired;
            _banked = run.Pot.Banked;
            _warned = run.Fight != null && run.Fight.Warning;
            _ended = run.Ended;
            _beaming = run.Lantern.Beaming;
            _seen.HookKills = run.Stats.HookKills;
            _seen.HurlHits = run.Stats.HurlHits;
            _seen.CandlesTaken = run.Stats.CandlesTaken;
            _seen.Singed = run.Stats.Singed;
            _seen.BraziersLit = run.Stats.BraziersLit;
            _seen.BossesBeaten = run.Stats.BossesBeaten;
            _seen.HurtByBlaze = run.Stats.HurtByBlaze;
            _seen.HurtByEnemies = run.Stats.HurtByEnemies;
            _seen.HurtByBoss = run.Stats.HurtByBoss;
        }

        private void Add(RunEvent what, Vector2 at, int count = 0) => _new.Add(new Happening(what, at, count));

        /// <summary>Hooks that hit something, and slow time.</summary>
        private static bool IsStrike(TargetKind kind) =>
            kind is TargetKind.Enemy or TargetKind.Bolt or TargetKind.BossPart or TargetKind.BossWeakPoint;
    }
}
