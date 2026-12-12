using System.Collections.Generic;
using UnityEngine;

namespace Snake3D
{
    /// <summary>Wardrobe icons: each hat and pair of glasses rendered once on a snake head into a small texture.</summary>
    public partial class GameManager
    {
        readonly Dictionary<string, RenderTexture> icons = new Dictionary<string, RenderTexture>();
        bool iconsBuilt;
        const int IconLayer = 30;

        static void SetLayer(GameObject g, int layer)
        {
            g.layer = layer;
            foreach (Transform c in g.transform) SetLayer(c.gameObject, layer);
        }

        void BuildIcons()
        {
            if (iconsBuilt || Snake.sharedHead == null) return;
            iconsBuilt = true;
            bool fog = RenderSettings.fog;
            RenderSettings.fog = false;

            var stage = new GameObject("IconStage");
            stage.transform.position = new Vector3(0, -600, 0);
            var headGo = world.MakeObj("Head", Snake.sharedHead, stage.transform, false);
            world.Tint(headGo.GetComponent<Renderer>(), Skins.H("6CC24A"));
            world.MakeObj("Eyes", Snake.sharedEyes, headGo.transform, false);
            var sp = new GameObject("sp").transform; sp.SetParent(headGo.transform, false); sp.localPosition = new Vector3(0, 0.04f, 0.1f);
            world.Tint(world.MakeObj("Snout", Snake.sharedSnout, sp, false).GetComponent<Renderer>(), Skins.H("6CC24A"));
            var jp = new GameObject("jp").transform; jp.SetParent(headGo.transform, false); jp.localPosition = new Vector3(0, -0.12f, 0.08f);
            world.Tint(world.MakeObj("Jaw", Snake.sharedJaw, jp, false).GetComponent<Renderer>(), Skins.H("62B043"));
            headGo.transform.localRotation = Quaternion.Euler(0, 200, 0);

            var camGo = new GameObject("IconCam");
            var c = camGo.AddComponent<Camera>();
            c.enabled = false;
            c.clearFlags = CameraClearFlags.SolidColor;
            c.backgroundColor = new Color(0, 0, 0, 0);
            c.cullingMask = 1 << IconLayer;
            c.fieldOfView = 26f;
            c.nearClipPlane = 0.05f;
            c.farClipPlane = 30f;

            foreach (var item in Cosmetic.All)
            {
                if (item.kind == CosKind.Trail) continue;
                if (item.kind == CosKind.Pet)
                {
                    // pets: drawn on their own, three-quarter view
                    headGo.SetActive(false);
                    var pg = world.MakeObj("Pet", CosMeshes.Pet(item.index), stage.transform, false);
                    pg.transform.localRotation = Quaternion.Euler(0, 205, 0);
                    var wm = CosMeshes.PetWings(item.index);
                    if (wm != null) world.MakeObj("Wings", wm, pg.transform, false);
                    SetLayer(stage, IconLayer);
                    Vector3 pc = pg.transform.position + new Vector3(0, CosMeshes.PetFlies(item.index) ? 0.1f : 0.2f, 0);
                    Vector3 pf = pg.transform.rotation * Vector3.forward;
                    camGo.transform.position = pc + (pf * 0.85f + Vector3.up * 0.4f + pg.transform.right * 0.35f).normalized * 2.2f;
                    camGo.transform.LookAt(pc);
                    var prt = new RenderTexture(160, 160, 16, RenderTextureFormat.ARGB32) { antiAliasing = 2 };
                    prt.Create();
                    c.targetTexture = prt;
                    c.Render();
                    icons[item.kind + "_" + item.index] = prt;
                    DestroyImmediate(pg);
                    headGo.SetActive(true);
                    continue;
                }
                var mesh = item.kind == CosKind.Hat ? CosMeshes.Hat(item.index) : CosMeshes.Glasses(item.index);
                var it = world.MakeObj("Item", mesh, headGo.transform, false);
                var spin = item.kind == CosKind.Hat ? CosMeshes.HatSpinner(item.index) : null;
                if (spin != null) world.MakeObj("Spin", spin, it.transform, false).transform.localPosition = new Vector3(0, 0.62f, 0);
                SetLayer(stage, IconLayer);

                Vector3 center = headGo.transform.position + (item.kind == CosKind.Hat ? new Vector3(0, 0.42f, 0) : new Vector3(0, 0.2f, 0));
                Vector3 front = headGo.transform.rotation * Vector3.forward;
                float dist = item.kind == CosKind.Hat ? 3.1f : 2.3f;
                camGo.transform.position = center + (front * 0.85f + Vector3.up * 0.45f + headGo.transform.right * 0.35f).normalized * dist;
                camGo.transform.LookAt(center);

                var rt = new RenderTexture(160, 160, 16, RenderTextureFormat.ARGB32) { antiAliasing = 2 };
                rt.Create();
                c.targetTexture = rt;
                c.Render();
                icons[item.kind + "_" + item.index] = rt;
                DestroyImmediate(it);
            }
            c.targetTexture = null;
            Destroy(camGo);
            Destroy(stage);
            RenderSettings.fog = fog;
        }

        Texture Icon(Cosmetic c) => icons.TryGetValue(c.kind + "_" + c.index, out var rt) ? rt : null;

        /// <summary>Trail icon: a little wavy line of the trail's colours.</summary>
        void DrawTrailIcon(Rect r, int trail)
        {
            for (int k = 0; k < 7; k++)
            {
                float x = r.x + r.width * (0.12f + k * 0.12f);
                float y = r.y + r.height * (0.5f + Mathf.Sin(k * 0.9f + clock * 3f) * 0.22f);
                float s = r.width * (0.08f + (k % 3) * 0.025f);
                Color col;
                switch (trail)
                {
                    case 1: col = k % 2 == 0 ? Skins.H("7CB342") : Skins.H("C0CA33"); break;
                    case 2: col = k % 2 == 0 ? Color.white : Skins.H("FFF176"); break;
                    case 3: col = Skins.H("B3E5FC"); break;
                    case 4: col = Color.Lerp(Skins.H("FF6F00"), Skins.H("FFD54F"), k / 6f); break;
                    case 5: col = Skins.H("F06292"); break;
                    case 6: col = Color.HSVToRGB(k / 7f, 0.7f, 1f); break;
                    case 8: col = k % 2 == 0 ? Skins.H("212121") : Skins.H("5D4037"); break;
                    case 9: col = k % 2 == 0 ? Color.white : Skins.H("B3E5FC"); break;
                    case 10: col = k % 2 == 0 ? Skins.H("7E57C2") : Skins.H("42A5F5"); break;
                    case 11: col = Skins.H("FFF59D"); break;
                    case 12: col = Skins.H("F48FB1"); break;
                    case 13: col = Color.HSVToRGB(Mathf.Repeat(k * 0.37f, 1f), 0.75f, 1f); break;
                    case 14: col = k % 2 == 0 ? Skins.H("76FF03") : Skins.H("558B2F"); break;
                    case 15: col = Color.Lerp(Skins.H("311B92"), Skins.H("00B0FF"), k / 6f); break;
                    case 16: col = k % 3 == 0 ? Color.white : Skins.H("F8BBD0"); break;
                    case 17: col = Skins.H("FFD54F"); break;
                    case 18: col = k % 2 == 0 ? Skins.H("1A237E") : Skins.H("0B0B1C"); break;
                    case 19: col = Color.Lerp(Skins.H("D50000"), Skins.H("FF6D00"), k / 6f); break;
                    case 20: col = Color.HSVToRGB(Mathf.Lerp(0.35f, 0.8f, k / 6f), 0.7f, 1f); break;
                    default: col = k % 2 == 0 ? Skins.H("FFD54F") : Color.white; break;
                }
                GUI.color = col;
                GUI.DrawTexture(new Rect(x - s / 2, y - s / 2, s, s), trail == 3 || trail == 2 || trail == 9 || trail == 12 || trail == 15 || trail == 17 ? tDot : tWhite);
            }
            GUI.color = Color.white;
        }

        Texture2D tDot;
        void EnsureDot()
        {
            if (tDot != null) return;
            tDot = new Texture2D(32, 32, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            for (int y = 0; y < 32; y++)
                for (int x = 0; x < 32; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(16, 16));
                    tDot.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(15.5f - d)));
                }
            tDot.Apply();
        }
    }
}
