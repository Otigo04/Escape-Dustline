using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // Reads the layout of Hollow Mine by name, so the tests of its quests and keys compile without it.
    static class MineTestLayout
    {
        static IEnumerable<object> List(string name)
        {
            Type type = typeof(RaidMaps).Assembly.GetType("Dustline.Raid.MineLayout");
            Assert.IsNotNull(type, "MineLayout");
            var list = (type.GetField(name)?.GetValue(null) ?? type.GetProperty(name)?.GetValue(null)) as IEnumerable;
            Assert.IsNotNull(list, "MineLayout." + name);
            return list.Cast<object>();
        }

        static object Get(object of, string name) => of.GetType().GetField(name)?.GetValue(of) ?? of.GetType().GetProperty(name)?.GetValue(of);

        // id -> where it is
        public static Dictionary<string, Vector3> Exits() => List("Exits").ToDictionary(e => (string)Get(e, "Id"), e => (Vector3)Get(e, "Position"));

        public static (IEnumerable<Vector3> exits, IEnumerable<Vector2> starts, IEnumerable<Vector3> bosses) Points() =>
            (Exits().Values, List("PlayerStarts").Cast<Vector2>(), List("Squads").Where(s => (bool)Get(s, "Boss")).Select(s => (Vector3)Get(s, "Position")));
    }
}
