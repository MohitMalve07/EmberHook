using System.Collections.Generic;
using UnityEngine;

namespace EmberHook
{
    public enum HookControl { Button, TapAnywhere }

    /// <summary>
    /// Turns touches into steering and hook presses. Steering is Hell Fall's one-thumb drag.
    /// Button: a touch that starts on the button hooks at once, and holding it swings.
    /// TapAnywhere: a quick tap hooks when the finger lifts, so a drag never fires by accident. It has no swing.
    /// </summary>
    public sealed class ThumbControls
    {
        private const float DeadzoneShare = 0.010f;
        private const float FullRangeShare = 0.062f;
        private const float ReversalShare = 0.0015f;
        private const float TapSlopShare = 0.03f;
        private const float TapMaxTime = 0.2f;
        private const int None = -1;

        private struct Tap
        {
            public Vector2 Start;
            public float Time;
        }

        private readonly HookControl _control;
        private readonly float _screenWidth;
        private readonly float _aimMemory;
        private readonly Dictionary<int, Tap> _taps = new();
        private int _steerTouch = None;
        private int _hookTouch = None;
        private float _anchorX;
        private float _lastX;
        private float _lastDirection;
        private float _aim;
        private float _aimUntil;
        private bool _pressed;

        public float Steer { get; private set; }
        public bool HookHeld => _hookTouch != None;

        public ThumbControls(HookControl control, float screenWidth, float aimMemory)
        {
            _control = control;
            _screenWidth = screenWidth;
            _aimMemory = aimMemory;
        }

        public float Aim(float time)
        {
            // A thumb wobbles while it taps. Until the touch is clearly a drag, it must not replace the kept aim.
            bool tapping = _taps.TryGetValue(_steerTouch, out Tap tap) && tap.Time <= _aimUntil && time - tap.Time <= TapMaxTime;
            if (tapping) return _aim;
            return Steer != 0f || time > _aimUntil ? Steer : _aim;
        }

        /// <summary>True once per tap.</summary>
        public bool TakePress()
        {
            bool pressed = _pressed;
            _pressed = false;
            return pressed;
        }

        public void Down(int id, Vector2 position, float time, bool onButton)
        {
            if (_control == HookControl.Button && onButton)
            {
                if (_hookTouch != None) return;
                _hookTouch = id;
                _pressed = true;
                return;
            }
            if (_control == HookControl.TapAnywhere) _taps[id] = new Tap { Start = position, Time = time };
            if (_steerTouch != None) return;
            _steerTouch = id;
            _anchorX = _lastX = position.x;
            _lastDirection = 0f;
        }

        public void Move(int id, Vector2 position)
        {
            if (_taps.TryGetValue(id, out Tap tap) && Vector2.Distance(tap.Start, position) > _screenWidth * TapSlopShare)
                _taps.Remove(id);
            if (id == _steerTouch) Drag(position.x);
        }

        public void Up(int id, float time, bool cancelled = false)
        {
            bool tapped = _taps.Remove(id, out Tap tap) && !cancelled && time - tap.Time <= TapMaxTime;
            _pressed |= tapped;
            if (id == _hookTouch) _hookTouch = None;
            if (id != _steerTouch) return;
            if (_control == HookControl.TapAnywhere && !tapped && Steer != 0f)
            {
                _aim = Steer;
                _aimUntil = time + _aimMemory;
            }
            _steerTouch = None;
            Steer = 0f;
        }

        private void Drag(float x)
        {
            float deadzone = _screenWidth * DeadzoneShare;
            float fullRange = _screenWidth * FullRangeShare;
            float offset = x - _anchorX;

            // Reversing direction answers at once instead of travelling back through the anchor.
            float moved = x - _lastX;
            _lastX = x;
            if (Mathf.Abs(moved) > _screenWidth * ReversalShare)
            {
                float direction = Mathf.Sign(moved);
                if (_lastDirection != 0f && direction != _lastDirection && Mathf.Sign(offset) != direction)
                    offset = direction * deadzone * 1.15f;
                _lastDirection = direction;
            }
            offset = Mathf.Clamp(offset, -fullRange, fullRange);
            _anchorX = x - offset;

            float strength = Mathf.Clamp01((Mathf.Abs(offset) - deadzone) / (fullRange - deadzone));
            Steer = strength == 0f ? 0f : Mathf.Sign(offset) * strength;
        }
    }
}
