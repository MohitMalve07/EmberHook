using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace EmberHook.Tests
{
    public class ArtTests
    {
        // Art Bible, "The locked palette".
        private const string Cinderglow =
            "110D1A 171C2E 232E48 374A6B 5C7596 A0B6CC 2C1822 542E37 8E5141 C98C5F F1C499 FFEACD 7A3D14 DB7F1F FFC13D FFF0A6 " +
            "4C0E35 A81445 FF3D66 FFB0BC 0F4A5E 1E9BB2 4FE9E2 CDFFF5 15393A 2C7A5C 86CC5C 2B1D4F 6139A0 AB70E6 E2C1F8 FFFDF5";

        [Test]
        public void EveryPictureKeepsToThePaletteAndTheSpriteSettings()
        {
            var palette = new HashSet<string>(Cinderglow.Split(' '));
            string[] paths = Directory.GetFiles("Assets/Art", "*.png", SearchOption.AllDirectories)
                .Select(p => p.Replace('\\', '/')).Where(p => !p.StartsWith("Assets/Art/Dev/")).ToArray();
            Assert.Greater(paths.Length, 200);

            var problems = new List<string>();
            foreach (string path in paths)
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                if (importer.spritePixelsPerUnit != 16f || importer.filterMode != FilterMode.Point || importer.mipmapEnabled ||
                    importer.textureCompression != TextureImporterCompression.Uncompressed)
                    problems.Add(path + ": import settings");

                var picture = new Texture2D(2, 2);
                picture.LoadImage(File.ReadAllBytes(path));
                foreach (Color32 pixel in picture.GetPixels32())
                {
                    if (pixel.a == 0 || pixel.a == 255 && palette.Contains(ColorUtility.ToHtmlStringRGB(pixel))) continue;
                    problems.Add(path + ": " + pixel);
                    break;
                }
                Object.DestroyImmediate(picture);
            }
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        [TestCase(false, false, HookState.Ready, true, false, 0f, ExpectedResult = HeroAction.Stand)]
        [TestCase(false, false, HookState.Ready, true, true, 0f, ExpectedResult = HeroAction.Land)]
        [TestCase(false, false, HookState.Ready, false, false, 3f, ExpectedResult = HeroAction.Rise)]
        [TestCase(false, false, HookState.Ready, false, true, -3f, ExpectedResult = HeroAction.Fall)]
        [TestCase(false, false, HookState.Flying, true, true, 0f, ExpectedResult = HeroAction.Throw)]
        [TestCase(false, false, HookState.Zipping, false, false, 9f, ExpectedResult = HeroAction.Zip)]
        [TestCase(false, false, HookState.Swinging, false, false, 9f, ExpectedResult = HeroAction.Swing)]
        [TestCase(false, true, HookState.Zipping, false, false, 9f, ExpectedResult = HeroAction.Hurt)]
        [TestCase(true, true, HookState.Zipping, false, false, 9f, ExpectedResult = HeroAction.Out)]
        public HeroAction TheHeroShowsWhatHeDoes(bool ended, bool hurt, HookState state, bool grounded, bool landing, float up) =>
            HeroView.Choose(ended, hurt, state, grounded, landing, up);

        [Test]
        public void ArmLegsAndScarfFollowTheRopeAndTheMovement()
        {
            Assert.AreEqual(0, HeroView.ArmFrame(Vector2.right));
            Assert.AreEqual(4, HeroView.ArmFrame(Vector2.up));
            Assert.AreEqual(8, HeroView.ArmFrame(Vector2.left));
            Assert.AreEqual(12, HeroView.ArmFrame(Vector2.down));
            Assert.AreEqual(2, HeroView.SwingFrame(Vector2.up), "straight");
            Assert.AreEqual(0, HeroView.SwingFrame(Vector2.right), "legs trail to the left");
            Assert.AreEqual(4, HeroView.SwingFrame(Vector2.left));
            Assert.AreEqual(6, HeroView.ScarfDirection(new Vector2(0f, 9f)), "rising, it hangs down");
            Assert.AreEqual(4, HeroView.ScarfDirection(new Vector2(9f, 0f)));
            Assert.AreEqual(5, HeroView.ScarfDirection(Vector2.zero));
        }
    }
}
