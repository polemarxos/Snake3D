using System.Collections.Generic;
using UnityEngine;

namespace Snake3D
{
    /// <summary>
    /// Wardrobe preview: your whole snake posed on a little grassy platform (far from the play area), with the camera
    /// slowly circling it. Locked items can be tried on before buying.
    /// </summary>
    public partial class GameManager
    {
        static readonly Vector3 StageC = new Vector3(3000f, 0f, 3000f);
        Snake preview;
        Transform stage;
        int trySkin = -1;                 // skin being tried on (-1 = none)
        CosKind tryKind; int tryIndex;    // cosmetic being tried on (tryIndex 0 = none)
        float puffT, puffAlong;
        float wardYaw = 0.6f, wardPitch = 3.6f;   // camera around the stage: set by dragging, no auto-spin
        bool wardDrag; Vector2 wardLast;

        /// <summary>Drag on the top part of the wardrobe screen to turn the snake (left/right) and look higher or lower (up/down).</summary>
        void WardrobeDrag()
        {
            float listTop = Mathf.Max(380f, VH * 0.42f) * ui - 60f * ui; // screen pixels from the top where the tabs start
            Vector2 p; bool down, began;
            if (Input.touchCount > 0) { var t = Input.GetTouch(0); p = t.position; down = t.phase != TouchPhase.Ended && t.phase != TouchPhase.Canceled; began = t.phase == TouchPhase.Began; }
            else { p = Input.mousePosition; down = Input.GetMouseButton(0); began = Input.GetMouseButtonDown(0); }
            if (began) wardDrag = Screen.height - p.y < listTop && Screen.height - p.y > 120f * ui;
            if (!down) wardDrag = false;
            if (wardDrag && !began)
            {
                Vector2 d = p - wardLast;
                wardYaw -= d.x / Screen.width * 5f;
                wardPitch = Mathf.Clamp(wardPitch - d.y / Screen.height * 12f, 1.2f, 7.5f);
            }
            wardLast = p;
        }

        void EnsurePreview()
        {
            if (preview != null) return;
            stage = new GameObject("WardrobeStage").transform;
            stage.SetParent(transform, false);
            var mb = new MB();
            Kit.Cone(mb, Matrix4x4.TRS(StageC + Vector3.down * 0.4f, Quaternion.identity, Vector3.one), 20, 3.4f, 3.6f, 0.4f, Skins.H("7CB342"), 0.06f, 3);
            Kit.Cone(mb, Matrix4x4.TRS(StageC + Vector3.down * 1.2f, Quaternion.identity, Vector3.one), 20, 3.1f, 3.4f, 0.8f, Skins.H("8D6E63"), 0.08f, 4);
            var r = new System.Random(5);
            for (int i = 0; i < 14; i++)
            {
                float a = (float)r.NextDouble() * Mathf.PI * 2f, rr = 2.4f + (float)r.NextDouble() * 0.9f;
                Vector3 p = StageC + new Vector3(Mathf.Cos(a) * rr, 0, Mathf.Sin(a) * rr);
                if (i % 3 == 0) Kit.Flower(mb, p, i * 7 + 1); else Kit.Grass(mb, p, i, Skins.H("6AA84F"));
            }
            world.MakeObj("Platform", mb.Build("wardrobe_stage"), stage, true);

            preview = new GameObject("PreviewSnake").AddComponent<Snake>();
            preview.transform.SetParent(transform, false);
            preview.Build(world, Skins.Current, StageC, 0f, 14);
            preview.ghost = true;
            // an S-shaped pose that ends with the head turned toward the viewer
            var pts = new List<Vector3>();
            for (int i = 0; i <= 60; i++)
            {
                float t = i / 60f;
                float x = Mathf.Lerp(-2.4f, 1.6f, t);
                float z = Mathf.Sin(t * Mathf.PI * 1.6f) * 0.9f - 0.3f;
                pts.Add(StageC + new Vector3(x, 0, z));
            }
            pts.Add(StageC + new Vector3(1.75f, 0, -0.35f + 0.9f * Mathf.Sin(Mathf.PI * 1.6f)) + new Vector3(0.05f, 0, 0.12f));
            preview.PoseAlong(pts);
            DressPreview();
        }

        void DestroyPreview()
        {
            if (preview != null) Destroy(preview.gameObject);
            if (stage != null) Destroy(stage.gameObject);
            preview = null; stage = null;
            trySkin = -1; tryIndex = 0;
        }

        int Shown(CosKind k) => tryIndex > 0 && tryKind == k ? tryIndex : Cosmetic.Equipped(k);

        void DressPreview()
        {
            if (preview == null) return;
            preview.SetSkin(trySkin >= 0 ? Skins.All[trySkin] : Skins.Current);
            preview.Dress(Shown(CosKind.Hat), Shown(CosKind.Glasses), Shown(CosKind.Trail), Shown(CosKind.Pet));
        }

        /// <summary>Every frame in the wardrobe: colours (some skins shimmer) and trail puffs running along the body.</summary>
        void TickPreview(float dt)
        {
            if (state != State.Skins) { if (preview != null) DestroyPreview(); return; }
            EnsurePreview();
            WardrobeDrag();
            preview.Recolor(clock);
            int tr = Shown(CosKind.Trail);
            if (tr > 0)
            {
                puffT -= dt;
                puffAlong = Mathf.Repeat(puffAlong + dt * 0.5f, 1f);
                if (puffT <= 0f) { puffT = 0.05f; CosMeshes.TrailPuff(world, preview.BodyPoint(puffAlong) + Vector3.up * 0.35f, tr, clock, 1f); }
            }
        }

        string TryingText()
        {
            if (trySkin >= 0) { var sk = Skins.All[trySkin]; return "Trying on " + sk.name + "  ·  " + BuyText("skin" + trySkin, sk.Price); }
            if (tryIndex > 0)
            {
                var c = Cosmetic.Get(tryKind, tryIndex);
                if (c == null) return null;
                return "Trying on " + c.name + "  ·  " + (c.evt != null ? c.Need : BuyText(tryKind + "" + tryIndex, c.Price));
            }
            return null;
        }
    }
}
