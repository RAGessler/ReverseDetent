using System;
using ReverseDetent;

/// <summary>Drives the lever the way the game does, at 60 fps. Not part of the mod.</summary>
static class LeverTests
{
    const float Dt = 1f / 60f;
    static int failures;

    class Sim
    {
        public Lever L = new Lever();
        public float T;             // game throttle, 0..1
        public bool Ground;
        public float Speed = 70f;
        public float MaxReverse;

        public void Run(float raw, float seconds)
        {
            MaxReverse = 0f;
            for (int i = 0; i < (int)Math.Round(seconds / Dt); i++)
            {
                if (!L.AxisMode) T = Math.Max(0f, Math.Min(1f, T + raw * Dt));
                L.Tick(raw, T, Ground, Speed, Dt);
                if (L.HoldIdle) T = 0f;
                MaxReverse = Math.Max(MaxReverse, L.Reverse);
            }
        }
    }

    static void Check(string name, bool ok)
    {
        Console.WriteLine((ok ? "ok    " : "FAIL  ") + name);
        if (!ok) failures++;
    }

    static bool Near(float a, float b) { return Math.Abs(a - b) < 0.0001f; }

    static Sim Landed(bool auto)
    {
        Sim s = new Sim { T = 0.4f };
        s.L.AutoOnTouchdown = auto;
        s.Run(0, 5); s.Run(-1, 1);
        s.Ground = true;
        return s;
    }

    static int Main()
    {
        Sim s = new Sim { T = 0.4f };
        s.Run(0, 5); s.Run(-1, 3);
        Check("holding down in flight stops at idle", s.T == 0f && s.MaxReverse == 0f);
        s.Ground = true; s.Run(-1, 2);
        Check("still holding the same press through touchdown stays at airbrake", s.MaxReverse == 0f);
        s.Run(0, 0.2f); s.Run(-1, 0.5f);
        Check("second press gives partial reverse", s.L.Reverse > 0.4f && s.L.Reverse < 0.6f);
        s.Run(0, 1);
        Check("reverse stays where it was left", s.L.Reverse > 0.4f && s.L.Reverse < 0.6f);
        s.Run(-1, 2);
        Check("reaches full reverse", s.L.Reverse == 1f);
        s.Run(1, 0.4f);
        Check("no forward thrust until out of reverse", s.L.Reverse > 0f && s.T == 0f);
        s.Run(1, 0.6f);
        Check("holding up goes from reverse straight to forward thrust", s.L.Reverse == 0f && s.T > 0.4f);
        s.Run(-1, 3);
        Check("holding down from forward still stops at airbrake", s.T == 0f && s.MaxReverse == 0f);
        s.Run(0, 0.2f); s.Run(-1, 0.5f);
        Check("a new press is still needed for reverse", s.L.Reverse > 0.4f);
        s.Run(1, 0.27f); s.Run(0, 1);
        Check("letting go of up at idle stays at idle", s.L.Reverse == 0f && s.T < 0.05f);

        s = new Sim(); s.Run(0, 5); s.Run(-1, 1);
        Check("second press in flight does not reverse", s.MaxReverse == 0f);
        s.Ground = true; s.Run(-1, 1.1f);
        Check("held second press engages at touchdown", s.L.Reverse == 1f);
        s.Ground = false; s.Run(0, 0.5f);
        Check("bounce keeps reverse", s.L.Reverse == 1f);
        s.Run(0, 1);
        Check("long bounce keeps reverse", s.L.Reverse == 1f);
        s.Run(0, 10); s.Ground = true; s.Run(0, 1);
        Check("still in reverse after coming back down", s.L.Reverse == 1f);
        s.Ground = false; s.Run(1, 1);
        Check("throttling up in the air goes to forward thrust", s.L.Reverse == 0f && s.T > 0.4f);
        s.Run(-1, 1); s.Run(0, 0.1f); s.Run(-1, 1);
        Check("cancelled in the air, it cannot come back on until landing", s.MaxReverse == 0f);
        s.Run(0, 0.1f); s.Run(1, 0.5f);
        Check("throttle works after cancelling in the air", s.T > 0.4f);

        s = new Sim { Ground = true, Speed = 0f }; s.L.AutoOnTouchdown = true;
        s.Run(0, 10);
        Check("auto does nothing when spawning on the ground", s.MaxReverse == 0f);
        s = Landed(false); s.Run(0, 3);
        Check("auto off: no reverse by itself", s.MaxReverse == 0f);
        s = Landed(true); s.Run(0, 3);
        Check("auto on: full reverse after touchdown", s.L.Reverse == 1f);
        s.Speed = 5f; s.Run(0, 0.1f);
        Check("auto stows at low speed", s.L.Reverse == 0f);
        s.Run(0, 3);
        Check("auto does not engage again", s.MaxReverse == 0f);
        s.Run(-1, 1);
        Check("manual reverse still works at low speed", s.L.Reverse > 0.9f);
        s = new Sim { T = 0.4f }; s.L.AutoOnTouchdown = true; s.Run(0, 5); s.Ground = true; s.Run(0, 1);
        Check("auto waits for idle", s.MaxReverse == 0f);
        s.Run(-1, 2);
        Check("auto engages when throttle is cut", s.L.Reverse == 1f);
        s = Landed(true); s.Run(0, 2); s.Run(1, 1);
        Check("go-around from auto reverse", s.L.Reverse == 0f && s.T > 0.4f);

        s = Landed(true); s.Run(0, 2); s.Ground = false; s.Run(0, 5);
        Check("auto: long bounce keeps reverse", s.L.Reverse == 1f);
        s.Run(1, 1);
        Check("auto: go-around from a bounce", s.L.Reverse == 0f && s.T > 0.4f);
        s = new Sim { T = 0.4f }; s.L.AutoOnTouchdown = true; s.Run(0, 5); s.Ground = true; s.Run(0, 0.2f); s.Ground = false; s.Run(-1, 1.5f);
        Check("auto: does not engage in the air during a bounce", s.MaxReverse == 0f);
        s.Ground = true; s.Run(0, 2);
        Check("auto: engages when the bounce ends", s.L.Reverse == 1f);

        s = new Sim { Ground = true }; s.L.AxisMode = true; s.Run(-1, 2);
        Check("axis: lever down at spawn does not reverse", s.MaxReverse == 0f);
        s.T = 1f; s.Run(1, 1);
        Check("axis: full forward", s.L.Forward == 1f && s.L.Reverse == 0f);
        s.T = 0.28f; s.Run(0, 1);
        Check("axis: airbrake band", s.L.Forward == 0f && s.L.Reverse == 0f);
        s.T = 0f; s.Run(-1, 1);
        Check("axis: full reverse at the bottom", s.L.Reverse > 0.999f);
        s.Ground = false; s.Run(-1, 5);
        Check("axis: bounce keeps reverse", s.L.Reverse > 0.999f);
        s.T = 0.28f; s.Run(0, 1);
        Check("axis: raising the lever cancels reverse", s.L.Reverse == 0f);
        s.T = 0f; s.Run(-1, 2);
        Check("axis: no new reverse in flight", s.L.Reverse == 0f);

        Check("chimera: not installed is fine", ChimeraReverser.Find(AppDomain.CurrentDomain.GetAssemblies()) == null);
        Check("chimera: just enough throttle to open the reversers", Near(ChimeraReverser.Throttle(1f, 0f, false, 60f, 0.05f, 5f), 0.08f));
        Check("chimera: low throttle until they are open", Near(ChimeraReverser.Throttle(1f, 0.5f, true, 60f, 0.05f, 5f), 0.08f));
        Check("chimera: full throttle once open", ChimeraReverser.Throttle(1f, 1f, true, 60f, 0.05f, 5f) == 1f);
        Check("chimera: stays open at tiny reverse settings", ChimeraReverser.Throttle(0.01f, 1f, true, 60f, 0.05f, 5f) > 0.05f);
        Check("chimera: stays open below the arming speed", ChimeraReverser.Throttle(1f, 1f, true, 2f, 0.05f, 5f) == 1f);
        Check("chimera: no throttle when too slow to open", ChimeraReverser.Throttle(1f, 0f, false, 2f, 0.05f, 5f) == 0f);
        Check("chimera: throttle cut if they close", Near(ChimeraReverser.Throttle(1f, 0.95f, false, 60f, 0.05f, 5f), 0.08f));

        Console.WriteLine(failures == 0 ? "All passed" : failures + " FAILED");
        return failures;
    }
}
