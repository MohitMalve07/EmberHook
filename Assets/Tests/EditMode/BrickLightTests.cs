using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace EmberHook.Tests
{
    public class BrickLightTests
    {
        private static readonly List<Vector2> None = new();

        [Test]
        public void HotterLanternsLightMoreBricksInTwoRings()
        {
            int lastLit = 0, lastEdged = 0;
            foreach (Heat heat in new[] { Heat.Cold, Heat.Warm, Heat.Bright, Heat.White })
            {
                Vector2 radii = BrickLight.Radii(heat);
                int lit = 0, edged = 0;
                for (int row = -20; row <= 20; row++)
                    for (int column = -10; column <= 10; column++)
                    {
                        int level = BrickLight.Level(column, row, Vector2.zero, radii, None);
                        float distance = BrickLight.Center(column, row).magnitude;
                        Assert.AreEqual(distance < radii.y, level == 2);
                        if (distance >= radii.x) Assert.AreEqual(0, level);
                        if (level > 0) lit++;
                        if (level == 2) edged++;
                    }
                Assert.Greater(lit, lastLit);
                Assert.Greater(edged, lastEdged);
                lastLit = lit;
                lastEdged = edged;
            }
        }

        [Test]
        public void AboutOneBrickInEightStaysDark()
        {
            int dark = 0;
            for (int row = 0; row < 200; row++)
                for (int column = -5; column < 5; column++)
                    if (BrickLight.StaysDark(column, row)) dark++;
            Assert.That(dark, Is.InRange(200, 300));
        }

        [Test]
        public void ALitBrazierKeepsItsOwnPool()
        {
            var braziers = new List<Vector2> { new(0f, 1000f) };
            Vector2 cold = BrickLight.Radii(Heat.Cold);
            Assert.AreEqual(2, BrickLight.Level(0, 100, Vector2.zero, cold, braziers));
            Assert.AreEqual(0, BrickLight.Level(0, 100, Vector2.zero, cold, None));
        }

        [Test]
        public void BricksTileWithoutGaps()
        {
            Assert.AreEqual(new Vector2(10f, 5f), BrickLight.Center(0, 0));
            Assert.AreEqual(new Vector2(0f, 15f), BrickLight.Center(0, 1));
            Assert.AreEqual(BrickLight.Center(0, 0).x, BrickLight.Center(0, -2).x);
        }
    }
}
