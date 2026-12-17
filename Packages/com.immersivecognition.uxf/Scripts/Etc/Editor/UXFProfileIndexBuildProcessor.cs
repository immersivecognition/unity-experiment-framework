using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UXF.UI;

namespace UXF.EditorUtils
{
    class UXFProfileIndexBuildProcessor : BuildPlayerProcessor
    {
        public override void PrepareForBuild(BuildPlayerContext context)
        {
            if (context.BuildPlayerOptions.target != BuildTarget.Android) return;

            string indexPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Library", "UXF", "profile-index.json"));
            Directory.CreateDirectory(Path.GetDirectoryName(indexPath));
            File.WriteAllText(indexPath, BuildIndex(Application.streamingAssetsPath));
            context.AddAdditionalPathToStreamingAssets(indexPath, ExperimentProfileSelector.PackagedProfilesIndex);
        }

        internal static string BuildIndex(string directory)
        {
            var names = Directory.Exists(directory)
                ? Directory.EnumerateFiles(directory)
                    .Select(Path.GetFileName)
                    .Where(name => !name.EndsWith(".meta", StringComparison.OrdinalIgnoreCase))
                    .OrderBy(name => name, StringComparer.Ordinal)
                    .ToArray()
                : Array.Empty<string>();
            return MiniJSON.Json.Serialize(names);
        }
    }
}
