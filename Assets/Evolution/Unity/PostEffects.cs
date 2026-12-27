using UnityEngine;

namespace Evolution.Game
{
    /// <summary>
    /// The camera's finishing touches (built-in render pipeline, no packages needed):
    /// HDR, height fog and morning mist, light shafts, bloom, ACES film curve, colour grading, vignette and grain.
    /// WorldView feeds it the sun, sky and weather every frame.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class PostEffects : MonoBehaviour
    {
        public static PostEffects Instance { get; private set; }

        public bool on = true;
        /// <summary>0 none, 1 black and white, 2 sepia, 3 faded film, 4 vivid.</summary>
        public static int Filter;
        public static readonly string[] FilterNames = { "None", "Black and white", "Sepia", "Faded film", "Vivid", "Golden hour", "Blue night", "Polaroid" };
        /// <summary>Photo mode depth of field (round ten): on, the distance in focus (m) and how soft the rest goes.</summary>
        public static bool DepthOfField; public static float FocusDistance = 20f, DofStrength = 0.8f;
        public float bloom = 0.5f, exposure = 1.55f, contrast = 1.1f, saturation = 1.03f, warmth = 0f;
        public bool ambientOcclusion = true;
        public float aoRadius = 0.8f, aoStrength = 0.6f;
        public float vignette = 0.55f, grain = 0.01f, shafts = 0.9f;
        public float haze;
        public float fogBanks; public Vector2 fogDrift;
        public float fogDensity = 0.00018f, fogFalloff = 0.012f, fogBase = 0f, fogScatter = 0.6f;
        public Color fogColor = new Color(0.7f, 0.78f, 0.85f), sunColor = Color.white;
        public Vector3 sunDir = Vector3.up;

        Camera cam;
        Material mat;
        readonly RenderTexture[] down = new RenderTexture[8];
        readonly RenderTexture[] up = new RenderTexture[8];
        readonly Vector3[] corners = new Vector3[4];

        void OnEnable()
        {
            Instance = this;
            cam = GetComponent<Camera>();
            cam.allowHDR = true;
            cam.depthTextureMode |= DepthTextureMode.Depth;
            var sh = Shader.Find("Hidden/Evolution/Post");
            if (sh != null && sh.isSupported) mat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
        }

        void OnDisable() { if (mat != null) Destroy(mat); }

        void OnRenderImage(RenderTexture src, RenderTexture dst)
        {
            if (!on || mat == null) { Graphics.Blit(src, dst); return; }
            var fmt = src.format == RenderTextureFormat.ARGBHalf || src.format == RenderTextureFormat.DefaultHDR ? RenderTextureFormat.DefaultHDR : RenderTextureFormat.Default;

            // View rays to the four screen corners, one unit deep, in world space.
            cam.CalculateFrustumCorners(new Rect(0, 0, 1, 1), 1f, Camera.MonoOrStereoscopicEye.Mono, corners);
            for (int i = 0; i < 4; i++) corners[i] = cam.transform.TransformVector(corners[i]);
            mat.SetVector("_CornerBL", corners[0]); mat.SetVector("_CornerTL", corners[1]);
            mat.SetVector("_CornerTR", corners[2]); mat.SetVector("_CornerBR", corners[3]);
            mat.SetVector("_CamPos", cam.transform.position);
            mat.SetVector("_SunDir", sunDir.normalized);
            mat.SetColor("_SunColor", sunColor);
            mat.SetColor("_FogColor", fogColor);
            // in space there is no air between the camera and the planet: no fog, no haze, no light shafts
            bool space = SpaceView.Active;
            mat.SetVector("_FogParams", new Vector4(space ? 0f : fogDensity, fogFalloff, fogBase, fogScatter));
            mat.SetFloat("_Haze", space ? 0f : haze);
            mat.SetVector("_FogBanks", new Vector4(space ? 0f : fogBanks, fogDrift.x, fogDrift.y, 0f));
            // photo filters (Photo window): toned prints, faded film, vivid colour
            float con = contrast, sat = saturation, vig = vignette, grn = grain; Vector4 tone = new Vector4(1, 1, 1, 0);
            switch (Filter)
            {
                case 1: tone = new Vector4(1f, 1f, 1f, 1f); con *= 1.08f; grn = Mathf.Max(grn, 0.03f); break;                          // black and white
                case 2: tone = new Vector4(1.12f, 0.98f, 0.78f, 1f); vig = Mathf.Max(vig, 0.9f); grn = Mathf.Max(grn, 0.04f); break;   // sepia
                case 3: sat *= 0.7f; con *= 0.86f; tone = new Vector4(1.08f, 1f, 0.86f, 0.25f); grn = Mathf.Max(grn, 0.06f); vig = Mathf.Max(vig, 0.8f); break;   // faded film
                case 4: sat *= 1.3f; con *= 1.12f; break;                                                                             // vivid
                case 5: tone = new Vector4(1.15f, 0.97f, 0.78f, 0.35f); sat *= 1.1f; vig = Mathf.Max(vig, 0.7f); break;               // golden hour
                case 6: tone = new Vector4(0.78f, 0.9f, 1.18f, 0.4f); con *= 1.05f; break;                                           // blue night
                case 7: tone = new Vector4(1.06f, 1.02f, 0.9f, 0.3f); sat *= 0.82f; con *= 0.9f; vig = Mathf.Max(vig, 1.1f); grn = Mathf.Max(grn, 0.035f); break;   // polaroid
            }
            mat.SetVector("_Tone", tone);
            mat.SetVector("_Grade", new Vector4(exposure, con, sat, warmth));
            mat.SetVector("_Extras", new Vector4(bloom, vig, grn, space ? 0f : shafts));
            mat.SetVector("_Threshold", new Vector4(1.2f, 0.5f, 4f, 0));      // clamp 4: a single glinting pixel at 30x swelled into a white blob

            // Bloom: bright parts, blurred through a pyramid of smaller images and added back.
            int w = src.width / 2, h = src.height / 2, levels = 0;
            down[0] = RenderTexture.GetTemporary(w, h, 0, fmt);
            Graphics.Blit(src, down[0], mat, 0);
            for (int i = 1; i < down.Length; i++)
            {
                w /= 2; h /= 2;
                if (w < 8 || h < 8) break;
                down[i] = RenderTexture.GetTemporary(w, h, 0, fmt);
                Graphics.Blit(down[i - 1], down[i], mat, 1);
                levels = i;
            }
            RenderTexture last = down[levels];
            mat.SetFloat("_SampleScale", 1f);
            for (int i = levels - 1; i >= 0; i--)
            {
                up[i] = RenderTexture.GetTemporary(down[i].width, down[i].height, 0, fmt);
                mat.SetTexture("_BaseTex", down[i]);
                Graphics.Blit(last, up[i], mat, 2);
                last = up[i];
            }
            mat.SetTexture("_Bloom", last);

            // Light shafts: bright sky around the sun, smeared outward from it.
            RenderTexture shaftA = null, shaftB = null;
            Vector3 sp = cam.WorldToViewportPoint(cam.transform.position + sunDir.normalized * 1000f);
            float visible = sp.z > 0 ? Mathf.Clamp01(1.4f - Mathf.Max(Mathf.Abs(sp.x - 0.5f), Mathf.Abs(sp.y - 0.5f)) * 1.4f) : 0f;
            visible *= Mathf.Clamp01(sunDir.y * 6f);
            if (shafts > 0.01f && visible > 0.01f)
            {
                mat.SetVector("_SunScreen", new Vector4(sp.x, sp.y, visible, 0));
                shaftA = RenderTexture.GetTemporary(src.width / 4, src.height / 4, 0, RenderTextureFormat.Default);
                shaftB = RenderTexture.GetTemporary(src.width / 4, src.height / 4, 0, RenderTextureFormat.Default);
                Graphics.Blit(src, shaftA, mat, 4);
                mat.SetFloat("_SampleScale", 1f); Graphics.Blit(shaftA, shaftB, mat, 5);
                mat.SetFloat("_SampleScale", 0.5f); Graphics.Blit(shaftB, shaftA, mat, 5);
                mat.SetFloat("_SampleScale", 0.25f); Graphics.Blit(shaftA, shaftB, mat, 5);
                mat.SetTexture("_Shafts", shaftB);
            }
            else mat.SetTexture("_Shafts", Texture2D.blackTexture);

            // Ambient occlusion at half resolution, then a depth-aware blur.
            RenderTexture aoA = null, aoB = null;
            bool ao = ambientOcclusion && SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RGHalf);
            if (ao)
            {
                int aw = Mathf.Max(8, src.width / 2), ah = Mathf.Max(8, src.height / 2);
                aoA = RenderTexture.GetTemporary(aw, ah, 0, RenderTextureFormat.RGHalf);
                aoB = RenderTexture.GetTemporary(aw, ah, 0, RenderTextureFormat.RGHalf);
                aoA.filterMode = FilterMode.Point; aoB.filterMode = FilterMode.Bilinear;
                float proj = 0.5f / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
                mat.SetVector("_AOParams", new Vector4(aoRadius, proj, aoStrength, 1));
                mat.SetVector("_AOTexel", new Vector4(1f / aw, 1f / ah, 0, 0));
                Graphics.Blit(src, aoA, mat, 6);
                Graphics.Blit(aoA, aoB, mat, 7);
                mat.SetTexture("_AO", aoB);
            }
            else
            {
                mat.SetVector("_AOParams", Vector4.zero);
                mat.SetTexture("_AO", Texture2D.whiteTexture);
            }

            // depth of field (photo mode): a soft copy of the frame, blended in by distance from the focus
            RenderTexture dofA = null, dofB = null;
            if (DepthOfField)
            {
                dofA = RenderTexture.GetTemporary(src.width / 2, src.height / 2, 0, fmt);
                dofB = RenderTexture.GetTemporary(src.width / 4, src.height / 4, 0, fmt);
                mat.SetFloat("_SampleScale", 1f);
                Graphics.Blit(src, dofA, mat, 1); Graphics.Blit(dofA, dofB, mat, 1);
                mat.SetTexture("_DofTex", dofB);
                mat.SetVector("_DoF", new Vector4(DofStrength, Mathf.Max(0.5f, FocusDistance), Mathf.Max(2f, FocusDistance * 0.35f), 1));
            }
            else mat.SetVector("_DoF", Vector4.zero);
            Graphics.Blit(src, dst, mat, 3);
            if (dofA != null) RenderTexture.ReleaseTemporary(dofA);
            if (dofB != null) RenderTexture.ReleaseTemporary(dofB);
            if (aoA != null) RenderTexture.ReleaseTemporary(aoA);
            if (aoB != null) RenderTexture.ReleaseTemporary(aoB);

            for (int i = 0; i < down.Length; i++)
            {
                if (down[i] != null) { RenderTexture.ReleaseTemporary(down[i]); down[i] = null; }
                if (up[i] != null) { RenderTexture.ReleaseTemporary(up[i]); up[i] = null; }
            }
            if (shaftA != null) RenderTexture.ReleaseTemporary(shaftA);
            if (shaftB != null) RenderTexture.ReleaseTemporary(shaftB);
        }
    }
}
