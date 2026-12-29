using System.Collections.Generic;
using UnityEngine;

namespace EmberHook
{
    /// <summary>Lights the walls around the lantern, every lit brazier and the boss. The back wall passes slower than the side walls,
    /// so each has its own map of bricks. The map also tells which floor's bricks to show.</summary>
    public sealed class WallLight : MonoBehaviour
    {
        private const int Columns = 24; // the side walls too, also on wide screens
        private const int Rows = 64;
        private const int FirstColumn = -12;
        private const float BrightenTime = 0.2f;
        private const float DimTime = 0.5f;
        private const float RingTime = 0.4f;
        private const float RingBeyond = 48f; // art pixels past the new light
        private static readonly Vector2 BossGlow = new(76f, 58f); // art pixels: outer and inner ring
        private static readonly int LevelsId = Shader.PropertyToID("_BrickLevels");
        private static readonly int OriginId = Shader.PropertyToID("_BrickLevelsOrigin");
        private static readonly int ShiftId = Shader.PropertyToID("_BackWallShift");

        private readonly byte[] _levels = new byte[Columns * Rows * 2]; // back wall, then side walls
        private readonly WallChange _change = new();
        private readonly List<Vector2> _braziers = new();
        private static readonly Vector2[] NoBraziers = { };
        private Texture2D _texture;
        private Heat _heat;
        private Vector2 _from;
        private float _eased = 1f;
        private float _ringAge = RingTime;
        private float _ring;
        private float _dimmed;
        private int _firstRow;
        private float _shift;

        /// <summary>Current outer and inner rings, in art pixels.</summary>
        public Vector2 Radii { get; private set; }

        /// <summary>The room holds its breath before a brazier ignites.</summary>
        public bool Dimmed => _dimmed > 0f;

        public void Dim(float seconds) => _dimmed = seconds;

        /// <summary>A new run starts on this floor's bricks at once.</summary>
        public void Begin(int look) => _change.Begin(look);

        /// <summary>The floor whose wall shows at this height.</summary>
        public int LookAt(float worldY) => _change.At(worldY);

        private void Awake()
        {
            _texture = new Texture2D(Columns, Rows * 2, TextureFormat.R8, false, true) { filterMode = FilterMode.Point };
            Shader.SetGlobalTexture(LevelsId, _texture);
            Radii = _from = BrickLight.Radii(Heat.Cold);
        }

        private void OnDestroy() => Destroy(_texture);

        /// <param name="look">The floor he is on.</param>
        /// <param name="boss">Its glow shows on the wall behind it. Null for none.</param>
        /// <param name="fighting">A boss fight makes every other light one step darker.</param>
        public void Draw(int look, Vector2 lantern, Heat heat, IReadOnlyList<Ledge> ledges, float cameraY, float halfHeight, Boss boss, bool fighting)
        {
            _change.Step(look, cameraY + halfHeight, 2f * halfHeight, Time.deltaTime);
            if (heat != _heat)
            {
                _from = Radii;
                _eased = 0f;
                if (heat > _heat) _ringAge = 0f;
                _heat = heat;
            }
            Vector2 goal = BrickLight.Radii(heat);
            _eased = Mathf.Min(1f, _eased + Time.deltaTime / (goal.x > _from.x ? BrightenTime : DimTime));
            Radii = Vector2.Lerp(_from, goal, _eased);

            _ringAge += Time.deltaTime;
            _ring = _ringAge < RingTime ? _ringAge / RingTime * (goal.x + RingBeyond) : -100f;
            _dimmed -= Time.deltaTime;

            _shift = PixelScreen.LayerShift(cameraY, PixelScreen.FarSpeed);
            int sideRow = Light(1, 0f, lantern, ledges, cameraY - halfHeight, boss, fighting);
            _firstRow = Light(0, _shift, lantern, ledges, cameraY - halfHeight, boss, fighting);
            _texture.SetPixelData(_levels, 0);
            _texture.Apply(false);
            Shader.SetGlobalVector(OriginId, new Vector4(FirstColumn, _firstRow, FirstColumn, sideRow - Rows));
            Shader.SetGlobalFloat(ShiftId, _shift * PixelScreen.PixelsPerUnit);
        }

        /// <summary>Fills one map. The light stays where it is in the world, and the bricks pass under it.</summary>
        /// <returns>The map's lowest row of bricks.</returns>
        private int Light(int map, float shift, Vector2 lantern, IReadOnlyList<Ledge> ledges, float cameraBottom, Boss boss, bool fighting)
        {
            Vector2 InLayer(Vector2 world) => new Vector2(world.x, world.y - shift) * PixelScreen.PixelsPerUnit;
            _braziers.Clear();
            for (int i = 0; i < ledges.Count; i++)
                if (ledges[i].Lit && !Dimmed) _braziers.Add(InLayer(ledges[i].Top));

            int firstRow = Mathf.FloorToInt((cameraBottom - shift) * PixelScreen.PixelsPerUnit / BrickLight.BrickHeight) - 1;
            Vector2 lanternPx = InLayer(lantern), bossPx = boss != null ? InLayer(boss.Center) : default;
            for (int row = 0; row < Rows; row++)
                for (int column = 0; column < Columns; column++)
                {
                    int level = BrickLight.Level(column + FirstColumn, row + firstRow, lanternPx, Radii, _braziers);
                    if (fighting || Dimmed) level = Mathf.Max(0, level - 1);
                    if (BrickLight.OnRing(column + FirstColumn, row + firstRow, lanternPx, _ring)) level = 2;
                    if (boss != null && !boss.Beaten)
                        level = Mathf.Max(level, BrickLight.Level(column + FirstColumn, row + firstRow, bossPx, BossGlow, NoBraziers));
                    _levels[(map * Rows + row) * Columns + column] = (byte)(level + BrickLight.Versions * LookOf(column + FirstColumn, row + firstRow, shift));
                }
            return firstRow;
        }

        private int LookOf(int column, int row, float shift) => !_change.Changing
            ? _change.Now
            : _change.At(BrickLight.Center(column, row).y / PixelScreen.PixelsPerUnit + shift, BrickLight.Chance(column, row));

        /// <summary>The light on the back wall's bricks around a point, so a prop lights up with the wall behind it.</summary>
        public int LevelAt(Vector2 world)
        {
            int row = Mathf.FloorToInt((world.y - _shift) * PixelScreen.PixelsPerUnit / BrickLight.BrickHeight);
            return Mathf.Max(BrickAt(world.x, row), BrickAt(world.x, row + 1)); // one brick in eight stays dark
        }

        private int BrickAt(float x, int row)
        {
            int column = Mathf.FloorToInt((x * PixelScreen.PixelsPerUnit + BrickLight.Shift(row)) / BrickLight.BrickWidth) - FirstColumn;
            row -= _firstRow;
            return column < 0 || column >= Columns || row < 0 || row >= Rows ? 0 : _levels[row * Columns + column] % BrickLight.Versions;
        }
    }
}
