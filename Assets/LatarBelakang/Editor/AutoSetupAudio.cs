using UnityEditor;
using UnityEngine;

namespace LatarBelakang.EditorTools
{
    /// <summary>
    /// Pasang backsound/SFX otomatis sekali setelah script selesai dikompilasi.
    /// Menu 16 tetap bisa dipakai untuk memasang ulang.
    /// </summary>
    [InitializeOnLoad]
    public static class AutoSetupAudio
    {
        static AutoSetupAudio()
        {
            EditorApplication.delayCall += TrySetup;
        }

        static void TrySetup()
        {
            if (Application.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                return;

            bool hasMusic = GameObject.Find("Backsound") != null;
            bool hasAmbient = GameObject.Find("Audio_Ambient") != null;
            if (hasMusic && hasAmbient) return;

            AudioSetup.Setup();
        }
    }
}
