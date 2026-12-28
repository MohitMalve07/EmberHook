using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace EmberHook
{
    /// <summary>Puts letters on whole art pixels, and gives words over the world their K0 outline.</summary>
    [RequireComponent(typeof(Text))]
    public sealed class PixelTextEffect : BaseMeshEffect
    {
        [SerializeField] private bool outline = true;

        private static readonly Color32 Edge = new(0x11, 0x0D, 0x1A, 255); // K0
        private static readonly List<UIVertex> Letters = new();
        private static readonly List<UIVertex> All = new();

        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive() || mesh.currentVertCount == 0) return;
            Letters.Clear();
            All.Clear();
            mesh.GetUIVertexStream(Letters);
            // Every letter has whole-pixel sizes, so one shift per letter is enough.
            for (int i = 0; i < Letters.Count; i++)
            {
                UIVertex corner = Letters[i];
                corner.position = new Vector3(Mathf.Floor(corner.position.x + 0.01f), Mathf.Floor(corner.position.y + 0.01f));
                Letters[i] = corner;
            }
            if (outline)
                for (int x = -1; x <= 1; x++)
                    for (int y = -1; y <= 1; y++)
                        if (x != 0 || y != 0) Copy(new Vector3(x, y));
            All.AddRange(Letters);
            mesh.Clear();
            mesh.AddUIVertexTriangleStream(All);
        }

        private static void Copy(Vector3 shift)
        {
            foreach (UIVertex corner in Letters)
            {
                UIVertex moved = corner;
                moved.position += shift;
                moved.color = Edge;
                All.Add(moved);
            }
        }
    }
}
