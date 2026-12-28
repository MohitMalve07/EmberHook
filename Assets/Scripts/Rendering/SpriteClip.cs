using System;
using UnityEngine;

namespace EmberHook
{
    /// <summary>The frames of one action and their speed.</summary>
    [Serializable]
    public struct SpriteClip
    {
        public Sprite[] frames;
        public float fps;

        public float Length => frames.Length / fps;

        public Sprite Loop(float seconds) => frames[(int)Mathf.Repeat(seconds * fps, frames.Length)];

        /// <summary>Plays once and stays on the last frame.</summary>
        public Sprite Once(float seconds) => frames[Mathf.Clamp((int)(seconds * fps), 0, frames.Length - 1)];
    }
}
