using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace EmberHook.Tests
{
    public class BootSceneTests
    {
        [UnityTest]
        public IEnumerator BootsWithOnePixelSizeForWorldAndUi()
        {
            yield return SceneManager.LoadSceneAsync("Game");
            yield return null;
            yield return null;

            Assert.AreEqual(1, Object.FindObjectsByType<AudioListener>().Length);
            Assert.AreEqual(1, Object.FindObjectsByType<InputSystemUIInputModule>().Length);
            Assert.AreEqual(60, Application.targetFrameRate);

            var pixelCamera = Object.FindAnyObjectByType<PixelPerfectCamera>();
            var scaler = Object.FindAnyObjectByType<CanvasScaler>();
            Assert.AreEqual(pixelCamera.pixelRatio, scaler.scaleFactor);
            LogAssert.NoUnexpectedReceived();
        }
    }
}
