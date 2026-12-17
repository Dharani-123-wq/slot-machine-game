using System;
using SlotGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.Gameplay
{
    /// <summary>
    /// Visual for ONE reel: a window (masked by a RectMask2D on this object) showing 3 symbol rows.
    /// <para>
    /// How the animation works - read this first:
    /// <list type="bullet">
    /// <item>Only <see cref="CellCount"/> (5) symbol Images exist. They are recycled like a conveyor belt:
    ///   a cell that leaves the bottom is re-used at the top with the next symbol. No allocations while spinning.</item>
    /// <item><c>_position</c> is a float measured in "cells" along the strip. Its integer part is the strip index
    ///   resting on the pay line, its fractional part is how far the reel is scrolled between two symbols.</item>
    /// <item>Phases: Spinning (accelerate to cruise speed) -> Stopping (quadratic ease-out that starts at the
    ///   current speed, so there is no visible jerk) -> Settling (small overshoot, springs back) -> Idle.</item>
    /// <item>The RNG result is already known when <see cref="RequestStop"/> is called. Instead of waiting for the
    ///   physical strip to scroll round to the target (could take up to a whole lap), the symbols that are
    ///   created AFTER the stop request are mapped so that the target symbol arrives exactly at the end of the
    ///   deceleration. The remapping happens above the window (cells that are not visible yet), so the player
    ///   never sees a jump, and the final picture is always consistent with the real strip neighbours.</item>
    /// </list>
    /// </para>
    /// </summary>
    public sealed class ReelView : MonoBehaviour
    {
        private enum Phase
        {
            Idle,
            Spinning,
            Stopping,
            Settling
        }

        /// <summary>3 visible rows + 1 partially visible above + 1 below while scrolling.</summary>
        private const int CellCount = 5;

        [Tooltip("Exactly 5 Images, children of this object. Created by SlotGameSceneBuilder.")]
        [SerializeField] private Image[] cells = new Image[CellCount];

        [Tooltip("Height of one symbol row in UI units (the window is 3 rows tall).")]
        [SerializeField] private float cellHeight = 70f;

        private readonly int[] _cellStripIndex = new int[CellCount];

        private SlotGameConfig _config;
        private ReelStrip _strip;
        private Phase _phase = Phase.Idle;

        private float _position;     // current scroll position in cells (see class comment)
        private float _speed;        // cells per second while spinning
        private int _shift;          // symbol(j) = strip[j + _shift]; changed by RequestStop
        private int _finalIndex;     // strip index that must end on the pay line
        private float _phaseTime;
        private float _phaseDuration;
        private float _phaseFrom;
        private float _phaseTo;
        private float _settleFrom;

        /// <summary>Raised once the reel has completely stopped (after the bounce).</summary>
        public event Action<ReelView> Stopped;

        /// <summary>True from <see cref="StartSpin"/> until the reel has fully come to rest.</summary>
        public bool IsMoving
        {
            get { return _phase != Phase.Idle; }
        }

        /// <summary>True while the reel is still scrolling at (or accelerating to) cruise speed.</summary>
        public bool IsSpinning
        {
            get { return _phase == Phase.Spinning; }
        }

        public void Initialize(SlotGameConfig config, ReelStrip strip, int initialStopIndex)
        {
            _config = config;
            _strip = strip;
            _finalIndex = strip.Wrap(initialStopIndex);
            _position = _finalIndex;
            _shift = 0;
            _phase = Phase.Idle;
            InvalidateCells();
            Refresh();
        }

        /// <summary>Starts scrolling. Ignored if the reel is already moving.</summary>
        public void StartSpin()
        {
            if (_phase != Phase.Idle) return;

            ResetPulse();
            _speed = 0f;
            _phase = Phase.Spinning;
        }

        /// <summary>
        /// Begins decelerating so that strip stop <paramref name="stopIndex"/> ends on the pay line.
        /// Takes effect immediately; the reel keeps moving for roughly a second, then Stopped is raised.
        /// </summary>
        public void RequestStop(int stopIndex)
        {
            if (_phase != Phase.Spinning) return;

            _finalIndex = _strip.Wrap(stopIndex);

            // Integer position at which the reel will come to rest. It is always at least
            // decelerationCells + 1 cells ahead, i.e. beyond every cell that already exists
            // (the highest existing cell is floor(position) + 2), so remapping cannot be seen.
            int finalPosition = Mathf.FloorToInt(_position) + Mathf.Max(3, _config.decelerationCells) + 1;
            _shift = _finalIndex - finalPosition;

            float target = finalPosition + _config.overshoot;
            float distance = target - _position;

            // A quadratic ease-out starts with speed 2 * distance / duration. Choosing
            // duration = 2 * distance / currentSpeed makes that equal to the current speed => seamless hand-over.
            float startSpeed = Mathf.Max(_speed, _config.cruiseSpeed * 0.5f);
            _phaseFrom = _position;
            _phaseTo = target;
            _phaseDuration = 2f * distance / startSpeed;
            _phaseTime = 0f;
            _settleFrom = target;
            _phase = Phase.Stopping;
        }

        /// <summary>Scales the symbol that sits on the pay line (used for the win celebration).</summary>
        public void PulsePayline(float scale)
        {
            int slot = Mod(Mathf.RoundToInt(_position), CellCount);
            cells[slot].rectTransform.localScale = new Vector3(scale, scale, 1f);
        }

        public void ResetPulse()
        {
            foreach (Image cell in cells) cell.rectTransform.localScale = Vector3.one;
        }

        private void Update()
        {
            if (_phase == Phase.Idle) return;

            float dt = Time.deltaTime;
            switch (_phase)
            {
                case Phase.Spinning:
                    float acceleration = _config.cruiseSpeed / _config.accelerationTime;
                    _speed = Mathf.MoveTowards(_speed, _config.cruiseSpeed, acceleration * dt);
                    _position += _speed * dt;
                    break;

                case Phase.Stopping:
                    _phaseTime += dt;
                    float t = Mathf.Clamp01(_phaseTime / _phaseDuration);
                    _position = Mathf.Lerp(_phaseFrom, _phaseTo, 1f - (1f - t) * (1f - t)); // ease-out quad
                    if (t >= 1f)
                    {
                        _phase = Phase.Settling;
                        _phaseTime = 0f;
                    }

                    break;

                case Phase.Settling:
                    _phaseTime += dt;
                    float s = Mathf.Clamp01(_phaseTime / _config.settleTime);
                    float eased = s * s * (3f - 2f * s); // smoothstep
                    float restPosition = Mathf.Round(_phaseTo - _config.overshoot);
                    _position = Mathf.Lerp(_settleFrom, restPosition, eased);
                    if (s >= 1f) FinishStop();
                    break;
            }

            Refresh();
        }

        private void FinishStop()
        {
            // Normalise: the picture is identical, but the numbers stay small forever
            // (floats lose precision after hundreds of thousands of cells).
            _position = _finalIndex;
            _shift = 0;
            _phase = Phase.Idle;
            InvalidateCells();
            Refresh();

            var handler = Stopped;
            if (handler != null) handler(this);
        }

        /// <summary>Places the 5 recycled cells and gives newly entered cells their symbol.</summary>
        private void Refresh()
        {
            int c = Mathf.FloorToInt(_position);    // strip index nearest the pay line
            float fraction = _position - c;          // 0..1 scroll between two symbols

            for (int j = c - 2; j <= c + 2; j++)
            {
                int slot = Mod(j, CellCount);
                Image image = cells[slot];

                if (_cellStripIndex[slot] != j)
                {
                    // The cell was recycled: it now represents strip index j.
                    image.sprite = _config.GetSprite(_strip.GetSymbol(j + _shift));
                    _cellStripIndex[slot] = j;
                }

                // Row 1 is the pay line. Higher strip index = further UP; scrolling moves symbols DOWN.
                float row = 1f + (c - j) + fraction;
                image.rectTransform.anchoredPosition = new Vector2(0f, (1f - row) * cellHeight);
            }
        }

        private void InvalidateCells()
        {
            for (int i = 0; i < CellCount; i++) _cellStripIndex[i] = int.MinValue;
        }

        private static int Mod(int value, int modulus)
        {
            int result = value % modulus;
            return result < 0 ? result + modulus : result;
        }
    }
}
