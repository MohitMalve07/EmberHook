using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EmberHook.Tests
{
    public class InterfaceTests
    {
        [Test]
        public void TheWordsMoveWithAPressedButtonAndComeBack()
        {
            var button = new GameObject("Button", typeof(RectTransform), typeof(Image), typeof(PixelButton)).GetComponent<PixelButton>();
            try
            {
                var words = (RectTransform)new GameObject("Words", typeof(RectTransform)).transform;
                words.SetParent(button.transform, false);
                var finger = new PointerEventData(null) { button = PointerEventData.InputButton.Left };
                button.OnPointerDown(finger);
                Assert.AreEqual(-1f, words.anchoredPosition.y);
                button.interactable = false; // its screen closes under the finger
                Assert.AreEqual(0f, words.anchoredPosition.y);
                button.OnPointerUp(finger);
                button.interactable = true;
                Assert.AreEqual(0f, words.anchoredPosition.y);
            }
            finally
            {
                Object.DestroyImmediate(button.gameObject);
            }
        }

        [Test]
        public void AButtonTellsWhetherItWorkedButNotWhenOnlyItsScreenIsClosed()
        {
            var screen = new GameObject("Screen", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<CanvasGroup>();
            var button = new GameObject("Button", typeof(RectTransform), typeof(Image), typeof(PixelButton)).GetComponent<PixelButton>();
            button.transform.SetParent(screen.transform, false);
            var heard = new System.Collections.Generic.List<bool>();
            PixelButton.Tapped += heard.Add;
            try
            {
                var finger = new PointerEventData(null) { button = PointerEventData.InputButton.Left };
                button.OnPointerClick(finger);
                CollectionAssert.AreEqual(new[] { true }, heard);
                screen.interactable = false;
                button.SendMessage("OnCanvasGroupChanged");
                button.OnPointerClick(finger);
                CollectionAssert.AreEqual(new[] { true }, heard, "a screen that waits a moment refuses nothing");
            }
            finally
            {
                PixelButton.Tapped -= heard.Add;
                Object.DestroyImmediate(screen.gameObject);
            }
        }

        [Test]
        public void TheBlazeShowsItsEyesAsFarAsTheFireOnTheScreenAllows()
        {
            const float pixel = 1f / 16f, eyes = 15f * pixel;
            for (float shown = 23f * pixel; shown < 5f; shown += pixel)
                Assert.LessOrEqual(BlazeView.FaceBelow(8f, shown) + eyes, shown + 0.001f, "the eyes are on the screen");
            Assert.GreaterOrEqual(BlazeView.FaceBelow(0f, 0f), 8f * pixel, "never up in the air");
            Assert.Less(BlazeView.FaceBelow(2f, 10f), BlazeView.FaceBelow(8f, 10f), "it rises as the fire comes closer");
        }
    }
}
