using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Events;
using UXF.UI;

namespace UXF.Tests
{
    public class TestPackagedExperimentProfiles
    {
        const BindingFlags InternalMethod = BindingFlags.Static | BindingFlags.NonPublic;

        [Test]
        public void PackagedProfilesUseTopLevelFilesMatchingTheConfiguredPattern()
        {
            string folder = Path.Combine(Path.GetTempPath(), $"uxf-profiles-{Guid.NewGuid():N}");
            Directory.CreateDirectory(folder);
            try
            {
                File.WriteAllText(Path.Combine(folder, "profile 2.json"), "{}");
                File.WriteAllText(Path.Combine(folder, "profile 1.json"), "{}");
                File.WriteAllText(Path.Combine(folder, "profile 2.json.meta"), "");
                File.WriteAllText(Path.Combine(folder, "notes.txt"), "");
                string nested = Directory.CreateDirectory(Path.Combine(folder, "nested")).FullName;
                File.WriteAllText(Path.Combine(nested, "profile 3.json"), "{}");

                Type processor = Type.GetType("UXF.EditorUtils.UXFProfileIndexBuildProcessor, UXF.Editor", true);
                string index = (string)processor.GetMethod("BuildIndex", InternalMethod).Invoke(null, new object[] { folder });
                var names = (List<string>)typeof(ExperimentProfileSelector).GetMethod("MatchPackagedProfiles", InternalMethod)
                    .Invoke(null, new object[] { index, "profile ?.json" });

                Assert.That(names, Is.EqualTo(new[] { "profile 1.json", "profile 2.json" }));
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }

        [Test]
        public void PackagedProfileUrlKeepsTheArchivePrefixAndEscapesTheFilename()
        {
            const string streamingAssets = "jar:file:///app/base.apk!/assets";
            var uri = (string)typeof(ExperimentProfileSelector).GetMethod("GetPackagedProfileUrl", InternalMethod)
                .Invoke(null, new object[] { streamingAssets, "profile #1.json" });

            Assert.That(uri, Is.EqualTo(streamingAssets + "/profile%20%231.json"));
        }

        [TestCase("{")]
        [TestCase("{\"bad\": \"\\uZ000\"}")]
        public void MalformedProfileJsonReturnsNoData(string text)
        {
            var result = typeof(ExperimentProfileSelector).GetMethod("DeserializeProfileJson", InternalMethod)
                .Invoke(null, new object[] { text });

            Assert.That(result, Is.Null);
        }

        [TestCase(null)]
        [TestCase("")]
        public void SessionUiShowsASettingsFaultWhenNoProfileIsSelected(string selection)
        {
            var form = new GameObject("Settings selection");
            try
            {
                var controller = form.AddComponent<UIController>();
                var field = form.AddComponent<FormElement>();
                field.Initialise(() => selection, _ => { });
                controller.settingsElement = field;
                var fault = (UnityEvent)typeof(FormElement)
                    .GetField("onDisplayFault", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(field);
                int faults = 0;
                fault.AddListener(() => faults++);

                controller.TryBeginSessionFromUI();

                Assert.That(faults, Is.EqualTo(1));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(form);
            }
        }
    }
}
