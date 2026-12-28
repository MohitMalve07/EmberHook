using System.Collections.Generic;
using UnityEngine;

namespace EmberHook
{
    /// <summary>Lights the back wall around the lantern and every lit brazier.</summary>
    public sealed class WallLight : MonoBehaviour
    {
        private const int Columns = 10;
        private const int Rows = 64;
        private const int FirstColumn = -5;
        private const float BrightenTime = 0.2f;
        private const float DimTime = 0.5f;
        private static readonly int LevelsId = Shader.PropertyToID("_BrickLevels");
        private static readonly int OriginId = Shader.PropertyToID("_BrickLevelsOrigin");

        private readonly byte[] _levels = new byte[Columns * Rows];
        private readonly List<Vector2> _braziers = new();
        private Texture2D _texture;
        private Heat _heat;
        private Vector2 _from;
        private float _eased = 1f;

        /// <summary>Current outer and inner rings, in art pixels.</summary>
        public Vector2 Radii { get; private set; }

        private void Awake()
        {
            _texture = new Texture2D(Columns, Rows, TextureFormat.R8, false, true) { filterMode = FilterMode.Point };
            Shader.SetGlobalTexture(LevelsId, _texture);
            Radii = _from = BrickLight.Radii(Heat.Cold);
        }

        private void OnDestroy() => Destroy(_texture);

        public void Draw(Vector2 lantern, Heat heat, IReadOnlyList<Ledge> ledges, float cameraBottom)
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

            int firstRow = Mathf.FloorToInt(cameraBottom * PixelScreen.PixelsPerUnit / BrickLight.BrickHeight) - 1;
            Vector2 lanternPx = lantern * PixelScreen.PixelsPerUnit;
            for (int row = 0; row < Rows; row++)
                for (int column = 0; column < Columns; column++)
                    _levels[row * Columns + column] = (byte)BrickLight.Level(column + FirstColumn, row + firstRow, lanternPx, Radii, _braziers);
            _texture.SetPixelData(_levels, 0);
            _texture.Apply(false);
            Shader.SetGlobalVector(OriginId, new Vector4(FirstColumn, firstRow, 0f, 0f));
        }
    }
}
