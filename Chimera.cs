using System;
using System.Collections.Generic;
using System.Reflection;

namespace ReverseDetent
{
    /// <summary>
    /// Optional support for Aryx's MC-260 Chimera, whose reversers are its own component rather than the
    /// game's. They open while the brake is held with some throttle applied, and custom axis 1 is its flaps.
    /// Everything is looked up by name, so this mod neither needs nor references the Chimera.
    /// No Unity calls, so it can be tested outside the game (see LeverTests.cs).
    /// </summary>
    public class ChimeraReverser
    {
        const string AssemblyName = "Aryx_MC260_Chimera";
        const string TypeName = "Aryx_MC260_Chimera.AryxThrustReverser";
        const float BucketsOpen = 0.9f;
        const float ArmingMargin = 0.03f;

        public Type Component;
        public FieldInfo Fan, Position, Armed, MinThrottle, MinSpeed;

        /// <summary>Null when the Chimera is not installed. Throws if it is, but no longer looks as expected.</summary>
        public static ChimeraReverser Find(IEnumerable<Assembly> loaded)
        {
            foreach (Assembly a in loaded)
            {
                if (a.GetName().Name != AssemblyName) continue;
                ChimeraReverser c = new ChimeraReverser();
                c.Component = a.GetType(TypeName, false);
                if (c.Component == null) throw new MissingMemberException(TypeName);
                c.Fan = c.Field("turbofan", null);
                c.Position = c.Field("position", typeof(float));
                c.Armed = c.Field("reverserArmed", typeof(bool));
                c.MinThrottle = c.Field("minimumThrottle", typeof(float));
                c.MinSpeed = c.Field("minimumArmingSpeed", typeof(float));
                return c;
            }
            return null;
        }

        FieldInfo Field(string name, Type type)
        {
            FieldInfo f = Component.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (f == null || (type != null && f.FieldType != type)) throw new MissingFieldException(TypeName, name);
            return f;
        }

        /// <summary>
        /// Throttle to use in reverse. The reversers need a little throttle before they open, so give them just
        /// that much until they have, and none at all when they cannot open because the aircraft is too slow.
        /// </summary>
        public static float Throttle(float reverse, float position, bool armed, float speed, float minThrottle, float minSpeed)
        {
            float arming = Math.Min(1f, minThrottle + ArmingMargin);
            if (armed && position >= BucketsOpen) return Math.Max(reverse, arming);
            return armed || speed >= minSpeed ? arming : 0f;
        }
    }
}
