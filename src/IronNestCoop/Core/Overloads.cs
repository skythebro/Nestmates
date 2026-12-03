using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;

namespace IronNestCoop.Core
{
    /// <summary>
    /// Patch targets for game methods that have overloads. Game update 1.1 (build 27094988) added an "instigator"
    /// parameter to many methods and kept the old signature as a short forwarder, so a patch by name alone became
    /// ambiguous. Longest picks the overload with the most parameters (the one with the real body, which the game
    /// calls); All is for methods whose overloads each have their own body.
    /// </summary>
    public static class Overloads
    {
        static IEnumerable<MethodInfo> Named(Type t, string name) => AccessTools.GetDeclaredMethods(t).Where(m => m.Name == name);

        public static IEnumerable<MethodBase> Longest(Type t, string name)
        {
            var m = Named(t, name).OrderByDescending(x => x.GetParameters().Length).FirstOrDefault();
            if (m != null) yield return m;
        }

        public static IEnumerable<MethodBase> All(Type t, string name) => Named(t, name);
    }
}
