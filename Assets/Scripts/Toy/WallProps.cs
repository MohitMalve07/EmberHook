using System;
using UnityEngine;

namespace EmberHook
{
    /// <summary>The moving layers of the Kitchens: chips in the back wall, props before it that light up in steps with the bricks,
    /// slow steam, and dark shapes in front at the edges of the screen.</summary>
    public sealed class WallProps : MonoBehaviour
    {
        [Serializable]
        private struct Prop
        {
            [Tooltip("Dark, lit and bright.")]
            public Sprite[] levels;
        }

        private const float SlotHeight = 5f;
        private const float EmptySlots = 0.25f;
        private const float FromSide = 0.4f;
        private const float SteamSlot = 7f;
        private const float SteamRise = 2.5f;
        private const float SteamTime = 5f;
        private const float SteamSeen = 0.7f; // the rest of the time there is none

        [SerializeField] private ClimbTuning tuning;
        [SerializeField] private Camera viewCamera;
        [SerializeField] private WallLight wallLight;
        [SerializeField] private SpriteRenderer propPrefab;
        [SerializeField] private SpriteRenderer chipPrefab;
        [SerializeField] private SpriteRenderer steamPrefab;
        [SerializeField] private SpriteClip steam;
        [SerializeField] private Prop[] props;
        [SerializeField] private Sprite[] chips;
        [Tooltip("Left and right.")]
        [SerializeField] private SpriteRenderer[] fronts;

        private SpritePool _props, _chips, _steam;

        private void Awake()
        {
            _props = new SpritePool(propPrefab);
            _chips = new SpritePool(chipPrefab);
            _steam = new SpritePool(steamPrefab);
        }

        public void Draw(uint seed, float seconds)
        {
            float cameraY = viewCamera.transform.position.y, half = viewCamera.orthographicSize;
            DrawChips(seed, cameraY, half);
            DrawProps(seed, cameraY, half);
            DrawSteam(seed, seconds, cameraY, half);
            DrawFronts(cameraY, half);
        }

        private void DrawChips(uint seed, float cameraY, float half)
        {
            float shift = PixelScreen.LayerShift(cameraY, PixelScreen.FarSpeed);
            _chips.Begin();
            for (int slot = FirstSlot(cameraY - half - shift); slot * SlotHeight < cameraY + half - shift; slot++)
            {
                float Random(uint salt) => Chance(seed, slot, salt);
                var at = new Vector2((Random(1) * 2f - 1f) * (tuning.shaftHalfWidth - 0.5f), (slot + Random(2)) * SlotHeight);
                _chips.Place(PixelScreen.Snap(at) + Vector2.up * shift).sprite = chips[(int)(Random(3) * chips.Length)];
            }
            _chips.End();
        }

        private void DrawProps(uint seed, float cameraY, float half)
        {
            float shift = PixelScreen.LayerShift(cameraY, PixelScreen.MiddleSpeed);
            _props.Begin();
            for (int slot = FirstSlot(cameraY - half - shift); slot * SlotHeight < cameraY + half - shift; slot++)
            {
                float Random(uint salt) => Chance(seed, slot, salt);
                float y = slot * SlotHeight, side = Random(0) < 0.5f ? -1f : 1f;
                if (Random(4) < EmptySlots) continue;

                Prop prop = props[(int)(Random(5) * props.Length)];
                float x = side * (tuning.shaftHalfWidth - FromSide - prop.levels[0].bounds.extents.x - Random(6) * 0.6f);
                Vector2 at = PixelScreen.Snap(new Vector2(x, y + 1.25f + Random(7) * (SlotHeight - 2.5f))) + Vector2.up * shift;
                _props.Place(at).sprite = prop.levels[wallLight.LevelAt(at)];
            }
            _props.End();
        }

        private void DrawSteam(uint seed, float seconds, float cameraY, float half)
        {
            float shift = PixelScreen.LayerShift(cameraY, PixelScreen.MiddleSpeed);
            _steam.Begin();
            for (int slot = Mathf.FloorToInt((cameraY - half - shift) / SteamSlot) - 1; slot * SteamSlot < cameraY + half - shift; slot++)
            {
                float turns = seconds / SteamTime + Chance(seed, slot, 8), age = Mathf.Repeat(turns, 1f) / SteamSeen;
                if (age >= 1f) continue;
                float x = (Chance(seed, slot, 9 + (uint)turns) * 2f - 1f) * (tuning.shaftHalfWidth - 0.5f); // somewhere else each time
                var at = new Vector2(x, slot * SteamSlot + age * SteamRise);
                _steam.Place(PixelScreen.Snap(at) + Vector2.up * shift).sprite = steam.Once(age * steam.Length);
            }
            _steam.End();
        }

        /// <summary>They hang at the edges of the screen, also on wide ones. The right side shows other things than the left.</summary>
        private void DrawFronts(float cameraY, float half)
        {
            float shift = PixelScreen.LayerShift(cameraY, PixelScreen.FrontSpeed), tile = fronts[0].sprite.bounds.size.y;
            float y = Mathf.Floor((cameraY - shift) / tile) * tile + shift;
            float edge = PixelScreen.Snap(new Vector2(half * viewCamera.aspect, 0f)).x - fronts[0].sprite.bounds.extents.x;
            for (int i = 0; i < fronts.Length; i++)
                fronts[i].transform.position = new Vector2(i == 0 ? -edge : edge, y + i * tile / 2f);
        }

        private static int FirstSlot(float bottom) => Mathf.FloorToInt(bottom / SlotHeight) - 1;

        /// <summary>From 0 up to but not including 1. The same tower always has the same walls.</summary>
        private static float Chance(uint seed, int slot, uint salt)
        {
            unchecked
            {
                uint hash = seed ^ ((uint)slot * 73856093u) ^ (salt * 83492791u);
                hash = (hash ^ (hash >> 13)) * 1274126177u;
                hash = (hash ^ (hash >> 15)) * 2654435761u;
                return ((hash ^ (hash >> 16)) & 0xFFFFFFu) / 16777216f;
            }
        }
    }
}
