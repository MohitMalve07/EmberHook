using NUnit.Framework;
using UnityEngine;

namespace EmberHook.Tests
{
    public class ThumbControlsTests
    {
        private static ThumbControls Make(HookControl control) => new(control, 1080f, 0.25f);

        [Test]
        public void DragSteersAndReversesAtOnce()
        {
            ThumbControls thumbs = Make(HookControl.Button);
            thumbs.Down(1, new Vector2(500f, 300f), 0f, false);
            thumbs.Move(1, new Vector2(505f, 300f));
            Assert.AreEqual(0f, thumbs.Steer, "a small wobble is not steering");
            thumbs.Move(1, new Vector2(700f, 300f));
            Assert.AreEqual(1f, thumbs.Steer);
            thumbs.Move(1, new Vector2(690f, 300f));
            Assert.Less(thumbs.Steer, 0f);
            thumbs.Up(1, 1f);
            Assert.AreEqual(0f, thumbs.Steer);
        }

        [Test]
        public void ButtonFiresOnTouchAndHoldsWhileTheOtherThumbSteers()
        {
            ThumbControls thumbs = Make(HookControl.Button);
            thumbs.Down(1, new Vector2(200f, 300f), 0f, false);
            thumbs.Move(1, new Vector2(300f, 300f));
            thumbs.Down(2, new Vector2(950f, 200f), 0.1f, true);
            Assert.IsTrue(thumbs.TakePress());
            Assert.IsFalse(thumbs.TakePress(), "one tap is one press");
            Assert.IsTrue(thumbs.HookHeld);
            Assert.AreEqual(1f, thumbs.Steer);
            thumbs.Up(2, 0.5f);
            Assert.IsFalse(thumbs.HookHeld);
            Assert.IsFalse(thumbs.TakePress());
        }

        [Test]
        public void TapAnywhereIgnoresDragsAndLongPresses()
        {
            ThumbControls thumbs = Make(HookControl.TapAnywhere);
            thumbs.Down(1, new Vector2(500f, 300f), 0f, false);
            thumbs.Move(1, new Vector2(600f, 300f));
            thumbs.Up(1, 0.1f);
            Assert.IsFalse(thumbs.TakePress(), "drag");

            thumbs.Down(2, new Vector2(500f, 300f), 1f, false);
            thumbs.Up(2, 1.5f);
            Assert.IsFalse(thumbs.TakePress(), "long press");

            thumbs.Down(3, new Vector2(500f, 300f), 2f, false);
            thumbs.Move(3, new Vector2(510f, 305f));
            thumbs.Up(3, 2.1f);
            Assert.IsTrue(thumbs.TakePress(), "tap");
        }

        [Test]
        public void TapAnywhereKeepsTheAimWhileTheThumbLiftsToTap()
        {
            ThumbControls thumbs = Make(HookControl.TapAnywhere);
            thumbs.Down(1, new Vector2(500f, 300f), 0f, false);
            thumbs.Move(1, new Vector2(700f, 300f));
            thumbs.Up(1, 1f);
            Assert.AreEqual(0f, thumbs.Steer);
            Assert.AreEqual(1f, thumbs.Aim(1.2f));
            Assert.AreEqual(0f, thumbs.Aim(1.3f));
        }

        [Test]
        public void AWobblyTapKeepsTheAimAndStillFires()
        {
            ThumbControls thumbs = Make(HookControl.TapAnywhere);
            thumbs.Down(1, new Vector2(500f, 300f), 0f, false);
            thumbs.Move(1, new Vector2(700f, 300f));
            thumbs.Up(1, 1f);
            thumbs.Down(2, new Vector2(600f, 300f), 1.15f, false);
            thumbs.Move(2, new Vector2(580f, 300f));
            Assert.AreEqual(1f, thumbs.Aim(1.3f), "a wobble the other way does not turn the aim");
            thumbs.Up(2, 1.3f);
            Assert.IsTrue(thumbs.TakePress());
            Assert.AreEqual(0f, thumbs.Aim(1.31f), "the wobble is not remembered as an aim");
        }
    }
}
