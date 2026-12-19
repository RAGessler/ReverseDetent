using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace ReverseDetent
{
    public enum ThrottleInput { Buttons, Axis }

    [BepInPlugin("ragessler.reversedetent", "Reverse Detent", "1.0.0")]
    public class Plugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log;
        internal static ConfigEntry<bool> Enabled;
        internal static ConfigEntry<ThrottleInput> Input;
        internal static ConfigEntry<bool> AutoOnTouchdown;
        internal static ConfigEntry<bool> AllowInFlight;
        internal static ConfigEntry<float> RampSeconds;
        internal static ConfigEntry<float> AxisZone;
        internal static ConfigEntry<float> AutoStowKmh;

        void Awake()
        {
            Log = Logger;
            Enabled = Config.Bind("General", "Enabled", true, "Add a reverse range below idle on aircraft with jet thrust reversers (the C-75).");
            Input = Config.Bind("General", "ThrottleInput", ThrottleInput.Buttons,
                "Buttons: throttle is on keys or gamepad buttons. It stops at AIRBRAKE; release and hold 'throttle down' again for reverse.\n" +
                "Axis: throttle is a physical lever or slider. The bottom of its travel becomes reverse.");
            AutoOnTouchdown = Config.Bind("General", "AutoReverseOnTouchdown", false,
                "Buttons mode: after touchdown, go to full reverse by itself once the throttle is at idle.");
            AutoStowKmh = Config.Bind("General", "AutoStowSpeedKmh", 40f,
                new ConfigDescription("Reverse engaged by AutoReverseOnTouchdown is cancelled below this speed.", new AcceptableValueRange<float>(0f, 200f)));
            AllowInFlight = Config.Bind("General", "AllowInFlight", false, "Allow the throttle to enter reverse without wheels on the ground.");
            RampSeconds = Config.Bind("General", "RampSeconds", 1f,
                new ConfigDescription("Buttons mode: how long to hold 'throttle down' to go from idle to full reverse.", new AcceptableValueRange<float>(0.1f, 5f)));
            AxisZone = Config.Bind("General", "AxisReverseZone", 0.3f,
                new ConfigDescription("Axis mode: share of the lever's travel used for reverse.", new AcceptableValueRange<float>(0.1f, 0.6f)));

            new Harmony("ragessler.reversedetent").PatchAll(typeof(Plugin).Assembly);
            Log.LogInfo("Reverse Detent loaded");
        }
    }

    /// <summary>Ties the lever to the aircraft the local player is flying.</summary>
    static class Controller
    {
        static readonly FieldInfo PilotField = AccessTools.Field(typeof(PilotBaseState), "pilot");
        static readonly FieldInfo InputsField = AccessTools.Field(typeof(PilotBaseState), "controlInputs");
        static readonly FieldInfo FanAircraft = AccessTools.Field(typeof(Turbofan), "aircraft");
        static readonly FieldInfo FanEfficiency = AccessTools.Field(typeof(Turbofan), "reverseThrustEfficiency");
        static readonly FieldInfo FanAmount = AccessTools.Field(typeof(Turbofan), "reverseThrustAmount");
        static readonly FieldInfo GearAircraft = AccessTools.Field(typeof(LandingGear), "aircraft");

        const float BucketsOpen = 0.9f;

        static PilotPlayerState state;
        static Aircraft aircraft;
        static ControlInputs inputs;
        static readonly List<Turbofan> fans = new List<Turbofan>();
        static readonly List<LandingGear> gears = new List<LandingGear>();
        static Lever lever = new Lever();
        static bool wasReversing;

        internal static bool IsReversing(ControlInputs i)
        {
            return wasReversing && i != null && i == inputs;
        }

        /// <summary>Runs after the game has turned player input into throttle and custom axis 1.</summary>
        internal static void AfterThrottle(PilotPlayerState s, Rewired.Player player, ref float simulatedThrottle)
        {
            Pilot pilot = (Pilot)PilotField.GetValue(s);
            if (pilot == null || pilot.aircraft == null) return;
            if (s != state || pilot.aircraft != aircraft) Attach(s, pilot.aircraft);
            if (fans.Count == 0) return;

            ControlInputs ci = (ControlInputs)InputsField.GetValue(s);
            inputs = ci;
            if (!Plugin.Enabled.Value)
            {
                if (wasReversing) { ci.customAxis1 = 1f; ci.throttle = 0f; }
                wasReversing = false;
                lever = new Lever();
                return;
            }

            // The game calls this from both Update and FixedUpdate. The lever only moves in Update,
            // but the result has to be written every time because the game has just overwritten it.
            if (!Time.inFixedTimeStep)
            {
                lever.AxisMode = Plugin.Input.Value == ThrottleInput.Axis;
                lever.AutoOnTouchdown = Plugin.AutoOnTouchdown.Value;
                lever.AllowInFlight = Plugin.AllowInFlight.Value;
                lever.RampSeconds = Plugin.RampSeconds.Value;
                lever.AxisZone = Plugin.AxisZone.Value;
                lever.AutoStowSpeed = Plugin.AutoStowKmh.Value / 3.6f;

                // With the modifier held the throttle keys drive custom axis 1 instead.
                float raw = player.GetButton("Axis Modifier") ? 0f : Mathf.Clamp(player.GetAxisRaw("Throttle"), -1f, 1f);
                lever.Tick(raw, ci.throttle, OnGround(), aircraft.speed, Time.deltaTime);
            }

            if (lever.HoldIdle) simulatedThrottle = PlayerSettings.throttleUseNegative ? -1f : 0f;

            if (lever.Reverse > 0f)
            {
                ci.customAxis1 = 0f;
                // Stay at idle until the buckets are open, so spooling up never pushes forward.
                ci.throttle = BucketOpening() >= BucketsOpen ? lever.Reverse : 0f;
                wasReversing = true;
                return;
            }

            if (wasReversing) ci.customAxis1 = 1f;
            wasReversing = false;
            if (lever.HoldIdle) ci.throttle = 0f;
            else if (lever.AxisMode) ci.throttle = lever.Forward;
        }

        static void Attach(PilotPlayerState s, Aircraft a)
        {
            state = s;
            aircraft = a;
            wasReversing = false;
            lever = new Lever();
            fans.Clear();
            gears.Clear();

            // Parts can be detached from the aircraft's hierarchy, so match on the aircraft they point to.
            foreach (Turbofan f in UnityEngine.Object.FindObjectsByType<Turbofan>(FindObjectsSortMode.None))
                if ((Aircraft)FanAircraft.GetValue(f) == a && (float)FanEfficiency.GetValue(f) > 0f) fans.Add(f);
            if (fans.Count == 0) return;
            foreach (LandingGear g in UnityEngine.Object.FindObjectsByType<LandingGear>(FindObjectsSortMode.None))
                if ((Aircraft)GearAircraft.GetValue(g) == a) gears.Add(g);

            Plugin.Log.LogInfo("Attached to " + a.definition.unitName + ": " + fans.Count + " reversers, " + gears.Count + " landing gear");
        }

        static bool OnGround()
        {
            foreach (LandingGear g in gears)
                if (g != null && g.WeightOnWheel(0f)) return true;
            return false;
        }

        static float BucketOpening()
        {
            float most = 0f;    // the most open one, so a dead engine cannot block the rest
            foreach (Turbofan f in fans)
                if (f != null) most = Mathf.Max(most, (float)FanAmount.GetValue(f));
            return most;
        }

        internal static string Label(ControlInputs i)
        {
            return "REV " + Mathf.RoundToInt(i.throttle * 100f) + "%";
        }
    }

    [HarmonyPatch(typeof(PilotPlayerState), "PlayerThrottleAxis1Controls")]
    static class ThrottlePatch
    {
        static bool failed;

        static void Postfix(PilotPlayerState __instance, Rewired.Player ___player, ref float ___simulatedThrottle)
        {
            if (failed) return;
            try { Controller.AfterThrottle(__instance, ___player, ref ___simulatedThrottle); }
            catch (Exception e)
            {
                failed = true;  // leave the stock throttle working rather than fail every frame
                Plugin.Log.LogError("Reverse Detent switched itself off: " + e);
            }
        }
    }

    // Show "REV 60%" instead of a plain percentage, on both HUD styles.
    [HarmonyPatch(typeof(NuclearOption.PhysicalHUD.PhysicalThrottleGauge), "UpdateText")]
    static class PhysicalGaugePatch
    {
        static void Postfix(ControlInputs ___inputs, TextMeshPro ___throttleReading)
        {
            if (Controller.IsReversing(___inputs) && ___inputs.throttle > 0.001f) ___throttleReading.text = Controller.Label(___inputs);
        }
    }

    [HarmonyPatch(typeof(ThrottleGauge), "UpdateThrottleDisplay")]
    static class GaugePatch
    {
        static void Postfix(ControlInputs ___inputs, TextMeshProUGUI ___throttleReading)
        {
            if (Controller.IsReversing(___inputs) && ___inputs.throttle > 0.001f) ___throttleReading.text = Controller.Label(___inputs);
        }
    }
}
