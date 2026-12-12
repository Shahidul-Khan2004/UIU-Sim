using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace UIU.Simulator.Features.MinigameStarter.Editor
{
    /// <summary>Creates a uniquely named copy with fresh GUIDs before Unity imports any scripts.</summary>
    public sealed class MinigameStarterCreator : EditorWindow
    {
        private const string TemplatePath = "Assets/Features/Templates/MinigameStarter";
        private const string Token = "MinigameStarter";
        private string featureName = "MyMinigame";

        [MenuItem("UIU Simulator/Features/Create Minigame From Starter")]
        public static void Open() => GetWindow<MinigameStarterCreator>("Create Minigame");

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Create a minigame", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Choose a unique PascalCase name, for example CampusQuiz. Use letters and numbers only, starting with an uppercase letter.", MessageType.Info);
            featureName = EditorGUILayout.TextField("Feature name", featureName);
            if (!GUILayout.Button("Create feature")) return;
            try
            {
                string path = CreateFeature(featureName);
                EditorUtility.DisplayDialog("Feature created", $"Created {path}. Wait for scripts to compile, then open its test scene. See its README for the next steps.", "OK");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorUtility.DisplayDialog("Could not create feature", exception.Message, "OK");
            }
        }

        public static string CreateFeature(string name)
        {
            ValidateName(name);
            string project = Directory.GetParent(Application.dataPath).FullName;
            string template = Path.Combine(project, TemplatePath);
            string destination = Path.Combine(Application.dataPath, "Features", name);
            if (Directory.Exists(destination) || File.Exists(destination) || File.Exists(destination + ".meta"))
                throw new InvalidOperationException($"Assets/Features/{name} already exists. Choose another name.");

            // Stage outside Assets, on the project filesystem, so Unity never sees half-renamed scripts.
            string stage = Path.Combine(project, "Library", "MinigameStarter-" + Guid.NewGuid().ToString("N"));
            try
            {
                CreateCopy(template, stage, name);
                Directory.Move(stage, destination);
                AssetDatabase.Refresh();
                return "Assets/Features/" + name;
            }
            finally
            {
                if (Directory.Exists(stage)) Directory.Delete(stage, true);
            }
        }

        private static void ValidateName(string name)
        {
            if (string.IsNullOrEmpty(name) || !Regex.IsMatch(name, @"^[A-Z][A-Za-z0-9]*$") || name == Token)
                throw new ArgumentException("Use a unique PascalCase name beginning with an uppercase letter, for example CampusQuiz.");
        }

        // Also exercised by Edit Mode tests outside Assets, without triggering script compilation.
        public static void CreateCopy(string template, string destination, string name)
        {
            ValidateName(name);
            if (!Directory.Exists(template)) throw new DirectoryNotFoundException("The MinigameStarter template is missing.");
            if (Directory.Exists(destination) || File.Exists(destination)) throw new IOException("The destination already exists.");
            string prefix = template.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            string[] allFiles = Directory.GetFiles(template, "*", SearchOption.AllDirectories);
            var selected = new List<string>();
            var guids = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (string file in allFiles)
            {
                string relative = file.Substring(prefix.Length).Replace('\\', '/');
                // The creator and template tests stay in the template, not in generated features.
                if (relative == "Editor.meta" || relative.StartsWith("Editor/", StringComparison.Ordinal)) continue;
                string extension = Path.GetExtension(file).ToLowerInvariant();
                if (extension != ".meta" && extension != ".cs" && extension != ".unity" && extension != ".prefab" && extension != ".mat" && extension != ".md")
                    throw new InvalidOperationException($"The template contains an unsupported file: {relative}. Update the creator before adding binary assets.");
                selected.Add(file);
                if (extension != ".meta") continue;
                Match match = Regex.Match(File.ReadAllText(file), @"(?m)^guid: ([0-9a-fA-F]{32})\s*$");
                if (!match.Success || guids.ContainsKey(match.Groups[1].Value))
                    throw new InvalidOperationException($"Missing or duplicate GUID in template metadata: {relative}");
                guids.Add(match.Groups[1].Value, Guid.NewGuid().ToString("N"));
            }

            try
            {
                foreach (string file in selected)
                {
                    string relative = file.Substring(prefix.Length).Replace('\\', '/').Replace(Token, name);
                    string output = Path.Combine(destination, relative.Replace('/', Path.DirectorySeparatorChar));
                    Directory.CreateDirectory(Path.GetDirectoryName(output));
                    string contents = File.ReadAllText(file)
                        .Replace("Assets/Features/Templates/MinigameStarter/", "Assets/Features/" + name + "/")
                        .Replace(Token, name);
                    contents = Regex.Replace(contents, @"\b[0-9a-fA-F]{32}\b", match =>
                        guids.TryGetValue(match.Value, out string mapped) ? mapped : match.Value);
                    File.WriteAllText(output, contents);
                }
            }
            catch
            {
                if (Directory.Exists(destination)) Directory.Delete(destination, true);
                throw;
            }
        }
    }
}
