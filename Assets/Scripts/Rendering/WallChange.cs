using UnityEngine;

namespace EmberHook
{
    /// <summary>A new floor: its bricks take over from the top of the screen down, along a ragged line (Art Bible: 1.8 s).</summary>
    public sealed class WallChange
    {
        public const float Duration = 1.8f;
        private const float Ragged = 1.25f; // world units

        private int _from;
        private float _age = Duration;
        private float _line;

        public int Now { get; private set; }
        public bool Changing => _age < Duration;

        public void Begin(int look)
        {
            _from = Now = look;
            _age = Duration;
        }

        /// <param name="top">Of the screen, in world units.</param>
        public void Step(int look, float top, float height, float dt)
        {
            if (look != Now)
            {
                _from = Now;
                Now = look;
                _age = 0f;
                _line = top + Ragged;
            }
            else _age += dt;
            // It never moves up again, or a fast climb would turn new bricks back into old ones.
            _line = Mathf.Min(_line, top + Ragged - (height + 2f * Ragged) * _age / Duration);
        }

        /// <param name="chance">From 0 to 1, the brick's own. It makes the line ragged.</param>
        public int At(float y, float chance = 0.5f) => !Changing || y + (chance * 2f - 1f) * Ragged > _line ? Now : _from;
    }
}
