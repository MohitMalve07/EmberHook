using System.Collections.Generic;
using UnityEngine;

namespace EmberHook
{
    /// <summary>Lights the walls around the lantern, every lit brazier and the boss.</summary>
    public sealed class WallLight : MonoBehaviour
    {
        private const int Columns = 24; // the side walls too, also on wide screens
        private const int Rows = 64;
        private const int FirstColumn = -12;
        private const float BrightenTime = 0.2f;
        private const float DimTime = 0.5f;
        private static readonly Vector2 BossGlow = new(76f, 58f); // art pixels: outer and inner ring
        private static readonly int LevelsId = Shader.PropertyToID("_BrickLevels");
        private static readonly int OriginId = Shader.PropertyToID("_BrickLevelsOrigin");

        private readonly byte[] _levels = new byte[Columns * Rows];
        private readonly List<Vector2> _braziers = new();
        private static readonly Vector2[] NoBraziers = { };
        private Texture2D _texture;
        private Heat _heat;
        private Vector2 _from;
        private float _eased = 1f;
        private int _firstRow;

        /// <summary>Current outer and inner rings, in art pixels.</summary>
        public Vector2 Radii { get; private set; }

        private void Awake()
        {
            _texture = new Texture2D(Columns, Rows, TextureFormat.R8, false, true) { filterMode = FilterMode.Point };
            Shader.SetGlobalTexture(LevelsId, _texture);
            Radii = _from = BrickLight.Radii(Heat.Cold);
        }

        private void OnDestroy() => Destroy(_texture);

        /// <param name="boss">Its glow shows on the wall behind it. Null for none.</param>
        /// <param name="fighting">A boss fight makes every other light one step darker.</param>
        public void Draw(Vector2 lantern, Heat heat, IReadOnlyList<Ledge> ledges, float cameraBottom, Stockpot boss, bool fighting)
        {
            if (heat != _heat)
            {
                _from = Radii;
                _eased = 0f;
                _heat = heat;
            }
            Vector2 goal = BrickLight.Radii(heat);
            _eased = Mathf.Min(1f, _eased + Time.deltaTime / (goal.x > _from.x ? BrightenTime : DimTime));
            Radii = Vector2.Lerp(_from, goal, _eased);

            _braziers.Clear();
            for (int i = 0; i < ledges.Count; i++)
                if (ledges[i].Lit) _braziers.Add(ledges[i].Top * PixelScreen.PixelsPerUnit);

            _firstRow = Mathf.FloorToInt(cameraBottom * PixelScreen.PixelsPerUnit / BrickLight.BrickHeight) - 1;
            Vector2 lanternPx = lantern * PixelScreen.PixelsPerUnit;
            for (int row = 0; row < Rows; row++)
                for (int column = 0; column < Columns; column++)
                {
                    int level = BrickLight.Level(column + FirstColumn, row + _firstRow, lanternPx, Radii, _braziers);
                    if (fighting) level = Mathf.Max(0, level - 1);
                    if (boss != null && !boss.Beaten)
                        level = Mathf.Max(level, BrickLight.Level(column + FirstColumn, row + _firstRow, boss.Center * PixelScreen.PixelsPerUnit, BossGlow, NoBraziers));
                    _levels[row * Columns + column] = (byte)level;
                }
            _texture.SetPixelData(_levels, 0);
            _texture.Apply(false);
            Shader.SetGlobalVector(OriginId, new Vector4(FirstColumn, _firstRow, 0f, 0f));
        }

        /// <summary>The light on the bricks around a point, so a prop lights up with its wall.</summary>
        public int LevelAt(Vector2 world)
        {
            int row = Mathf.FloorToInt(world.y * PixelScreen.PixelsPerUnit / BrickLight.BrickHeight);
            return Mathf.Max(BrickAt(world.x, row), BrickAt(world.x, row + 1)); // one brick in eight stays dark
        }

        private int BrickAt(float x, int row)
        {
            int column = Mathf.FloorToInt((x * PixelScreen.PixelsPerUnit + BrickLight.Shift(row)) / BrickLight.BrickWidth) - FirstColumn;
            row -= _firstRow;
            return column < 0 || column >= Columns || row < 0 || row >= Rows ? 0 : _levels[row * Columns + column];
        }
    }
}
