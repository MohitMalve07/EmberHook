using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace EmberHook.Tests
{
    public class BrandingTests
    {
        [Test]
        public void EveryAndroidIconHasBothLayersInItsOwnSize()
        {
            PlatformIconKind[] kinds = PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.Android);
            foreach (PlatformIcon icon in kinds.SelectMany(kind => PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind)))
            {
                Texture2D[] layers = icon.GetTextures();
                Assert.AreEqual(2, layers.Length, "back and front");
                CollectionAssert.AreEqual(new[] { $"icon_background_{icon.width}", $"icon_foreground_{icon.width}" }, layers.Select(layer => layer.name));
                foreach (Texture2D layer in layers)
                {
                    Assert.AreEqual((icon.width, icon.height), (layer.width, layer.height), "Unity would blur it to fit");
                    Assert.AreEqual(FilterMode.Point, layer.filterMode);
                    Assert.IsFalse(GraphicsFormatIsCompressed(layer), layer.name);
                }
            }
            static bool GraphicsFormatIsCompressed(Texture2D texture) => UnityEngine.Experimental.Rendering.GraphicsFormatUtility.IsCompressedFormat(texture.graphicsFormat);
        }

        [Test]
        public void TheGameStartsWithTheStudioAndWithoutUnitysSplash()
        {
            Assert.IsFalse(PlayerSettings.SplashScreen.show);
            Assert.IsFalse(PlayerSettings.SplashScreen.showUnityLogo);
            CollectionAssert.AreEqual(new[] { "Assets/Scenes/Intro.unity", "Assets/Scenes/Game.unity" }, EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path));
        }
    }
}
