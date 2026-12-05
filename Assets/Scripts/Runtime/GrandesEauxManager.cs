using System;
using System.Collections.Generic;
using UnityEngine;

namespace Versailles
{
    /// <summary>Keeps track of which fountains are running (the visitor's goal: run all the Grandes Eaux).</summary>
    public static class GrandesEauxManager
    {
        static readonly List<Fountain> fountains = new List<Fountain>();
        public static IReadOnlyList<Fountain> Fountains => fountains;
        public static event Action<Fountain> Changed;

        public static int Total => fountains.Count;
        public static int Running { get { int n = 0; foreach (var f in fountains) if (f && f.IsRunning) n++; return n; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { fountains.Clear(); Changed = null; }

        public static void Register(Fountain f)
        {
            if (!fountains.Contains(f))
            {
                fountains.Add(f);
                // list them in visiting order (from the palace towards the Grand Canal)
                fountains.Sort((a, b) => a.transform.position.z.CompareTo(b.transform.position.z) != 0
                    ? a.transform.position.z.CompareTo(b.transform.position.z)
                    : b.transform.position.x.CompareTo(a.transform.position.x));
                Changed?.Invoke(null);
            }
        }

        public static void NotifyChanged(Fountain f) => Changed?.Invoke(f);
    }
}
