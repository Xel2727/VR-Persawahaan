using System;
using System.IO;
using UnityEditor.Android;
using UnityEngine;

namespace LatarBelakang.EditorTools
{
    /// <summary>
    /// Menyuntik dependency Java yang dibutuhkan Google Cardboard ke proyek Gradle
    /// yang di-generate Unity. Dipakai karena Unity 2021.3 tidak punya toggle
    /// "Custom Main Gradle Template" yang bisa diatur lewat API PlayerSettings.
    ///
    /// Versi dependency disamakan dengan Cardboard SDK 1.30.x.
    /// </summary>
    public class AndroidGradlePostProcessor : IPostGenerateGradleAndroidProject
    {
        const string DEPS_MARKER = "// >>> CARDBOARD DEPS";
        const string DEPS = DEPS_MARKER + @"
    implementation 'androidx.appcompat:appcompat:1.6.1'
    implementation 'com.google.android.gms:play-services-vision:20.1.3'
    implementation 'com.google.android.material:material:1.12.0'
    implementation 'com.google.protobuf:protobuf-javalite:3.19.4'
    // <<< CARDBOARD DEPS
";

        public int callbackOrder { get { return 1; } }

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            try
            {
                InjectGradleDependencies(path);
                InjectGradleProperties(path);
                Debug.Log("[LatarBelakang] Gradle Cardboard disuntik ke: " + path);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[LatarBelakang] Gagal menyuntik Gradle Cardboard: " + e.Message);
            }
        }

        static void InjectGradleDependencies(string path)
        {
            string root = Directory.GetParent(path) != null
                ? Directory.GetParent(path).FullName
                : path;

            string[] candidates =
            {
                Path.Combine(root, "launcher", "build.gradle"),
                Path.Combine(path, "launcher", "build.gradle"),
                Path.Combine(path, "build.gradle"),
                Path.Combine(root, "build.gradle")
            };

            foreach (string file in candidates)
            {
                if (!File.Exists(file)) continue;

                string text = File.ReadAllText(file);
                if (text.Contains(DEPS_MARKER)) return;

                int index = text.IndexOf("dependencies {", StringComparison.Ordinal);
                if (index >= 0)
                {
                    int insertAt = index + "dependencies {".Length;
                    text = text.Insert(insertAt, "\n" + DEPS);
                }
                else
                {
                    text += "\n\ndependencies {\n" + DEPS + "}\n";
                }

                File.WriteAllText(file, text);
                return;
            }

            Debug.LogWarning("[LatarBelakang] build.gradle tidak ditemukan; dependency Cardboard tidak disuntik.");
        }

        static void InjectGradleProperties(string path)
        {
            string root = Directory.GetParent(path) != null
                ? Directory.GetParent(path).FullName
                : path;

            string[] candidates =
            {
                Path.Combine(root, "gradle.properties"),
                Path.Combine(path, "gradle.properties")
            };

            foreach (string file in candidates)
            {
                if (!File.Exists(file)) continue;

                string text = File.ReadAllText(file);
                bool changed = false;

                if (text.IndexOf("android.useAndroidX", StringComparison.Ordinal) < 0)
                {
                    text += "\nandroid.useAndroidX=true\n";
                    changed = true;
                }

                if (text.IndexOf("android.enableJetifier", StringComparison.Ordinal) < 0)
                {
                    text += "android.enableJetifier=true\n";
                    changed = true;
                }

                if (changed) File.WriteAllText(file, text);
                return;
            }

            Debug.LogWarning("[LatarBelakang] gradle.properties tidak ditemukan; AndroidX/Jetifier tidak diset.");
        }
    }
}
