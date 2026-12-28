using UnityEngine;

namespace EmberHook
{
    /// <summary>
    /// The Art Bible canvas: 180 px wide, at least 320 px high, whole-number scaling only.
    /// Matches the zoom PixelPerfectCamera picks, so the world and the UI share one pixel size.
    /// </summary>
    public static class PixelScreen
    {
        public const int Width = 180;
        public const int MinHeight = 320;
        public const int PixelsPerUnit = 16;

        public static int Scale(int screenWidth, int screenHeight) =>
            Mathf.Max(1, Mathf.Min(screenWidth / Width, screenHeight / MinHeight));

        /// <summary>The nearest whole art pixel, so the layers of one figure never drift apart.</summary>
        public static Vector2 Snap(Vector2 world) =>
            new(Mathf.Round(world.x * PixelsPerUnit) / PixelsPerUnit, Mathf.Round(world.y * PixelsPerUnit) / PixelsPerUnit);

        // Art Bible, Depth: how fast each layer passes, as a share of the camera's speed.
        public const float FarSpeed = 0.25f;
        public const float MiddleSpeed = 0.55f;
        public const float FrontSpeed = 0.9f;

        /// <summary>
        /// How far up a layer has to move so that it passes at this share of the camera's speed. In world units.
        /// The part that passes is what gets rounded, or a layer would step back now and then while the camera climbs.
        /// </summary>
        public static float LayerShift(float cameraY, float speed)
        {
            float pixels = Mathf.Round(cameraY * PixelsPerUnit); // as the Pixel Perfect Camera rounds
            return (pixels - Mathf.Floor(pixels * speed)) / PixelsPerUnit;
        }

        /// <summary>The safe area on whole art pixels. On wide screens, a centered column of the canvas width.</summary>
        public static Rect UiFrame(Rect safeArea, int screenWidth, int screenHeight)
        {
            int scale = Scale(screenWidth, screenHeight);
            float minX = Mathf.Ceil(safeArea.xMin / scale) * scale;
            float minY = Mathf.Ceil(safeArea.yMin / scale) * scale;
            float maxX = Mathf.Floor(safeArea.xMax / scale) * scale;
            float maxY = Mathf.Floor(safeArea.yMax / scale) * scale;

            float spare = maxX - minX - Width * scale;
            if (spare > 0f)
            {
                minX += Mathf.Floor(spare * 0.5f / scale) * scale;
                maxX = minX + Width * scale;
            }
            return Rect.MinMaxRect(minX, minY, maxX, maxY);
        }
    }
}
