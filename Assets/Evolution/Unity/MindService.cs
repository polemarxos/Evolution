using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Text;
using Evolution.Core;
using UnityEngine;
using UnityEngine.Networking;
using Debug = UnityEngine.Debug;

namespace Evolution.Game
{
    /// <summary>
    /// Optional AI-written inner thoughts. Downloads llama.cpp's small server program and a Qwen3 model sized
    /// to the graphics card, runs it locally in the background (no Ollama, no internet after download),
    /// and asks it for one short thought per person per evening.
    /// </summary>
    public class MindService : MonoBehaviour
    {
        public enum State { Off, NeedsDownload, Downloading, Starting, Ready, Error }

        // Pinned llama.cpp release (Vulkan build works on NVIDIA, AMD and Intel GPUs and falls back to the CPU).
        public const string LlamaTag = "b12380";
        public static string LlamaZipUrl => $"https://github.com/ggml-org/llama.cpp/releases/download/{LlamaTag}/llama-{LlamaTag}-bin-win-vulkan-x64.zip";
        const int Port = 18431;

        public State state = State.Off;
        public string status = "AI thoughts are off.";
        public float progress;
        public ModelChoice model;
        public bool enabledByUser;
        public int thoughtsWritten;

        Process server;
        readonly Queue<(int personId, string prompt)> queue = new Queue<(int, string)>();
        bool busy;

        string root;
        /// <summary>The AI lives in an "AI" folder next to Evolution.exe (falls back to the user data folder if that is not writable).</summary>
        public string Root => root ??= ChooseRoot();

        static string ChooseRoot()
        {
            string gameFolder = Directory.GetParent(Application.dataPath).FullName;   // folder with Evolution.exe (project folder in the editor)
            string local = Path.Combine(gameFolder, "AI");
            string old = Path.Combine(Application.persistentDataPath, "AI");
            try
            {
                Directory.CreateDirectory(local);
                string probe = Path.Combine(local, ".write-test");
                File.WriteAllText(probe, "ok");
                File.Delete(probe);
            }
            catch (Exception)
            {
                Debug.LogWarning("[Evolution AI] Game folder is read-only; using " + old);
                return old;
            }
            // Move a model downloaded by an older version into the game folder.
            try
            {
                if (Directory.Exists(old))
                {
                    foreach (var f in Directory.GetFiles(old))
                    {
                        string dst = Path.Combine(local, Path.GetFileName(f));
                        if (!File.Exists(dst)) File.Move(f, dst);
                    }
                    foreach (var d in Directory.GetDirectories(old))
                    {
                        string dst = Path.Combine(local, Path.GetFileName(d));
                        if (!Directory.Exists(dst)) Directory.Move(d, dst);
                    }
                }
            }
            catch (Exception e) { Debug.LogWarning("[Evolution AI] Could not move the old AI files: " + e.Message); }
            return local;
        }
        string ServerDir => Path.Combine(Root, "llama-" + LlamaTag);
        string ServerExe => Path.Combine(ServerDir, "llama-server.exe");
        string ModelPath => Path.Combine(Root, model.fileName);

        public bool Installed => File.Exists(ServerExe) && model != null && File.Exists(ModelPath);
        public long DownloadBytes => (model?.approxBytes ?? 0) + (File.Exists(ServerExe) ? 0 : 60_000_000);

        void Awake()
        {
            int vram = SystemInfo.graphicsMemorySize;
            string gpu = SystemInfo.graphicsDeviceName ?? "";
            bool dedicated = vram >= 3000 && !gpu.Contains("Intel(R) UHD") && !gpu.Contains("Intel(R) HD") && !gpu.Contains("Iris");
            model = MindWriter.ChooseModel(vram, dedicated);
            enabledByUser = PlayerPrefs.GetInt("evo_ai", 0) == 1;
            state = Installed ? State.Off : State.NeedsDownload;
            status = Installed ? "AI model is installed." : $"AI model not downloaded ({model.label}).";
            if (enabledByUser && Installed) StartCoroutine(StartServer());
        }

        public bool Supported => Application.platform == RuntimePlatform.WindowsPlayer || Application.platform == RuntimePlatform.WindowsEditor;

        /// <summary>Turns AI thoughts on: downloads what is missing, then starts the local server.</summary>
        public void Enable()
        {
            if (!Supported) { state = State.Error; status = "AI thoughts currently need Windows."; return; }
            enabledByUser = true;
            PlayerPrefs.SetInt("evo_ai", 1);
            if (state == State.Downloading || state == State.Starting || state == State.Ready) return;
            StartCoroutine(Installed ? StartServer() : DownloadThenStart());
        }

        public void Disable()
        {
            enabledByUser = false;
            PlayerPrefs.SetInt("evo_ai", 0);
            Shutdown();
            state = Installed ? State.Off : State.NeedsDownload;
            status = "AI thoughts are off.";
        }

        IEnumerator DownloadThenStart()
        {
            state = State.Downloading;
            Directory.CreateDirectory(Root);
            if (!File.Exists(ServerExe))
            {
                string zip = Path.Combine(Root, "llama.zip");
                yield return Download(LlamaZipUrl, zip, "Downloading the AI engine");
                if (state == State.Error) yield break;
                status = "Unpacking the AI engine...";
                yield return null;
                try { Unzip(zip, ServerDir); File.Delete(zip); }
                catch (Exception e) { Fail("Could not unpack the AI engine: " + e.Message); yield break; }
                if (!File.Exists(ServerExe))
                {
                    // Some releases put files in a sub-folder.
                    foreach (var f in Directory.GetFiles(ServerDir, "llama-server.exe", SearchOption.AllDirectories))
                    {
                        string dir = Path.GetDirectoryName(f);
                        foreach (var x in Directory.GetFiles(dir)) File.Move(x, Path.Combine(ServerDir, Path.GetFileName(x)));
                        break;
                    }
                }
                if (!File.Exists(ServerExe)) { Fail("The AI engine download did not contain llama-server.exe."); yield break; }
            }
            if (!File.Exists(ModelPath))
            {
                yield return Download(model.url, ModelPath + ".part", $"Downloading {model.label}");
                if (state == State.Error) yield break;
                File.Move(ModelPath + ".part", ModelPath);
            }
            yield return StartServer();
        }

        IEnumerator Download(string url, string path, string what)
        {
            using (var req = new UnityWebRequest(url, UnityWebRequest.kHttpVerbGET))
            {
                req.downloadHandler = new DownloadHandlerFile(path) { removeFileOnAbort = true };
                req.timeout = 0;
                var op = req.SendWebRequest();
                while (!op.isDone)
                {
                    progress = req.downloadProgress;
                    ulong mb = req.downloadedBytes / 1_000_000;
                    status = $"{what}... {progress * 100f:0}% ({mb} MB)";
                    yield return null;
                }
                if (req.result != UnityWebRequest.Result.Success) Fail($"Download failed: {req.error}");
            }
        }

        static void Unzip(string zipPath, string dest)
        {
            Directory.CreateDirectory(dest);
            using (var fs = File.OpenRead(zipPath))
            using (var zip = new ZipArchive(fs, ZipArchiveMode.Read))
            {
                foreach (var entry in zip.Entries)
                {
                    string target = Path.GetFullPath(Path.Combine(dest, entry.FullName));
                    if (!target.StartsWith(Path.GetFullPath(dest), StringComparison.OrdinalIgnoreCase)) continue;   // no path tricks
                    if (string.IsNullOrEmpty(entry.Name)) { Directory.CreateDirectory(target); continue; }
                    Directory.CreateDirectory(Path.GetDirectoryName(target));
                    using (var src = entry.Open())
                    using (var dst = File.Create(target)) src.CopyTo(dst);
                }
            }
        }

        IEnumerator StartServer()
        {
            state = State.Starting;
            status = "Starting the AI...";
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = ServerExe,
                    Arguments = $"-m \"{ModelPath}\" --port {Port} --host 127.0.0.1 -ngl {model.gpuLayers} -c 2048 --parallel 1",
                    WorkingDirectory = ServerDir,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = false,
                    RedirectStandardError = false
                };
                server = Process.Start(psi);
            }
            catch (Exception e) { Fail("Could not start the AI: " + e.Message); yield break; }

            float waited = 0;
            while (waited < 180f)
            {
                using (var req = UnityWebRequest.Get($"http://127.0.0.1:{Port}/health"))
                {
                    yield return req.SendWebRequest();
                    if (req.result == UnityWebRequest.Result.Success) { state = State.Ready; status = $"AI thoughts on ({model.label})."; yield break; }
                }
                if (server == null || server.HasExited) { Fail("The AI stopped while loading. Your graphics card may not have enough memory."); yield break; }
                yield return new WaitForSecondsRealtime(1f);
                waited += 1f;
                status = $"Loading the AI model... {waited:0}s";
            }
            Fail("The AI took too long to start.");
        }

        void Fail(string msg)
        {
            state = State.Error;
            status = msg;
            Debug.LogWarning("[Evolution AI] " + msg);
        }

        public void Shutdown()
        {
            try { if (server != null && !server.HasExited) server.Kill(); } catch { }
            server = null;
            queue.Clear();
            busy = false;
        }

        void OnDestroy() => Shutdown();

        // ------------------------------------------------------------ thoughts

        public void OnPersonDayEnded(Simulation sim, Person p)
        {
            if (state != State.Ready) return;
            var game = EvolutionGame.Instance;
            // At high speed there is no time to think for everyone; favour the person being watched.
            bool watched = game.Selected == p;
            if (!watched && (game.speedIndex >= 6 || queue.Count >= 4)) return;
            if (!watched && game.speedIndex == 5 && UnityEngine.Random.value > 0.25f) return;
            queue.Enqueue((p.id, MindWriter.BuildPrompt(sim, p)));
        }

        int narrated = -1;
        public int yearsNarrated;

        void Update()
        {
            if (state != State.Ready || busy) return;
            var sim0 = EvolutionGame.Instance != null ? EvolutionGame.Instance.Sim : null;
            // A new year has ended: the narrator writes it up first, ahead of the thoughts.
            if (sim0 != null)
            {
                if (narrated < 0 || narrated > sim0.yearSummaries.Count) narrated = sim0.yearSummaries.Count;      // start with the next one
                if (sim0.yearSummaries.Count > narrated)
                {
                    int idx = sim0.yearSummaries.Count - 1; narrated = sim0.yearSummaries.Count;
                    StartCoroutine(Narrate(idx, sim0.world.Year - 1, sim0.NarrationFacts(sim0.world.Year - 1)));
                    return;
                }
            }
            if (queue.Count == 0) return;
            var job = queue.Dequeue();
            StartCoroutine(Ask(job.personId, job.prompt));
        }

        const string NarratorPrompt = "You are the narrator of a documentary about the people of an island, from the first humans in a cave to whatever age they have reached. " +
            "Write one short paragraph (3 to 5 sentences, under 90 words) about the year described, in a calm, warm, vivid documentary voice, " +
            "like a film narrator. Only use the facts given; do not invent events, names or numbers. No title, no lists.";

        IEnumerator Narrate(int index, int year, string facts)
        {
            busy = true;
            var body = new ChatRequest { max_tokens = 220, temperature = 0.7f, messages = new[] { new Msg { role = "system", content = NarratorPrompt + (Loc.Greek ? " Write it in natural modern Greek (Ελληνικά)." : "") }, new Msg { role = "user", content = facts } } };
            byte[] json = Encoding.UTF8.GetBytes(JsonUtility.ToJson(body));
            using (var req = new UnityWebRequest($"http://127.0.0.1:{Port}/v1/chat/completions", "POST"))
            {
                req.uploadHandler = new UploadHandlerRaw(json);
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "application/json");
                req.timeout = 120;
                yield return req.SendWebRequest();
                busy = false;
                if (req.result != UnityWebRequest.Result.Success) yield break;
                ChatResponse resp = null;
                try { resp = JsonUtility.FromJson<ChatResponse>(req.downloadHandler.text); } catch { }
                string text = resp?.choices != null && resp.choices.Length > 0 ? resp.choices[0].message?.content : null;
                if (string.IsNullOrWhiteSpace(text)) yield break;
                text = System.Text.RegularExpressions.Regex.Replace(text, "<think>[\\s\\S]*?</think>", "").Trim();
                if (text.Length < 20) yield break;
                var sim = EvolutionGame.Instance.Sim;
                if (sim != null && index < sim.yearSummaries.Count)
                {
                    sim.yearSummaries[index] = (Loc.Greek ? $"Έτος {year}. " : $"Year {year}. ") + text;
                    yearsNarrated++;
                }
            }
        }

        [Serializable] class Msg { public string role; public string content; }
        [Serializable] class ChatRequest { public Msg[] messages; public float temperature = 0.8f; public int max_tokens = 90; public bool stream = false; }
        [Serializable] class Choice { public Msg message; }
        [Serializable] class ChatResponse { public Choice[] choices; }

        IEnumerator Ask(int personId, string prompt)
        {
            busy = true;
            var asker = EvolutionGame.Instance.Sim?.Get(personId);
            var askEra = asker != null ? EvolutionGame.Instance.Sim.TribeOf(asker).era : Era.OldStoneAge;
            var body = new ChatRequest { messages = new[] { new Msg { role = "system", content = MindWriter.SystemPromptFor(askEra) + (Loc.Greek ? " Write the thought in simple modern Greek (Ελληνικά)." : "") }, new Msg { role = "user", content = prompt } } };
            byte[] json = Encoding.UTF8.GetBytes(JsonUtility.ToJson(body));
            using (var req = new UnityWebRequest($"http://127.0.0.1:{Port}/v1/chat/completions", "POST"))
            {
                req.uploadHandler = new UploadHandlerRaw(json);
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "application/json");
                req.timeout = 60;
                yield return req.SendWebRequest();
                busy = false;
                if (req.result != UnityWebRequest.Result.Success) { if (server == null || server.HasExited) Fail("The AI stopped."); yield break; }
                ChatResponse resp = null;
                try { resp = JsonUtility.FromJson<ChatResponse>(req.downloadHandler.text); } catch { }
                string text = MindWriter.Clean(resp?.choices != null && resp.choices.Length > 0 ? resp.choices[0].message?.content : null);
                var sim = EvolutionGame.Instance.Sim;
                var p = sim?.Get(personId);
                if (text != null && p != null && p.alive)
                {
                    sim.AddAIThought(p, text);
                    thoughtsWritten++;
                }
            }
        }
    }
}
