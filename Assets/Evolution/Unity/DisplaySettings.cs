using UnityEngine;

namespace Evolution.Game
{
    /// <summary>Screen resolution (up to 4K and beyond), full screen or window, and interface size. Remembered between runs.</summary>
    public static class DisplaySettings
    {
        public static readonly Vector2Int[] Choices =
        {
            new Vector2Int(0, 0),               // native: whatever the monitor is (4K on a 4K screen)
            new Vector2Int(1280, 720), new Vector2Int(1600, 900), new Vector2Int(1920, 1080),
            new Vector2Int(2560, 1440), new Vector2Int(3200, 1800), new Vector2Int(3840, 2160)
        };
        public static readonly string[] Names = { "Native", "1280×720", "1600×900", "1920×1080 (HD)", "2560×1440 (QHD)", "3200×1800", "3840×2160 (4K)" };

        public static int Choice { get => Mathf.Clamp(PlayerPrefs.GetInt("evo_res", 0), 0, Choices.Length - 1); set => PlayerPrefs.SetInt("evo_res", value); }
        public static bool Fullscreen { get => PlayerPrefs.GetInt("evo_fullscreen", 1) == 1; set => PlayerPrefs.SetInt("evo_fullscreen", value ? 1 : 0); }
        /// <summary>Extra interface size on top of the automatic scaling with screen height (text stays readable on 4K).</summary>
        public static float UiSize { get => Mathf.Clamp(PlayerPrefs.GetFloat("evo_uisize", 1f), 0.6f, 1.8f); set => PlayerPrefs.SetFloat("evo_uisize", value); }

        public static void Apply()
        {
            if (Application.isEditor) return;
            var c = Choices[Choice];
            var native = Screen.currentResolution;
            int w = c.x > 0 ? c.x : native.width, h = c.y > 0 ? c.y : native.height;
            var mode = Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            if (!Fullscreen) { w = Mathf.Min(w, native.width); h = Mathf.Min(h, native.height - 60); }
            Screen.SetResolution(w, h, mode);
            PlayerPrefs.Save();
            ScaleDetail(h);
        }

        /// <summary>Sharper at high resolutions: bigger shadow maps and four cascades at 1440p and 4K, textures filtered
        /// at a steep angle (ground into the distance), and detail kept further out so nothing pops in close by.</summary>
        public static void ScaleDetail(int height)
        {
            bool big = height >= 1400, huge = height >= 2000;
            QualitySettings.shadowResolution = huge ? ShadowResolution.VeryHigh : big ? ShadowResolution.High : ShadowResolution.Medium;
            QualitySettings.shadowCascades = big ? 4 : 2;
            QualitySettings.shadowCascade4Split = new Vector3(0.04f, 0.12f, 0.35f);
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
            Texture.SetGlobalAnisotropicFilteringLimits(huge ? 16 : 8, 16);
            QualitySettings.lodBias = huge ? 2.2f : big ? 1.8f : 1.4f;
        }
    }
}
