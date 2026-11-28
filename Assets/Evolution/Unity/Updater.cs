using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using UnityEngine.Networking;

namespace Evolution.Game
{
    /// <summary>
    /// Automatic updates (Windows build). At start it asks GitHub for the latest release; if it is newer than this copy,
    /// it downloads it in the background. The new version is installed when the game closes (Exit button, or the
    /// "Restart now" button), then the game starts again and continues from the autosave. Saves are never touched.
    /// </summary>
    public class Updater : MonoBehaviour
    {
        public static Updater Instance { get; private set; }
        const string Repo = "polemarxos/Evolution";

        public enum State { Idle, Checking, UpToDate, Available, Downloading, Ready, Failed, Disabled }
        public State state = State.Idle;
        public string status = "";
        public string latestVersion;
        public float progress;
        string newFolder;
        Asset pendingZip;
        bool popup, restartWhenReady, later;            // extracted new version (folder containing Evolution.exe)
        bool installing;

        /// <summary>Reversible scrambling so the build's access token is not stored as plain text (not real security).</summary>
        public static byte[] Scramble(byte[] data)
        {
            var key = System.Text.Encoding.UTF8.GetBytes("evolution-two-couples-cave");
            var o = new byte[data.Length];
            for (int i = 0; i < data.Length; i++) o[i] = (byte)(data[i] ^ key[i % key.Length] ^ (byte)(i * 31 + 7));
            return o;
        }

        static string builtIn;
        static string BuiltInToken
        {
            get
            {
                if (builtIn != null) return builtIn;
                var ta = Resources.Load<TextAsset>("u");
                builtIn = ta != null ? System.Text.Encoding.UTF8.GetString(Scramble(ta.bytes)) : "";
                return builtIn;
            }
        }

        /// <summary>GitHub token for the private repository: the one built into the game, unless one is entered in Settings.</summary>
        public static string UserToken => PlayerPrefs.GetString("evo_update_token", "");
        public static string Token
        {
            get { string t = PlayerPrefs.GetString("evo_update_token", ""); return string.IsNullOrEmpty(t) ? BuiltInToken : t; }
            set { PlayerPrefs.SetString("evo_update_token", value ?? ""); PlayerPrefs.Save(); }
        }
        public static bool AutoUpdate
        {
            get => PlayerPrefs.GetInt("evo_autoupdate", 1) == 1;
            set { PlayerPrefs.SetInt("evo_autoupdate", value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static Updater Ensure(GameObject host) { if (Instance == null) Instance = host.AddComponent<Updater>(); return Instance; }

        void Start()
        {
            bool ci = Array.IndexOf(Environment.GetCommandLineArgs(), "-evoshots") >= 0;
            if (Application.isEditor || ci || Application.platform != RuntimePlatform.WindowsPlayer) { state = State.Disabled; status = "Updates work in the Windows version."; return; }
            if (AutoUpdate) StartCoroutine(Check());
        }

        public void CheckNow() { if (state != State.Checking && state != State.Downloading && state != State.Disabled) StartCoroutine(Check()); }

        static int Build(string v)
        {
            // "v0.1.23" or "0.1.23" -> 23 (the release number); anything unreadable counts as 0.
            if (string.IsNullOrEmpty(v)) return 0;
            var parts = v.TrimStart('v', 'V').Split('.');
            return parts.Length >= 3 && int.TryParse(parts[2], out int n) ? n : 0;
        }

        UnityWebRequest Get(string url, bool binary)
        {
            var r = UnityWebRequest.Get(url);
            r.SetRequestHeader("User-Agent", "Evolution-Game");
            r.SetRequestHeader("Accept", binary ? "application/octet-stream" : "application/vnd.github+json");
            if (!string.IsNullOrEmpty(Token)) r.SetRequestHeader("Authorization", "Bearer " + Token.Trim());
            return r;
        }

        [Serializable] class Asset { public string name; public string url; public string browser_download_url; public long size; }
        [Serializable] class Release { public string tag_name; public Asset[] assets; }

        IEnumerator Check()
        {
            state = State.Checking; status = "Checking for updates...";
            Release rel;
            using (var req = Get($"https://api.github.com/repos/{Repo}/releases/latest", false))
            {
                yield return req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success)
                {
                    state = State.Failed;
                    status = req.responseCode == 404 || req.responseCode == 401
                        ? "Cannot see the releases (the game's repository is private). Add an access token in Settings to get updates."
                        : "Could not check for updates: " + req.error;
                    yield break;
                }
                rel = JsonUtility.FromJson<Release>(req.downloadHandler.text);
            }
            latestVersion = rel.tag_name;
            int mine = Build(Application.version), theirs = Build(rel.tag_name);
            if (theirs <= mine) { state = State.UpToDate; status = $"Up to date (version {Application.version})."; yield break; }
            Asset zip = null;
            if (rel.assets != null) foreach (var a in rel.assets) if (a.name.EndsWith(".zip")) zip = a;
            if (zip == null) { state = State.Failed; status = "The new release has no download yet."; yield break; }
            // A new version: the popup takes over the screen, downloads it and restarts the game by itself.
            pendingZip = zip;
            state = State.Available; status = $"Version {rel.tag_name} is available (you have {Application.version}).";
            popup = true;
            StartDownload(true);
        }

        /// <summary>True while the update popup covers the game: nothing else can be clicked, the world is paused.</summary>
        public static bool Blocking => Instance != null && Instance.popup && (Instance.state == State.Available || Instance.state == State.Downloading || Instance.state == State.Ready);

        public void StartDownload(bool restart) { if (pendingZip != null && state == State.Available) { restartWhenReady = restart; popup = restart; StartCoroutine(Download(pendingZip, latestVersion)); } }

        IEnumerator Download(Asset zip, string tag)
        {
            var rel = new Release { tag_name = tag };
            state = State.Downloading; status = $"Downloading version {rel.tag_name}...";
            string tmp = Path.Combine(Application.temporaryCachePath, "update");
            try { if (Directory.Exists(tmp)) Directory.Delete(tmp, true); Directory.CreateDirectory(tmp); } catch { }
            string zipPath = Path.Combine(tmp, "Evolution.zip");
            string url = string.IsNullOrEmpty(Token) ? zip.browser_download_url : zip.url;
            bool authed = !string.IsNullOrEmpty(Token);
            if (authed)
            {
                // GitHub answers with a redirect to a signed storage link, which refuses a second login header:
                // read the link without following it, then download from it without the token.
                using (var head = Get(url, true))
                {
                    head.redirectLimit = 0;
                    yield return head.SendWebRequest();
                    string loc = head.GetResponseHeader("Location");
                    if (!string.IsNullOrEmpty(loc)) { url = loc; authed = false; }
                }
            }
            using (var req = authed ? Get(url, true) : UnityWebRequest.Get(url))
            {
                req.downloadHandler = new DownloadHandlerFile(zipPath) { removeFileOnAbort = true };
                var op = req.SendWebRequest();
                while (!op.isDone) { progress = req.downloadProgress; status = $"Downloading version {rel.tag_name}... {progress * 100:0}%"; yield return null; }
                if (req.result != UnityWebRequest.Result.Success) { state = State.Failed; status = "Update download failed: " + req.error; yield break; }
            }
            status = "Unpacking the update...";
            yield return null;
            try
            {
                string dir = Path.Combine(tmp, "new");
                ZipFile.ExtractToDirectory(zipPath, dir);
                string exe = Directory.GetFiles(dir, "Evolution.exe", SearchOption.AllDirectories)[0];
                newFolder = Path.GetDirectoryName(exe);
                state = State.Ready;
                status = $"Version {rel.tag_name} is ready. It installs when you exit, or restart now.";
            }
            catch (Exception e) { state = State.Failed; status = "Could not unpack the update: " + e.Message; }
            if (state == State.Ready && restartWhenReady) restartAt = Time.unscaledTime + 2f;
        }

        /// <summary>Copies the new version over this one after the game has closed, then starts it again.</summary>
        public bool InstallOnExit(bool restart)
        {
            if (state != State.Ready || newFolder == null || installing) return false;
            try
            {
                string gameDir = Directory.GetParent(Application.dataPath).FullName;
                int pid = Process.GetCurrentProcess().Id;
                string bat = Path.Combine(Application.temporaryCachePath, "update", "install.bat");
                File.WriteAllText(bat,
                    "@echo off\r\n" +
                    ":wait\r\n" +
                    $"tasklist /FI \"PID eq {pid}\" | find \"{pid}\" >nul && (timeout /t 1 /nobreak >nul & goto wait)\r\n" +
                    $"robocopy \"{newFolder}\" \"{gameDir}\" /E /R:5 /W:1 /NFL /NDL /NJH /NJS /NP >nul\r\n" +
                    (restart ? $"start \"\" \"{Path.Combine(gameDir, "Evolution.exe")}\" -continue\r\n" : ""));
                var psi = new ProcessStartInfo("cmd.exe", $"/c \"{bat}\"") { CreateNoWindow = true, UseShellExecute = false, WindowStyle = ProcessWindowStyle.Hidden };
                Process.Start(psi);
                installing = true;
                return true;
            }
            catch (Exception e) { status = "Could not install the update: " + e.Message; state = State.Failed; return false; }
        }

        float restartAt = -1f;

        void Update()
        {
            if (state == State.Failed && popup) { popup = false; }       // a failed update never locks the game
            if (restartAt > 0f && Time.unscaledTime >= restartAt) { restartAt = -1f; EvolutionGame.Instance?.ExitGame(true); }
        }

        void OnGUI()
        {
            GUI.depth = -1000;     // drawn last, receives clicks first
            var g = EvolutionGame.Instance;
            float sc = Mathf.Max(0.75f, Screen.height / 1080f) * DisplaySettings.UiSize;
            var m = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(sc, sc, 1));
            float W = Screen.width / sc, H = Screen.height / sc;
            if (Blocking)
            {
                GUI.color = new Color(0, 0, 0, 0.72f); GUI.DrawTexture(new Rect(0, 0, W, H), Texture2D.whiteTexture); GUI.color = Color.white;
                var r = new Rect(W / 2 - 280, H / 2 - 100, 560, 200);
                GUI.Box(r, GUIContent.none); GUI.Box(r, GUIContent.none); GUI.Box(r, GUIContent.none);
                var big = new GUIStyle(GUI.skin.label) { fontSize = 24, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                var txt = new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.MiddleCenter, wordWrap = true };
                GUI.Label(new Rect(r.x, r.y + 16, r.width, 32), Loc.T("Updating Evolution"), big);
                string line = state == State.Ready ? Loc.T("Download complete. The game is saved and restarts now...")
                            : Loc.T("A new version is being downloaded.") + $" ({latestVersion})";
                GUI.Label(new Rect(r.x + 20, r.y + 58, r.width - 40, 46), Loc.T(line), txt);
                var bar = new Rect(r.x + 40, r.y + 120, r.width - 80, 26);
                GUI.Box(bar, GUIContent.none);
                float pr = state == State.Ready ? 1f : progress;
                GUI.color = new Color(1f, 0.75f, 0.3f);
                GUI.DrawTexture(new Rect(bar.x + 2, bar.y + 2, (bar.width - 4) * pr, bar.height - 4), Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(r.x, r.y + 152, r.width, 30), Loc.T($"{pr * 100:0}%"), txt);
                if (state == State.Ready && restartAt < 0f) restartAt = Time.unscaledTime + 2f;
                // swallow every click, key and scroll so nothing behind the popup reacts
                var e = Event.current;
                if (e.type == EventType.MouseDown || e.type == EventType.MouseUp || e.type == EventType.MouseDrag || e.type == EventType.KeyDown || e.type == EventType.KeyUp || e.type == EventType.ScrollWheel)
                    e.Use();
            }
            GUI.matrix = m;
        }
    }
}
