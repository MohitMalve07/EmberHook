using System;
using UnityEngine;

namespace EmberHook
{
    /// <summary>Kitchen things on the back wall. They sit near the sides, never move, and light up in steps with the bricks.</summary>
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

        [SerializeField] private ClimbTuning tuning;
        [SerializeField] private Camera viewCamera;
        [SerializeField] private WallLight wallLight;
        [SerializeField] private SpriteRenderer propPrefab;
        [SerializeField] private SpriteRenderer chipPrefab;
        [SerializeField] private Prop[] props;
        [SerializeField] private Sprite[] chips;

        private SpritePool _props, _chips;

        private void Awake()
        {
            _props = new SpritePool(propPrefab);
            _chips = new SpritePool(chipPrefab);
        }

        public void Draw(uint seed)
        {
            float middle = viewCamera.transform.position.y, half = viewCamera.orthographicSize;
            _props.Begin();
            _chips.Begin();
            for (int slot = Mathf.FloorToInt((middle - half) / SlotHeight) - 1; slot * SlotHeight < middle + half; slot++)
            {
                // The same tower always has the same walls.
                float Random(uint salt) => Chance(seed, slot, salt);
                float y = slot * SlotHeight, side = Random(0) < 0.5f ? -1f : 1f;
                var chip = new Vector2((Random(1) * 2f - 1f) * (tuning.shaftHalfWidth - 0.5f), y + Random(2) * SlotHeight);
                _chips.Place(PixelScreen.Snap(chip)).sprite = chips[(int)(Random(3) * chips.Length)];
                if (Random(4) < EmptySlots) continue;

                Prop prop = props[(int)(Random(5) * props.Length)];
                float x = side * (tuning.shaftHalfWidth - FromSide - prop.levels[0].bounds.extents.x - Random(6) * 0.6f);
                Vector2 at = PixelScreen.Snap(new Vector2(x, y + 1.25f + Random(7) * (SlotHeight - 2.5f)));
                _props.Place(at).sprite = prop.levels[wallLight.LevelAt(at)];
            }
            _props.End();
            _chips.End();
        }

        /// <summary>From 0 up to but not including 1. The same numbers always give the same answer.</summary>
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
