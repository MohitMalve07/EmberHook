using UnityEngine;

namespace EmberHook
{
    // Everything the hero does to others and others do to the hero: strikes, thrown bodies, topples, wicks, the boss.
    public sealed partial class ClimbRun
    {
        private void Strike(Enemy enemy)
        {
            _struck = enemy;
            _slow = _tuning.hitSlow;
            enemy.Claimed = false;
            Hit(enemy);
            if (!Wicks.Has(Wick.DoubleKnot)) return;
            Enemy second = NearestHookable(enemy);
            if (second != null) Hit(second);
        }

        private void Hit(Enemy enemy)
        {
            enemy.Hook();
            if (enemy.Shielded) Strip(enemy);
            else if (enemy.Damage(_tuning.strikeDamage)) Kill(enemy, true);
        }

        private Enemy NearestHookable(Enemy struck)
        {
            Enemy nearest = null;
            float best = _tuning.doubleKnotReach;
            foreach (Enemy enemy in Tower.Enemies)
            {
                float distance = Vector2.Distance(enemy.Position, struck.Position);
                if (enemy == struck || enemy.Gone || !enemy.Hookable || distance > best) continue;
                nearest = enemy;
                best = distance;
            }
            return nearest;
        }

        private void Strip(Enemy enemy)
        {
            enemy.Strip();
            for (int i = 0; i < _tuning.shieldCoins; i++)
            {
                float side = _tuning.shieldCoins == 1 ? 0f : 2f * i / (_tuning.shieldCoins - 1) - 1f;
                // They rise with the hero, who can steer into them.
                _coins.Add(new LooseCoin { Position = enemy.Position, Velocity = new Vector2(side * 2f, _tuning.launchSpeed + 1f) });
            }
        }

        /// <summary>Every way an enemy can die ends here.</summary>
        /// <param name="byHook">The body is thrown down.</param>
        private void Kill(Enemy enemy, bool byHook)
        {
            enemy.Gone = true;
            if (byHook)
            {
                Stats.HookKills++;
                _bodies.Add(new HurledBody(enemy, _tuning.hurlSpeed));
            }
            else _burst.Add(enemy.Position);
            if (Wicks.Has(Wick.Wildfire)) Lantern.Burst(enemy.Position, Heat);
        }

        private void StepSparks()
        {
            float bossDamage = Lantern.Step(Hero.Position, Heat, Tower, _sparked, StepTime);
            if (bossDamage > 0f && Tower.Boss.Damage(bossDamage)) WinFight();
            foreach (Enemy enemy in _sparked)
            {
                bool hooked = enemy.SinceHooked <= _tuning.hookKillTime;
                if (!hooked) Stats.SparkKills++;
                Kill(enemy, hooked);
            }
        }

        private void StepBodies()
        {
            float limit = _tuning.shaftHalfWidth - BodyRadius;
            for (int b = _bodies.Count - 1; b >= 0; b--)
            {
                HurledBody body = _bodies[b];
                body.Velocity.y = Mathf.Max(body.Velocity.y - _tuning.gravity * StepTime, -_tuning.hurlMaxSpeed);
                body.Position += body.Velocity * StepTime;
                body.Position.x = Mathf.Clamp(body.Position.x, -limit, limit);

                for (int i = 0; i < Tower.Enemies.Count; i++)
                {
                    Enemy enemy = Tower.Enemies[i];
                    if (enemy.Gone || enemy.Claimed || !enemy.Hookable || !enemy.Touches(body.Position, BodyRadius) || !body.Hit.Add(enemy)) continue;
                    Stats.HurlHits++;
                    Pay(NoteKind.HurlHit, _tuning.hurlHitCoins);
                    if (Wicks.Has(Wick.BowlingBall))
                    {
                        Kill(enemy, false); // straight through, shield or not
                        continue;
                    }
                    body.Velocity.x = body.Position.x < enemy.Position.x ? -KnockSpeed : KnockSpeed;
                    if (enemy.Shielded) Strip(enemy);
                    else if (enemy.Damage(_tuning.strikeDamage)) Kill(enemy, false);
                }

                if (body.Position.y > Blaze.Y) continue;
                _bodies.RemoveAt(b);
                MealAt = body.Position;
                if (Blaze.Eat(Wicks.Has(Wick.BadTaste) ? _tuning.badTasteShove : 1f)) ThrowTreasure();
            }
        }

        private void ThrowTreasure()
        {
            if (_treasure != null) return; // one at a time
            float rise = Mathf.Max(TreasureRise, Hero.Position.y + TreasureRise - Blaze.Y);
            _treasureSpeed = Mathf.Sqrt(2f * TreasureGravity * rise);
            _treasure = new HookTarget(new Vector2(Hero.Position.x > 0f ? -1.5f : 1.5f, Blaze.Y), TargetKind.Treasure);
            Tower.AddTarget(_treasure);
        }

        private void StepTreasure()
        {
            if (_treasure == null || _treasure == Hero.Hooked) return; // it waits for the rope that caught it
            _treasureSpeed -= TreasureGravity * StepTime;
            _treasure.Position += Vector2.up * (_treasureSpeed * StepTime);
            if (_treasureSpeed > 0f || _treasure.Position.y > Blaze.Y) return;
            _treasure.Gone = true;
            _treasure = null;
        }

        private void TouchEnemies()
        {
            if (_struck != null && (_struck.Gone || !Touching(_struck))) _struck = null;
            for (int i = 0; i < Tower.Enemies.Count; i++)
            {
                Enemy enemy = Tower.Enemies[i];
                if (enemy.Gone || enemy == _struck || !Touching(enemy)) continue;
                if (enemy.Type == EnemyKind.FalseRing) continue; // only hooking it means a bite
                if (enemy.Hookable && Hero.State != HookState.Ready) continue; // the rope carries the hero past
                Hurt(enemy.Type.ToString());
                if (Ended) return;
            }
        }

        private void StepFireballs()
        {
            foreach (Enemy enemy in Tower.Enemies)
            {
                if (!enemy.Fires || enemy.Gone) continue;
                Vector2 toHero = (Hero.Position - enemy.Position).normalized;
                _fireballs.Add(new Fireball { Position = enemy.Position + toHero * enemy.Radius, Velocity = toHero * _tuning.fireballSpeed });
            }
            for (int i = _fireballs.Count - 1; i >= 0; i--)
            {
                Fireball ball = _fireballs[i];
                ball.Position += ball.Velocity * StepTime;
                bool hit = FireballGap(ball) <= 0f;
                if (hit && !Ended) Hurt(EnemyKind.BellowsImp.ToString());
                bool away = Mathf.Abs(ball.Position.x) > _tuning.shaftHalfWidth || Mathf.Abs(ball.Position.y - Hero.Position.y) > FireballLost;
                if (hit || away) _fireballs.RemoveAt(i);
            }
        }

        private float FireballGap(Fireball ball) =>
            Mathf.Max(0f, Shapes.BoxGap(Hero.Position, HeroHalf, ball.Position, Vector2.zero) - Fireball.Radius);

        private bool Touching(Enemy enemy) => EnemyGap(enemy) <= 0f;

        private float EnemyGap(Enemy enemy) =>
            Mathf.Max(0f, Shapes.BoxGap(Hero.Position, HeroHalf, enemy.Position, Vector2.zero) - enemy.Radius);

        private void Pull(Topple topple)
        {
            topple.Drop();
            if (topple.Ledge != null) Tower.RemoveLedge(topple.Ledge);
            Stats.Topples++;
            _slow = _tuning.hitSlow;
        }

        private void StepTopples()
        {
            foreach (Topple topple in Tower.Topples)
            {
                if (!topple.Falling) continue;
                topple.Fall(_tuning, StepTime);
                for (int i = 0; i < Tower.Enemies.Count; i++)
                {
                    Enemy enemy = Tower.Enemies[i];
                    if (enemy.Gone || enemy.Claimed || !topple.Crushes(enemy)) continue;
                    topple.Hits++;
                    Stats.ToppleHits++;
                    Pot.Add(_tuning.toppleCoins * topple.Hits);
                    Tell(NoteKind.ToppleHit, _tuning.toppleCoins * topple.Hits);
                    Kill(enemy, false);
                }
            }
        }

        private void ShowSecretDoors()
        {
            // Drawn and hookable by the same rule, so the frame never lands on something unseen.
            float light = BrickLight.Radii(Heat).y / PixelScreen.PixelsPerUnit;
            foreach (HookTarget door in Tower.SecretDoors)
                door.Hidden = Heat < Heat.White || Vector2.Distance(door.Position, Hero.Position) > light;
        }

        private void StepWicks()
        {
            if (Row == null)
            {
                if (Hero.Position.y < _nextWickY - _tuning.wickSight) return;
                Wick[] offer = Wicks.Offer();
                if (offer != null)
                {
                    Row = new WickRow(_nextWickY, offer);
                    Stats.WickRowsSeen++;
                }
                _nextWickY += _tuning.floorMeters / _tuning.metersPerUnit;
                return;
            }
            Row.Sink(_tuning.wickSinkSpeed * StepTime);
            if (Hero.Position.y < Row.Y) return;

            Wick wick = Row.Wicks[WickRow.LaneAt(Hero.Position.x, _tuning.shaftHalfWidth)];
            Row = null;
            LightWick(wick);
        }

        public void LightWick(Wick wick)
        {
            Wicks.Light(wick);
            if (wick == Wick.LongRope) Hero.Reach += _tuning.longRopeReach;
            if (wick == Wick.TwinFlame) Lantern.Twin = true;
            NoteWick = wick;
            Tell(NoteKind.WickLit, 0);
        }

        private void StepFight()
        {
            Boss boss = Tower.Boss;
            if (Fight == null)
            {
                if (boss == null || boss.Beaten || Hero.FeetY < boss.Bottom + 1f) return;
                Fight = boss;
                Stats.BossesReached++;
            }
            Stats.BossSeconds += StepTime;
            Fight.Step(Hero.Position, Hero.Hooked, StepTime);
        }

        private void WinFight()
        {
            Tower.AddRing(Fight.WayOut);
            int coins = _tuning.FloorAt(Fight.Bottom * _tuning.metersPerUnit).bossCoins;
            Fight = null;
            Stats.BossesBeaten++;
            Heal();
            Pay(NoteKind.BossBeaten, coins);
        }

        /// <summary>The Stockpot leans in and takes from the pot. Banked coins are always safe.</summary>
        private void StepTheft()
        {
            if (_stolen || Height < _tuning.theftMeters) return;
            _stolen = true;
            Stats.CoinsStolen = Pot.Steal(_tuning.theftCoins);
            Tell(NoteKind.Stolen, Stats.CoinsStolen);
        }

        /// <summary>Singed: closer than half a unit to something that only hurts, then away again without a hit.</summary>
        private void StepNearMiss()
        {
            _singedWait -= StepTime;
            if (Safe)
            {
                _nearMiss = false;
                return;
            }
            float gap = Mathf.Max(0f, Hero.FeetY - Blaze.Y);
            if (Fight != null) gap = Mathf.Min(gap, Fight.Gap(Hero.Position, HeroHalf));
            foreach (Fireball ball in _fireballs) gap = Mathf.Min(gap, FireballGap(ball));
            for (int i = 0; i < Tower.Enemies.Count; i++)
                if (!Tower.Enemies[i].Hookable && !Tower.Enemies[i].Gone) gap = Mathf.Min(gap, EnemyGap(Tower.Enemies[i]));

            bool close = gap < _tuning.singedGap;
            bool escaped = _nearMiss && !close;
            _nearMiss = close;
            if (!escaped || _singedWait > 0f) return;
            _singedWait = _tuning.singedEvery;
            _slow = _tuning.singedSlow;
            Stats.Singed++;
            Pot.Add(_tuning.singedCoins);
            Tell(NoteKind.Singed, _tuning.singedCoins);
        }
    }
}
