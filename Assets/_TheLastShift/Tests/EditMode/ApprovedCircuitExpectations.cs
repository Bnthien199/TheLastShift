using System;
using System.IO;
using UnityEngine;

namespace TheLastShift.Tests
{
    internal static class ApprovedCircuitExpectations
    {
        [Serializable] private class Snapshot { public string[] rows = Array.Empty<string>(); }

        internal static string[] Read()
        {
            const string checkpoint = "Assets/_TheLastShift/Documentation/Validation/Prompt10B6/Checkpoint/Circuits30.json";
            var rows = JsonUtility.FromJson<Snapshot>(File.ReadAllText(checkpoint)).rows;
            // Patch only the authored changes between the 10B6 and pre-10D14 snapshots.
            SetPowered(rows, 14, "5");
            SetPowered(rows, 27, "10.2");
            SetPowered(rows, 18, "17.5");
            SetPowered(rows, 19, "17.5");
            SetPowered(rows, 20, "12");
            var stair = rows[8].Split('|');
            stair[2] = "19";
            stair[3] = "GlobalObjectId_V1-2-6d8d8cf3dd928c740b33245feecf4073-741320311298016131-361722788";
            stair[4] = JsonUtility.ToJson(new Color(.5f, .66f, .62f, 1));
            rows[8] = string.Join("|", stair);
            return rows;
        }

        private static void SetPowered(string[] rows, int index, string gain)
        {
            var fields = rows[index].Split('|');
            fields[2] = gain;
            rows[index] = string.Join("|", fields);
        }
    }
}
