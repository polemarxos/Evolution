using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Evolution.Game
{
    /// <summary>Round ten: more for photo mode. Depth of field (focused on the person you follow, or at a distance you set),
    /// three more filters, photos at twice the screen size, and a gallery of the last photos taken.</summary>
    public partial class ObserverUI
    {
        int photoScale = 1; bool focusOnSelected = true;
        readonly Dictionary<string, Texture2D> galleryThumbs = new Dictionary<string, Texture2D>();
        string[] galleryFiles; float galleryAt = -99f;
        Vector2 galleryScroll;

        /// <summary>Keeps the focus on the person being followed while depth of field is on.</summary>
        void PhotoFocus()
        {
            if (!PostEffects.DepthOfField || !focusOnSelected || Game == null || Game.Selected == null || Game.Cam == null) return;
            var cam = Camera.main; if (cam == null) return;
            var p = Game.Selected;
            var at = WorldView.ToWorld(Sim.world, p.pos, 1.2f);
            PostEffects.FocusDistance = Mathf.Lerp(PostEffects.FocusDistance, Vector3.Distance(cam.transform.position, at), Mathf.Min(1f, Time.unscaledDeltaTime * 4f));
        }

        void PhotoExtras()
        {
            GUILayout.Space(6);
            GUILayout.BeginHorizontal();
            bool dof = GUILayout.Toggle(PostEffects.DepthOfField, Loc.T("Depth of field"), GUILayout.Width(170));
            if (dof != PostEffects.DepthOfField) PostEffects.DepthOfField = dof;
            if (dof) focusOnSelected = GUILayout.Toggle(focusOnSelected, Loc.T("Focus on the person followed"), GUILayout.Width(260));
            GUILayout.EndHorizontal();
            if (dof)
            {
                if (!focusOnSelected || Game.Selected == null) Slider("Focus distance", ref PostEffects.FocusDistance, 1f, 400f, $"{PostEffects.FocusDistance:0} m");
                Slider("Blur", ref PostEffects.DofStrength, 0.2f, 1f, $"{PostEffects.DofStrength * 100:0}%");
            }
            GUILayout.BeginHorizontal();
            GUILayout.Label(Loc.T("Photo size:"), bold, GUILayout.Width(110));
            if (GUILayout.Button(Loc.T("Screen size"), photoScale == 1 ? buttonOn : button, GUILayout.Width(Loc.W(Loc.T("Screen size"), button, 120)))) photoScale = 1;
            if (GUILayout.Button(Loc.T("Twice as big"), photoScale == 2 ? buttonOn : button, GUILayout.Width(Loc.W(Loc.T("Twice as big"), button, 120)))) photoScale = 2;
            GUILayout.EndHorizontal();
        }

        /// <summary>The last photos taken, as small pictures; click one to open it.</summary>
        void PhotoGallery()
        {
            GUILayout.Space(8);
            GUILayout.Label(Loc.T("Your photos"), header);
            if (galleryFiles == null || Time.unscaledTime - galleryAt > 3f)
            {
                galleryAt = Time.unscaledTime;
                try { galleryFiles = Directory.GetFiles(PhotoDir, "*.png").OrderByDescending(File.GetLastWriteTime).Take(12).ToArray(); }
                catch { galleryFiles = new string[0]; }
            }
            if (galleryFiles.Length == 0) { GUILayout.Label(Loc.T("No photos yet. Press F11 to take one."), small); return; }
            galleryScroll = GUILayout.BeginScrollView(galleryScroll, GUILayout.Height(110));
            GUILayout.BeginHorizontal();
            foreach (var f in galleryFiles)
            {
                var t = PhotoThumb(f);
                var r = GUILayoutUtility.GetRect(150, 86, GUILayout.Width(150), GUILayout.Height(86));
                if (t != null) GUI.DrawTexture(r, t, ScaleMode.ScaleAndCrop);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none)) Application.OpenURL("file:///" + f.Replace('\\', '/'));
            }
            GUILayout.EndHorizontal();
            GUILayout.EndScrollView();
        }

        Texture2D PhotoThumb(string f)
        {
            if (galleryThumbs.TryGetValue(f, out var t) && t != null) return t;
            try
            {
                var full = new Texture2D(2, 2);
                if (!full.LoadImage(File.ReadAllBytes(f))) { Destroy(full); return null; }
                int w = 240, h = Mathf.Max(1, full.height * 240 / Mathf.Max(1, full.width));
                var rt = RenderTexture.GetTemporary(w, h);
                Graphics.Blit(full, rt);
                var keep = RenderTexture.active; RenderTexture.active = rt;
                t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply();
                RenderTexture.active = keep; RenderTexture.ReleaseTemporary(rt); Destroy(full);
                if (galleryThumbs.Count > 40) galleryThumbs.Clear();
                galleryThumbs[f] = t;
                return t;
            }
            catch { return null; }
        }
    }
}
