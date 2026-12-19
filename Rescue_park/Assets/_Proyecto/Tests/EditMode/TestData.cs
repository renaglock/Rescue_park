using System.IO;
using UnityEngine;

namespace RescueRanch.Tests
{
    // Lee los CSV de docs/datos, que viven fuera del proyecto de Unity.
    public static class TestData
    {
        public static string Read(string fileName)
        {
            return File.ReadAllText(Path.Combine(Application.dataPath, "..", "..", "docs", "datos", fileName));
        }
    }
}
