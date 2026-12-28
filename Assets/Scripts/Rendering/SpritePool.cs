using System.Collections.Generic;
using UnityEngine;

namespace EmberHook
{
    /// <summary>Reuses copies of one sprite for things that come and go. Each frame: Begin, Place each one, End.</summary>
    public sealed class SpritePool
    {
        private readonly SpriteRenderer _prefab;
        private readonly List<SpriteRenderer> _items = new();
        private int _used;

        public SpritePool(SpriteRenderer prefab) => _prefab = prefab;

        public void Begin() => _used = 0;

        public SpriteRenderer Place(Vector2 position)
        {
            if (_used == _items.Count) _items.Add(Object.Instantiate(_prefab, _prefab.transform.parent));
            SpriteRenderer item = _items[_used++];
            item.enabled = true;
            item.transform.position = position;
            return item;
        }

        public void End()
        {
            for (int i = _used; i < _items.Count; i++) _items[i].enabled = false;
        }
    }
}
