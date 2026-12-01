using System.Collections.Generic;
using HarmonyLib;
using IronNestCoop.Core;
using UnityEngine;

namespace IronNestCoop.Sync
{
    /// <summary>
    /// The split-flap wheels on card consoles (the scout plane's grid square, ...) update their display at most every
    /// 20 ms and drop a change that comes sooner. A fast hand that crosses two symbols and stops leaves the display one
    /// symbol behind its wheel. The other players only get the wheel's final value, so they see the right symbol and the
    /// players disagree (host H4, guest I4). In a session, a dropped change is applied again once the 20 ms have passed.
    /// </summary>
    public sealed class SplitFlapCatchUp : SyncModule
    {
        public override string Name => "splitflap";
        static readonly bool Off = LaunchArgs.Mutant("nosplitflapcatchup");   // used by the tests to prove the catch-up matters

        static readonly List<DialToSplitFlipDisplayBinder> _pending = new List<DialToSplitFlipDisplayBinder>();
        public static int CaughtUp { get; private set; }

        static bool Behind(DialToSplitFlipDisplayBinder b) =>
            b != null && b.dial != null && b.MapDialValueToSymbolIndex(b.dial.AccumulatedValue) != b._lastIndex;

        public override void OnSessionEnd() => _pending.Clear();

        public override void Tick(float dt)
        {
            if (_pending.Count == 0) return;
            for (int i = _pending.Count - 1; i >= 0; i--)
            {
                var b = _pending[i];
                if (b == null || b.dial == null) { _pending.RemoveAt(i); continue; }
                if (Time.unscaledTime - b._lastSentTimeUnscaled < b.minUpdateIntervalSeconds) continue;
                _pending.RemoveAt(i);
                if (!Behind(b) || !b.isActiveAndEnabled) continue;
                b.HandleDialValueChanged(b.dial.AccumulatedValue);
                CaughtUp++;
                CoopLog.Debug($"[splitflap] {b.name} caught up to its wheel ({b.dial.AccumulatedValue:F2} -> index {b._lastIndex})");
            }
        }

        [HarmonyPatch(typeof(DialToSplitFlipDisplayBinder), "HandleDialValueChanged")]
        static class Dropped
        {
            static void Postfix(DialToSplitFlipDisplayBinder __instance)
            {
                try
                {
                    if (Off || !Coop.InSession || !Behind(__instance)) return;
                    foreach (var p in _pending) if (p != null && p.Pointer == __instance.Pointer) return;
                    _pending.Add(__instance);
                }
                catch (System.Exception e) { CoopLog.PatchFailed("SplitFlapCatchUp.Postfix", e); }
            }
        }
    }
}
