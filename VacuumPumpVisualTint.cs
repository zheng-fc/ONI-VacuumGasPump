using System;
using System.Collections.Generic;
using UnityEngine;

namespace VacuumGasPump
{
    /// <summary>
    /// 暗夜黑金（Obsidian &amp; Gold）永久外观着色组件：
    /// 使用 KBatchedAnimController.SetSymbolTint 写入独立的逐符号 GPU 颜色通道（SymbolInstanceGpuData），
    /// 不受 OverlayModes.Mode.ResetDisplayValues / BuildTool.SetColor / Constructable.OnReachableChanged 重置 TintColour 的影响。
    /// </summary>
    public sealed class VacuumPumpVisualTint : KMonoBehaviour
    {
        // Obsidian / Dark Gunmetal housing symbols
        private static readonly Color ObsidianBodyTint = new Color(0.28f, 0.30f, 0.35f, 1.0f);
        private static readonly Color ObsidianMountTint = new Color(0.24f, 0.26f, 0.31f, 1.0f);
        private static readonly Color ObsidianDuctTint = new Color(0.30f, 0.32f, 0.37f, 1.0f);
        private static readonly Color ObsidianPlaceTint = new Color(0.46f, 0.44f, 0.38f, 1.0f);
        private static readonly Color ObsidianUiTint = new Color(0.36f, 0.38f, 0.42f, 1.0f);

        // Brushed Gold accent / mechanism / FX symbols
        private static readonly Color GoldHeadTint = new Color(1.00f, 0.78f, 0.26f, 1.0f);
        private static readonly Color GoldPumpTint = new Color(1.00f, 0.75f, 0.22f, 1.0f);
        private static readonly Color GoldTubingTint = new Color(0.95f, 0.73f, 0.26f, 1.0f);
        private static readonly Color GoldLampTint = new Color(1.00f, 0.85f, 0.35f, 1.0f);
        private static readonly Color GoldFxTint = new Color(1.00f, 0.88f, 0.50f, 1.0f);

        private static readonly KAnimHashedString SymBody = new KAnimHashedString("body");
        private static readonly KAnimHashedString SymMount = new KAnimHashedString("mount");
        private static readonly KAnimHashedString SymDuct = new KAnimHashedString("duct");
        private static readonly KAnimHashedString SymPlace = new KAnimHashedString("place");
        private static readonly KAnimHashedString SymUi = new KAnimHashedString("ui");
        private static readonly KAnimHashedString SymHead = new KAnimHashedString("head");
        private static readonly KAnimHashedString SymPump = new KAnimHashedString("pump");
        private static readonly KAnimHashedString SymTubing = new KAnimHashedString("tubing");
        private static readonly KAnimHashedString SymLampBloom = new KAnimHashedString("lamp_bloom");
        private static readonly KAnimHashedString SymSuckFx = new KAnimHashedString("suck_fx");

        private static readonly Dictionary<Sprite, Sprite> TintedSpriteCache = new Dictionary<Sprite, Sprite>();

        [MyCmpGet]
        private KBatchedAnimController animController = null;

        private bool tintApplied;

        protected override void OnSpawn()
        {
            base.OnSpawn();
            if (TryApplyTint())
            {
                tintApplied = true;
                enabled = false;
            }
        }

        private void LateUpdate()
        {
            if (tintApplied)
            {
                enabled = false;
                return;
            }

            if (TryApplyTint())
            {
                tintApplied = true;
                enabled = false;
            }
        }

        private bool TryApplyTint()
        {
            if (animController == null)
            {
                animController = GetComponent<KBatchedAnimController>();
            }

            return ApplySymbolTints(animController);
        }

        internal static bool ApplySymbolTints(KBatchedAnimController kbac)
        {
            if (kbac == null || !kbac.HasBatchInstanceData || kbac.curBuild == null)
            {
                return false;
            }

            KAnim.Build build = kbac.curBuild;
            if (build.symbols != null)
            {
                for (int i = 0; i < build.symbols.Length; i++)
                {
                    KAnim.Build.Symbol sym = build.symbols[i];
                    if (sym != null)
                    {
                        kbac.SetSymbolTint(sym.hash, ObsidianBodyTint);
                    }
                }
            }

            // Obsidian & Gold per-symbol styling for pumpgas_kanim (pumpGas)
            kbac.SetSymbolTint(SymBody, ObsidianBodyTint);
            kbac.SetSymbolTint(SymMount, ObsidianMountTint);
            kbac.SetSymbolTint(SymDuct, ObsidianDuctTint);
            kbac.SetSymbolTint(SymPlace, ObsidianPlaceTint);
            kbac.SetSymbolTint(SymUi, ObsidianUiTint);

            kbac.SetSymbolTint(SymHead, GoldHeadTint);
            kbac.SetSymbolTint(SymPump, GoldPumpTint);
            kbac.SetSymbolTint(SymTubing, GoldTubingTint);
            kbac.SetSymbolTint(SymLampBloom, GoldLampTint);
            kbac.SetSymbolTint(SymSuckFx, GoldFxTint);

            return true;
        }

        /// <summary>
        /// 为建造菜单、科技树、百科与信息面板生成并缓存暗夜黑金（Obsidian &amp; Gold）UI 图标。
        /// 通过临时 RenderTexture 按 Sprite.textureRect 精准 Blit，避免压缩图集不可读问题。
        /// </summary>
        internal static Sprite GetOrCreateTintedUISprite(Sprite source)
        {
            if (source == null || source.texture == null)
            {
                return source;
            }

            if (TintedSpriteCache.TryGetValue(source, out Sprite cached) && cached != null)
            {
                return cached;
            }

            try
            {
                Texture2D sourceTex = source.texture;
                Rect rect = source.textureRect;
                int w = Mathf.Max(1, Mathf.RoundToInt(rect.width));
                int h = Mathf.Max(1, Mathf.RoundToInt(rect.height));

                RenderTexture rt = RenderTexture.GetTemporary(
                    w,
                    h,
                    0,
                    RenderTextureFormat.ARGB32,
                    RenderTextureReadWrite.sRGB);

                RenderTexture previous = RenderTexture.active;
                Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, mipChain: false, linear: false);

                try
                {
                    Vector2 scale = new Vector2(rect.width / sourceTex.width, rect.height / sourceTex.height);
                    Vector2 offset = new Vector2(rect.x / sourceTex.width, rect.y / sourceTex.height);

                    RenderTexture.active = rt;
                    GL.Clear(clearDepth: true, clearColor: true, Color.clear);
                    Graphics.Blit(sourceTex, rt, scale, offset);

                    tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                }
                finally
                {
                    RenderTexture.active = previous;
                    RenderTexture.ReleaseTemporary(rt);
                }

                Color[] pixels = tex.GetPixels();
                for (int i = 0; i < pixels.Length; i++)
                {
                    Color p = pixels[i];
                    if (p.a <= 0.01f)
                    {
                        continue;
                    }

                    float lum = 0.299f * p.r + 0.587f * p.g + 0.114f * p.b;

                    // Dark obsidian gunmetal base for housing & cool-toned metal
                    Color obsidian = new Color(
                        p.r * 0.30f,
                        p.g * 0.32f,
                        p.b * 0.38f,
                        p.a);

                    // Warm brushed gold for neutral/warm bright accents (head, trim, core)
                    bool isCoolHousing = p.b > p.r + 0.03f;
                    if (!isCoolHousing && lum > 0.50f)
                    {
                        float goldBlend = Mathf.InverseLerp(0.50f, 0.72f, lum);
                        Color gold = new Color(
                            Mathf.Clamp01(p.r * 1.04f),
                            Mathf.Clamp01(p.g * 0.80f),
                            Mathf.Clamp01(p.b * 0.26f),
                            p.a);
                        pixels[i] = Color.Lerp(obsidian, gold, goldBlend);
                    }
                    else
                    {
                        pixels[i] = obsidian;
                    }
                }

                tex.SetPixels(pixels);
                tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);

                Vector2 normalizedPivot = new Vector2(
                    source.rect.width > 0f ? source.pivot.x / source.rect.width : 0.5f,
                    source.rect.height > 0f ? source.pivot.y / source.rect.height : 0.5f);

                Sprite tinted = Sprite.Create(
                    tex,
                    new Rect(0, 0, w, h),
                    normalizedPivot,
                    source.pixelsPerUnit,
                    0,
                    SpriteMeshType.FullRect,
                    source.border);
                tinted.name = source.name + "_ObsidianGold";

                TintedSpriteCache[source] = tinted;
                return tinted;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[VacuumGasPump] Failed to generate Obsidian & Gold UI sprite: {ex.Message}");
                return source;
            }
        }
    }
}
