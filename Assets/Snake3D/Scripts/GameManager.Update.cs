using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

namespace Snake3D
{
    /// <summary>
    /// Auto-update: on start the game reads hub/feed.json (the same file Agora uses). If it names a newer build, the title
    /// screen shows an UPDATE bar; one tap downloads the APK inside the game and opens Android's installer.
    /// </summary>
    public partial class GameManager
    {
        const string FeedUrl = "https://raw.githubusercontent.com/polemarxos/Snake3D/main/hub/feed.json";

        [System.Serializable] class Feed { public int versionCode; public string versionName; public string apk; }

        Feed newVersion;          // set when a newer build is out
        int myCode = -1;
        bool updHidden;           // "later" for this session
        long dlId = -1;           // DownloadManager id while downloading
        float dlProgress = -1f;   // 0..1 while downloading
        string updMsg;

        int MyVersionCode()
        {
            if (myCode >= 0) return myCode;
            myCode = 0;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                var up = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                var act = up.GetStatic<AndroidJavaObject>("currentActivity");
                var pm = act.Call<AndroidJavaObject>("getPackageManager");
                var info = pm.Call<AndroidJavaObject>("getPackageInfo", act.Call<string>("getPackageName"), 0);
                myCode = info.Get<int>("versionCode");
            }
            catch (System.Exception e) { Debug.LogWarning("[Snake3D] versionCode: " + e.Message); }
#endif
            return myCode;
        }

        IEnumerator CheckForUpdate()
        {
            if (shotsMode) yield break;
            yield return new WaitForSecondsRealtime(2f);
            var req = UnityWebRequest.Get(FeedUrl + "?t=" + System.DateTime.UtcNow.Ticks / 600000000L);
            req.timeout = 15;
            yield return req.SendWebRequest();
            bool ok = string.IsNullOrEmpty(req.error) && req.responseCode == 200;
            string text = ok ? req.downloadHandler.text : null;
            req.Dispose();
            if (!ok) yield break; // offline: just play
            Feed f = null;
            try { f = JsonUtility.FromJson<Feed>(text); } catch { }
            if (f == null || string.IsNullOrEmpty(f.apk)) yield break;
            int mine = MyVersionCode();
            if (mine > 0 && f.versionCode > mine) { newVersion = f; Debug.Log("[Snake3D] update available: " + f.versionName + " (" + f.versionCode + ")"); }
        }

        /// <summary>The bar at the top of the title screen.</summary>
        void DrawUpdateBar(float y)
        {
            if (newVersion == null || updHidden) return;
            float w = Mathf.Min(680, VW - 40), x = (VW - w) / 2;
            if (dlProgress >= 0f)
            {
                Panel(R(x, y, w, 84));
                GUI.DrawTexture(R(x + 16, y + 56, (w - 32) * Mathf.Clamp01(dlProgress), 12), Texture2D.whiteTexture, ScaleMode.StretchToFill, false, 0, Skins.H("66BB6A"), 0, 6);
                var st = new GUIStyle(sText) { fontSize = F(24), fontStyle = FontStyle.Bold };
                st.normal.textColor = Skins.H("2E5D24");
                GUI.Label(R(x, y + 6, w, 46), updMsg ?? "Downloading " + newVersion.versionName + "…  " + Mathf.RoundToInt(dlProgress * 100) + "%", st);
                return;
            }
            var b = new GUIStyle(sBtnSel) { fontSize = F(24) };
            if (Btn(R(x, y, w - 100, 84), (updMsg != null ? updMsg + "  ·  " : "") + "UPDATE TO " + newVersion.versionName + "  ↓", b)) StartUpdate();
            if (Btn(R(x + w - 88, y, 88, 84), "✕", new GUIStyle(sBtnSmall) { fontSize = F(26) })) updHidden = true;
        }

        void StartUpdate()
        {
            updMsg = null;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                var up = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                var act = up.GetStatic<AndroidJavaObject>("currentActivity");
                var dm = act.Call<AndroidJavaObject>("getSystemService", "download");
                var uri = new AndroidJavaClass("android.net.Uri").CallStatic<AndroidJavaObject>("parse", newVersion.apk);
                var rq = new AndroidJavaObject("android.app.DownloadManager$Request", uri);
                rq.Call<AndroidJavaObject>("setMimeType", "application/vnd.android.package-archive");
                rq.Call<AndroidJavaObject>("setDestinationInExternalFilesDir", act, "Download", "MeadowSnake-" + newVersion.versionCode + ".apk");
                dlId = dm.Call<long>("enqueue", rq);
                dlProgress = 0f;
                StartCoroutine(WatchDownload(act, dm));
                return;
            }
            catch (System.Exception e) { Debug.LogWarning("[Snake3D] update download: " + e.Message); }
#endif
            Application.OpenURL(newVersion.apk); // fallback: let the browser download it
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        IEnumerator WatchDownload(AndroidJavaObject act, AndroidJavaObject dm)
        {
            const int SUCCESSFUL = 8, FAILED = 16;
            while (true)
            {
                yield return new WaitForSecondsRealtime(0.5f);
                int status = 0; long done = 0, total = 0;
                try
                {
                    var q = new AndroidJavaObject("android.app.DownloadManager$Query");
                    q.Call<AndroidJavaObject>("setFilterById", new long[] { dlId });
                    var c = dm.Call<AndroidJavaObject>("query", q);
                    if (c != null && c.Call<bool>("moveToFirst"))
                    {
                        status = c.Call<int>("getInt", c.Call<int>("getColumnIndex", "status"));
                        done = c.Call<long>("getLong", c.Call<int>("getColumnIndex", "bytes_so_far"));
                        total = c.Call<long>("getLong", c.Call<int>("getColumnIndex", "total_size"));
                    }
                }
                catch (System.Exception e) { Debug.LogWarning("[Snake3D] download query: " + e.Message); }
                if (total > 0) dlProgress = Mathf.Clamp01((float)done / total);
                if (status == FAILED) { dlProgress = -1f; updMsg = "Download failed – tap to retry"; yield break; }
                if (status == SUCCESSFUL) break;
            }
            dlProgress = 1f;
            updMsg = "Opening the installer…";
            try
            {
                var file = dm.Call<AndroidJavaObject>("getUriForDownloadedFile", dlId);
                var intent = new AndroidJavaObject("android.content.Intent", "android.intent.action.VIEW");
                intent.Call<AndroidJavaObject>("setDataAndType", file, "application/vnd.android.package-archive");
                intent.Call<AndroidJavaObject>("addFlags", 0x10000000 | 0x00000001); // NEW_TASK | GRANT_READ_URI_PERMISSION
                act.Call("startActivity", intent);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[Snake3D] installer: " + e.Message);
                Application.OpenURL(newVersion.apk);
            }
            yield return new WaitForSecondsRealtime(2f);
            dlProgress = -1f;
            updMsg = "Not installed yet? Tap to try again";
        }
#endif
    }
}
