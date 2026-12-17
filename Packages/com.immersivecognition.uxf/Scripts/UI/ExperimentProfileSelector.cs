using System;
using System.Linq;
using System.IO;
using System.IO.Enumeration;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

namespace UXF.UI
{
    public class ExperimentProfileSelector : MonoBehaviour
    {
        /// <summary>The profile filename index added to Android builds.</summary>
        public const string PackagedProfilesIndex = "uxf/profile-index.json";
        
        public FormElement dropdown;
        UIController uiController;
        string profileKey = "uxf_profile";

        /// <summary>
        /// Awake is called when the script instance is being loaded.
        /// </summary>
        void Awake()
        {
            uiController = GetComponentInParent<UIController>();
        }


        /// <summary>
        /// Start is called on the frame when a script is enabled just before
        /// any of the Update methods is called the first time.
        /// </summary>
        void Start()
        {
            Populate();
        }


        public void Populate(bool retry = true)
        {
            if (Application.platform == RuntimePlatform.Android)
            {
                StartCoroutine(PopulatePackagedProfiles());
                return;
            }

            if (!Directory.Exists(Application.streamingAssetsPath))
            {
                Utilities.UXFDebugLogWarning("StreamingAssets folder was moved or deleted! Creating a new one.");
                Directory.CreateDirectory(Application.streamingAssetsPath);
            }

            var profileNames = Directory.GetFiles(Application.streamingAssetsPath, uiController.settingsSearchPattern)
                .Select(f => Path.GetFileName(f))
                .ToList();

            if (profileNames.Count > 0)
            {
                SetOptions(profileNames);
            }
            else
            {
                string newName = uiController.settingsSearchPattern.Replace("*", "my_experiment");
                string newPath = Path.Combine(Application.streamingAssetsPath, newName);
                if (!File.Exists(newPath))
                {
                    File.WriteAllText(newPath, "{\n}");
                    Utilities.UXFDebugLogErrorFormat("No profiles found in {0} that match search pattern {1}. A blank one called {2} has been made for you.", Application.streamingAssetsPath, uiController.settingsSearchPattern, newName);
                    if (retry) Populate(retry: false);
                }
            }
        }

        IEnumerator PopulatePackagedProfiles()
        {
            string url = Application.streamingAssetsPath.TrimEnd('/') + "/" + PackagedProfilesIndex;
            using (var request = UnityWebRequest.Get(url))
            {
                yield return request.SendWebRequest();
                if (request.result != UnityWebRequest.Result.Success)
                {
                    Utilities.UXFDebugLogErrorFormat("Cannot load the UXF profile index at {0}: {1}", url, request.error);
                    yield break;
                }

                string pattern = uiController.settingsSearchPattern;
                var profileNames = MatchPackagedProfiles(request.downloadHandler.text, pattern);
                if (profileNames.Count == 0)
                    Utilities.UXFDebugLogWarning($"No packaged experiment profiles match '{pattern}'.");
                SetOptions(profileNames);
            }
        }

        internal static List<string> MatchPackagedProfiles(string indexJson, string searchPattern)
        {
            var names = DeserializeProfileJson(indexJson) as List<object>;
            if (names == null) return new List<string>();

            return names.OfType<string>()
                .Where(name => FileSystemName.MatchesSimpleExpression(searchPattern, name, ignoreCase: false))
                .ToList();
        }

        internal static string GetPackagedProfileUrl(string streamingAssetsPath, string profileName)
        {
            return streamingAssetsPath.TrimEnd('/') + "/" + Uri.EscapeDataString(profileName);
        }

        internal static object DeserializeProfileJson(string text)
        {
            try
            {
                return MiniJSON.Json.Deserialize(text);
            }
            catch (OverflowException)
            {
                // MiniJSON can convert end-of-input or an invalid code point to a char.
                return null;
            }
            catch (FormatException)
            {
                // Invalid Unicode escapes can fail before MiniJSON returns a result.
                return null;
            }
        }

        void SetOptions(List<string> profileNames)
        {
            int profileIdx = profileNames.IndexOf(PlayerPrefs.GetString(profileKey, string.Empty));
            if (profileIdx < 0)
                dropdown.SetContents(profileNames);
            else
                dropdown.SetContents(Tuple.Create(profileIdx, (IEnumerable<string>)profileNames));
        }


        public void ShowFolder()
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN || UNITY_STANDALONE_LINUX || UNITY_EDITOR_LINUX || UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
            string winPath = Application.streamingAssetsPath.Replace("/", "\\");
            System.Diagnostics.Process.Start("explorer.exe", "/root," + winPath);
#else
            Utilities.UXFDebugLogError("Cannot open directory unless on PC platform!");
#endif
        }

        /// <summary>
        /// This function is called when the MonoBehaviour will be destroyed.
        /// </summary>
        void OnDestroy()
        {
            string current = (string) dropdown.GetContents();
            if (!string.IsNullOrEmpty(current)) PlayerPrefs.SetString(profileKey, current);
        }

    }

}
