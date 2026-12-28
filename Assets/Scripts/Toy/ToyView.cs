using System.Collections.Generic;
using UnityEngine;

namespace EmberHook
{
    /// <summary>Draws a run with gray boxes. Reads the run and never changes it.</summary>
    public sealed class ToyView : MonoBehaviour
    {
        private const float HeroAboveBottom = 8f;
        private const float CameraSpeed = 12f;
        private const float FrameMoveTime = 0.05f;

        [SerializeField] private Camera viewCamera;
        [SerializeField] private Transform hero;
        [SerializeField] private SpriteRenderer frame;
        [SerializeField] private LineRenderer rope;
        [SerializeField] private Transform line;
        [SerializeField] private SpriteRenderer wall;
        [SerializeField] private SpriteRenderer ringPrefab;
        [SerializeField] private SpriteRenderer ledgePrefab;

        private readonly List<SpriteRenderer> _rings = new();
        private readonly List<SpriteRenderer> _ledges = new();
        private Vector2 _heroBefore;
        private HookTarget _framed;
        private Vector2 _frameFrom;
        private float _frameTime;
        private float _cameraY;

        public Vector3 FramePosition => frame.transform.position;
        public bool FrameVisible => frame.enabled;

        public void Begin(ClimbRun run)
        {
            _heroBefore = run.Hero.Position;
            _framed = null;
            _cameraY = CameraGoal(run.Hero.Position.y);
        }

        public void BeforeStep(ClimbRun run) => _heroBefore = run.Hero.Position;

        /// <param name="blend">How far between the last two steps this frame falls, from 0 to 1.</param>
        public void Draw(ClimbRun run, float blend)
        {
            Vector2 heroAt = Vector2.Lerp(_heroBefore, run.Hero.Position, blend);
            hero.position = heroAt;

            _cameraY = Mathf.Lerp(_cameraY, CameraGoal(heroAt.y), 1f - Mathf.Exp(-CameraSpeed * Time.deltaTime));
            viewCamera.transform.position = new Vector3(0f, _cameraY, -10f);

            line.position = new Vector3(0f, run.LineY, 0f);
            float tile = wall.sprite.bounds.size.y;
            wall.transform.position = new Vector3(0f, Mathf.Floor(_cameraY / tile) * tile, 0f);

            Resize(_rings, ringPrefab, run.Tower.Rings.Count);
            for (int i = 0; i < run.Tower.Rings.Count; i++) _rings[i].transform.position = run.Tower.Rings[i].Position;

            Resize(_ledges, ledgePrefab, run.Tower.Ledges.Count);
            for (int i = 0; i < run.Tower.Ledges.Count; i++)
            {
                Ledge ledge = run.Tower.Ledges[i];
                _ledges[i].transform.position = ledge.Top;
                _ledges[i].size = new Vector2(ledge.HalfWidth * 2f, _ledges[i].size.y);
            }

            DrawFrame(run.Hero);
            DrawRope(run.Hero, heroAt);
        }

        private void DrawFrame(Climber climber)
        {
            HookTarget target = climber.Recharging ? null : climber.Framed; // no frame while a tap does nothing
            if (target != _framed)
            {
                bool wasShown = _framed != null;
                _framed = target;
                _frameFrom = wasShown || _framed == null ? (Vector2)frame.transform.position : _framed.Position;
                _frameTime = 0f;
            }
            _frameTime += Time.deltaTime;
            frame.enabled = _framed != null;
            if (_framed != null)
                frame.transform.position = Vector2.Lerp(_frameFrom, _framed.Position, _frameTime / FrameMoveTime);
        }

        private void DrawRope(Climber climber, Vector2 from)
        {
            rope.enabled = climber.Hooked != null;
            if (climber.Hooked == null) return;
            float reached = climber.State == HookState.Flying ? climber.ThrowProgress : 1f;
            rope.SetPosition(0, from);
            rope.SetPosition(1, Vector2.Lerp(from, climber.Hooked.Position, reached));
        }

        private float CameraGoal(float heroY) => heroY - HeroAboveBottom + viewCamera.orthographicSize;

        private static void Resize(List<SpriteRenderer> pool, SpriteRenderer prefab, int count)
        {
            while (pool.Count < count) pool.Add(Instantiate(prefab, prefab.transform.parent));
            for (int i = 0; i < pool.Count; i++) pool[i].enabled = i < count;
        }
    }
}
