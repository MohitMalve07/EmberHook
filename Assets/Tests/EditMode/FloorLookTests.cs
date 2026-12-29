using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace EmberHook.Tests
{
    public class FloorLookTests
    {
        [Test]
        public void EveryFloorHasACompleteLookAndItsOwnBricks()
        {
            var looks = AssetDatabase.LoadAssetAtPath<FloorLooks>("Assets/Data/FloorLooks.asset");
            var tuning = AssetDatabase.LoadAssetAtPath<ClimbTuning>("Assets/Data/ClimbTuning.asset");
            foreach (Floor floor in tuning.rooms.floors)
            {
                FloorLooks.Look look = looks.floors[looks.IndexOf(floor.name)];
                Assert.IsNotEmpty(look.props, floor.name);
                foreach (FloorLooks.Prop prop in look.props) AllThere(prop.levels, 3, floor.name);
                AllThere(look.ledges, 3, floor.name);
                AllThere(look.chips, 1, floor.name);
                AllThere(look.drift.frames, 1, floor.name);
                AllThere(new[] { look.front }, 1, floor.name);
                Assert.Greater(look.drift.fps, 0f, floor.name);
                Assert.That(Mathf.Abs(look.driftBy.y), Is.LessThanOrEqualTo(7f), "or it appears in the middle of the screen");
            }
            foreach (string wall in new[] { "wall", "side" })
            {
                var bricks = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Art/Tower/tower_all_{wall}.png");
                Assert.AreEqual(looks.floors.Length * BrickLight.Versions * 2 * BrickLight.BrickHeight, bricks.height);
            }
        }

        private static void AllThere(Sprite[] sprites, int least, string floor)
        {
            Assert.GreaterOrEqual(sprites.Length, least, floor);
            Assert.IsTrue(sprites.All(s => s != null), floor);
        }

        [Test]
        public void ANewFloorTakesOverFromTheTopAndNeverTurnsBack()
        {
            var change = new WallChange();
            change.Begin(2);
            Assert.AreEqual(2, change.At(-100f), "a new run starts on its own floor at once");

            change.Begin(0);
            float top = 20f;
            change.Step(1, top, 20f, 0.02f);
            Assert.AreEqual(0, change.At(10f));
            bool[] turned = new bool[60];
            int middle = 0;
            for (float t = 0f; t < WallChange.Duration + 0.05f; t += 0.02f)
            {
                change.Step(1, top, 20f, 0.02f);
                top += t < 0.6f ? 0.4f : 0f; // a zip: faster than the line comes down
                for (int y = 0; y < turned.Length; y++)
                {
                    bool now = change.At(y) == 1;
                    Assert.IsTrue(now || !turned[y], "a brick turned back");
                    turned[y] = now;
                }
                if (t is > 0.88f and < 0.92f) middle = Mathf.Max(middle, turned.Count(on => on));
            }
            Assert.That(middle, Is.InRange(1, 59), "halfway, both floors show");
            Assert.IsFalse(change.Changing);
            Assert.AreEqual(1, change.At(-100f));
        }
    }
}
