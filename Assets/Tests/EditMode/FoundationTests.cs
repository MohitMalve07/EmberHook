using NUnit.Framework;
using UnityEngine;

namespace EmberHook.Tests
{
    public class FoundationTests
    {
        [TestCase(1080, 1920, 6)]
        [TestCase(720, 1600, 4)]
        [TestCase(1080, 2400, 6)]
        [TestCase(1440, 3120, 8)]
        [TestCase(1290, 2796, 7)]
        [TestCase(1536, 2048, 6)] // tablet: height is the limit
        [TestCase(100, 100, 1)]
        public void ScaleIsWholeAndFitsTheCanvas(int width, int height, int expected) =>
            Assert.AreEqual(expected, PixelScreen.Scale(width, height));

        [Test]
        public void UiFrameStaysInsideTheSafeAreaOnWholePixels()
        {
            var safe = new Rect(0, 50, 1080, 2250);
            Rect frame = PixelScreen.UiFrame(safe, 1080, 2400);

            Assert.GreaterOrEqual(frame.yMin, safe.yMin);
            Assert.LessOrEqual(frame.yMax, safe.yMax);
            Assert.AreEqual(0f, frame.yMin % 6);
            Assert.AreEqual(0f, frame.yMax % 6);
            Assert.AreEqual(1080f, frame.width);
        }

        [Test]
        public void UiFrameIsACenteredColumnOnTablets()
        {
            Rect frame = PixelScreen.UiFrame(new Rect(0, 0, 1536, 2048), 1536, 2048);
            Assert.AreEqual(1080f, frame.width);
            Assert.AreEqual(768f, frame.center.x, 6f);
        }

        [Test]
        public void SameSeedGivesTheSameSequence()
        {
            var a = new SeededRng(42);
            var b = new SeededRng(42);
            var other = new SeededRng(43);
            bool differs = false;
            for (int i = 0; i < 1000; i++)
            {
                int value = a.NextInt(-3, 4);
                Assert.AreEqual(value, b.NextInt(-3, 4));
                Assert.That(value, Is.InRange(-3, 3));
                differs |= value != other.NextInt(-3, 4);
            }
            Assert.IsTrue(differs);
        }
    }
}
