using System;

namespace ReverseDetent
{
    /// <summary>
    /// The throttle lever, with a reverse range below idle. No Unity calls, so it can be tested
    /// outside the game (see LeverTests.cs).
    /// </summary>
    public class Lever
    {
        // Settings
        public bool AxisMode;               // false: throttle keys/buttons, true: a physical throttle axis
        public bool AutoOnTouchdown;
        public bool AllowInFlight;
        public float RampSeconds = 1f;      // time to go from idle to full reverse on keys
        public float AxisZone = 0.3f;       // share of a physical axis given to reverse
        public float AutoStowSpeed = 11f;   // m/s

        // Output
        public float Reverse;               // 0 = not in reverse, 1 = full reverse
        public float Forward;               // forward throttle to use while not in reverse
        public bool HoldIdle;               // keep the game's own throttle pinned at idle

        const float Pressed = 0.5f;
        const float IdleThrottle = 0.001f;
        const float BounceGrace = 1f;       // a bounce shorter than this does not stow the reversers
        const float MinFlight = 2f;         // airborne at least this long before a touchdown counts
        const float AxisDetent = 0.05f;

        float prevRaw;
        float airTime;
        bool armed;         // a fresh "throttle down" press was made at idle and is still held
        bool autoPending;   // touched down, waiting for the throttle to be at idle
        bool autoActive;    // reverse was engaged by AutoOnTouchdown
        bool leverRaised;   // axis mode: the lever has been at idle or above since spawning

        /// <param name="raw">Throttle input, -1..1 (keys give exactly -1, 0 or 1)</param>
        /// <param name="throttle">Throttle the game worked out from that input, 0..1</param>
        public void Tick(float raw, float throttle, bool onGround, float speed, float dt)
        {
            if (onGround)
            {
                if (airTime > MinFlight && AutoOnTouchdown) autoPending = true;
                airTime = 0f;
            }
            else
            {
                airTime += dt;
                if (airTime > BounceGrace) autoPending = false;
            }

            bool inReverse = Reverse > 0f;
            // Engaging needs the wheels down. Once engaged, a short bounce is ignored.
            bool allowed = AllowInFlight || onGround || (inReverse && airTime <= BounceGrace);

            if (AxisMode) TickAxis(throttle, allowed, dt);
            else TickKeys(raw, throttle, allowed, speed, dt);

            prevRaw = raw;
        }

        void TickKeys(float raw, float throttle, bool allowed, float speed, float dt)
        {
            Forward = throttle;
            bool down = raw < -Pressed;
            bool up = raw > Pressed;
            bool downPress = down && prevRaw >= -Pressed;
            bool upPress = up && prevRaw <= Pressed;
            float step = dt / Math.Max(RampSeconds, 0.05f);

            if (Reverse > 0f)
            {
                HoldIdle = true;
                if (downPress || up) autoActive = false;

                if (!allowed || (autoActive && speed < AutoStowSpeed)) { Stow(); return; }

                if (up) Reverse -= 2f * step;               // come out quickly, for a go-around
                else if (down || autoActive) Reverse += step;

                if (Reverse <= 0f) Stow();
                else if (Reverse > 1f) Reverse = 1f;
                return;
            }

            // Idle or forward. After leaving reverse the lever stops at idle until a new "up" press.
            if (HoldIdle && (upPress || !up)) HoldIdle = false;
            if (HoldIdle) return;

            bool idle = throttle <= IdleThrottle;
            if (!down) armed = false;
            else if (downPress && idle) armed = true;
            if (up) autoPending = false;

            if (!allowed || !idle) return;
            if (armed) Reverse = step;
            else if (autoPending && speed > AutoStowSpeed) { Reverse = step; autoActive = true; }
            else return;

            autoPending = false;
            HoldIdle = true;
            if (Reverse > 1f) Reverse = 1f;
        }

        void TickAxis(float throttle, bool allowed, float dt)
        {
            HoldIdle = false;
            Forward = Clamp01((throttle - AxisZone) / (1f - AxisZone));
            if (throttle >= AxisZone - AxisDetent) leverRaised = true;

            float target = 0f;
            if (allowed && leverRaised)
                target = Clamp01((AxisZone - AxisDetent - throttle) / Math.Max(AxisZone - AxisDetent, 0.01f));
            float step = 2f * dt;   // only smooths the jump if the lever is already down at touchdown
            Reverse += Math.Max(-step, Math.Min(step, target - Reverse));
            if (!allowed || Reverse < 0.0001f) Reverse = 0f;
        }

        void Stow()
        {
            Reverse = 0f;
            armed = false;
            autoActive = false;
            autoPending = false;
        }

        static float Clamp01(float v) { return v < 0f ? 0f : (v > 1f ? 1f : v); }
    }
}
