#if UNITY_ANDROID
using System.IO;
using UnityEditor.Android;

namespace Snake3D.EditorTools
{
    /// <summary>Adds REQUEST_INSTALL_PACKAGES so the in-game updater may open Android's installer.</summary>
    public class AndroidInstallPermission : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 10;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string manifest = Path.Combine(path, "src", "main", "AndroidManifest.xml");
            if (!File.Exists(manifest)) return;
            string xml = File.ReadAllText(manifest);
            if (xml.Contains("REQUEST_INSTALL_PACKAGES")) return;
            int i = xml.IndexOf("<application");
            if (i < 0) return;
            xml = xml.Insert(i, "<uses-permission android:name=\"android.permission.REQUEST_INSTALL_PACKAGES\" />\n  ");
            File.WriteAllText(manifest, xml);
            UnityEngine.Debug.Log("[MeadowSnake] added REQUEST_INSTALL_PACKAGES to " + manifest);
        }
    }
}
#endif
