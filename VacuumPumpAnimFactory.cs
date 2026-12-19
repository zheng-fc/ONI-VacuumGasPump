using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace VacuumGasPump
{
    /// <summary>
    /// 运行时克隆原版 pumpgas_kanim 动画资源并重绘纹理图集（Atlas）：
    /// 先彻底去饱和消除原版青绿/薄荷底色，再按像素色度与亮度精确映射为纯正「暗夜黑金（Obsidian &amp; Gold）」：
    /// - 顶罩面板、风箱侧盖、机身外壳、排气管：纯正中性曜石炭黑（零绿偏、保留手绘轮廓与金属层次）
    /// - 顶罩厚边框、铆钉、风箱法兰、机身侧饰条：纯正暖拉丝金属金（R &gt; G &gt;&gt; B，零橄榄绿偏色）
    /// - 机身中心圆灯格栅：温暖亮金琥珀光效
    /// 通过官方 ModUtil.AddKAnimMod 注册为独立 KAnimFile（vacuum_pumpgas_kanim），
    /// 建成建筑、建造预览、在建蓝图、UI 图标（建造栏/科技树/百科/信息卡）与所有覆盖层全部原生一致生效。
    /// </summary>
    internal static class VacuumPumpAnimFactory
    {
        internal const string CustomAnimName = "vacuum_pumpgas_kanim";
        internal const string SourceAnimName = "pumpgas_kanim";

        internal static void RegisterCustomKAnim()
        {
            try
            {
                if (!Assets.TryGetAnim(SourceAnimName, out KAnimFile sourceAnim) ||
                    sourceAnim == null)
                {
                    Debug.LogWarning($"[VacuumGasPump] Source KAnim '{SourceAnimName}' not found during animation load.");
                    return;
                }

                byte[] animBytes = sourceAnim.animBytes;
                byte[] buildBytes = sourceAnim.buildBytes;
                List<Texture2D> sourceTextures = sourceAnim.textureList;

                if (animBytes == null || animBytes.Length == 0 ||
                    buildBytes == null || buildBytes.Length == 0 ||
                    sourceTextures == null || sourceTextures.Count == 0)
                {
                    Debug.LogWarning($"[VacuumGasPump] Source KAnim '{SourceAnimName}' has incomplete data; falling back to vanilla anim.");
                    return;
                }

                if (Assets.ModLoadedKAnims != null)
                {
                    Assets.ModLoadedKAnims.RemoveAll(k => k != null && k.name == CustomAnimName);
                }

                byte[] clonedBuild = (byte[])buildBytes.Clone();
                PatchBuildNameInPlace(clonedBuild, "pumpGas", "vacPump");

                KAnimFile.Mod animMod = new KAnimFile.Mod
                {
                    anim = (byte[])animBytes.Clone(),
                    build = clonedBuild,
                    textures = new List<Texture2D>(sourceTextures.Count)
                };

                for (int i = 0; i < sourceTextures.Count; i++)
                {
                    Texture2D srcTex = sourceTextures[i];
                    if (srcTex == null)
                    {
                        continue;
                    }

                    Texture2D recolored = CreateObsidianGoldAtlasTexture(srcTex);
                    if (recolored != null)
                    {
                        animMod.textures.Add(recolored);
                    }
                }

                if (!animMod.IsValid() || animMod.textures.Count == 0)
                {
                    Debug.LogWarning("[VacuumGasPump] Failed to build valid Obsidian & Gold KAnimFile.Mod; falling back to vanilla anim.");
                    return;
                }

                ModUtil.AddKAnimMod(CustomAnimName, animMod);
                Debug.Log($"[VacuumGasPump] Registered Obsidian & Gold KAnim '{CustomAnimName}' ({animMod.textures.Count} atlas texture(s)).");
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[VacuumGasPump] Exception creating custom Obsidian & Gold KAnim: {ex}");
            }
        }

        private static Texture2D CreateObsidianGoldAtlasTexture(Texture2D sourceTex)
        {
            int w = sourceTex.width;
            int h = sourceTex.height;
            if (w <= 0 || h <= 0)
            {
                return null;
            }

            RenderTexture rt = RenderTexture.GetTemporary(
                w,
                h,
                0,
                RenderTextureFormat.ARGB32,
                RenderTextureReadWrite.sRGB);

            RenderTexture previous = RenderTexture.active;
            Texture2D readable = new Texture2D(w, h, TextureFormat.RGBA32, mipChain: true, linear: false);

            try
            {
                RenderTexture.active = rt;
                GL.Clear(clearDepth: true, clearColor: true, Color.clear);
                Graphics.Blit(sourceTex, rt);

                readable.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(rt);
            }

            Color[] pixels = readable.GetPixels();
            for (int i = 0; i < pixels.Length; i++)
            {
                Color p = pixels[i];
                if (p.a <= 0.004f)
                {
                    continue;
                }

                pixels[i] = TransformPixelToObsidianGold(p);
            }

            readable.SetPixels(pixels);
            readable.name = sourceTex.name + "_ObsidianGold";
            readable.filterMode = sourceTex.filterMode;
            readable.wrapMode = sourceTex.wrapMode;
            readable.anisoLevel = sourceTex.anisoLevel;
            readable.Apply(updateMipmaps: true, makeNoLongerReadable: false);

            return readable;
        }

        /// <summary>
        /// 将单个原版 pumpgas_kanim 像素（完全去饱和后）映射为纯正「暗夜黑金」：
        /// 1. 中心暖黄灯/发光格栅（R-B &gt; 0.12 且 G-B &gt; 0.10）：映射为温暖金琥珀光；
        /// 2. 亮银色金属边框/铆钉/风箱法兰/机身竖条（rimScore = R - 0.55 * max(0, G-R) 在 [0.49, 0.58] 过渡）：
        ///    先去饱和再映射为纯正暖拉丝金属金（R &gt; G &gt;&gt; B，彻底杜绝青绿/橄榄绿偏色）；
        /// 3. 青绿涂装顶罩/风箱侧盖/机身外壳/排气管与黑描边：
        ///    先去饱和再映射为纯正中性曜石炭黑（微冷枪灰金属质感，保留清晰明暗与轮廓）。
        /// </summary>
        private static Color TransformPixelToObsidianGold(Color p)
        {
            float r = p.r;
            float g = p.g;
            float b = p.b;

            // Pure perceptual grayscale luminance — completely strips vanilla teal/mint green cast
            float lum = 0.299f * r + 0.587f * g + 0.114f * b;

            // 1. Center warm yellow lamp / glow
            if (r - b > 0.12f && g - b > 0.10f && r >= g - 0.08f && lum > 0.25f)
            {
                return new Color(
                    Mathf.Clamp01(lum * 1.12f),
                    Mathf.Clamp01(lum * 0.92f),
                    Mathf.Clamp01(lum * 0.40f),
                    p.a);
            }

            // 2. Discriminate bright metallic rims/flanges/rivets/trim vs teal-painted armor/body/duct
            float greenExcess = Mathf.Max(0f, g - r);
            float rimScore = r - 0.55f * greenExcess;
            float goldMask = SmoothStep(0.49f, 0.58f, rimScore);

            // Pure neutral obsidian charcoal (subtle cool gunmetal finish; B >= G >= R -> zero green cast)
            float obsV = lum < 0.18f
                ? lum * 0.80f
                : 0.144f + (lum - 0.18f) * 0.28f;

            float obsR = Mathf.Clamp01(obsV * 0.97f);
            float obsG = Mathf.Clamp01(obsV * 0.98f);
            float obsB = Mathf.Clamp01(obsV * 1.04f);

            // Pure warm brushed metallic gold (R > G >> B -> zero olive/green cast)
            float goldR = Mathf.Clamp01(lum * 0.96f);
            float goldG = Mathf.Clamp01(lum * 0.78f);
            float goldB = Mathf.Clamp01(lum * 0.40f);

            return new Color(
                Mathf.Lerp(obsR, goldR, goldMask),
                Mathf.Lerp(obsG, goldG, goldMask),
                Mathf.Lerp(obsB, goldB, goldMask),
                p.a);
        }

        private static float SmoothStep(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        /// <summary>
        /// 在克隆后的 BILD 二进制头中原位等长替换 buildName（"pumpGas" → "vacPump"，同为 7 字节零偏移），
        /// 确保 KAnim.Build.name 与原版 pumpgas_kanim 完全隔离（日志、调试器及第三方 Mod 均无命名冲突）。
        /// BILD 头布局：magic("BILD", 4B) + version(4B) + symbolCount(4B) + frameCount(4B) + nameLen(4B) + name(nameLen B)。
        /// </summary>
        private static void PatchBuildNameInPlace(byte[] buildBytes, string expectedName, string replacementName)
        {
            if (buildBytes == null || expectedName == null || replacementName == null ||
                expectedName.Length != replacementName.Length)
            {
                return;
            }

            const int nameLenOffset = 16;
            const int nameDataOffset = 20;
            int expectedLen = expectedName.Length;

            if (buildBytes.Length < nameDataOffset + expectedLen)
            {
                return;
            }

            if (buildBytes[0] != (byte)'B' || buildBytes[1] != (byte)'I' ||
                buildBytes[2] != (byte)'L' || buildBytes[3] != (byte)'D')
            {
                return;
            }

            int actualLen = BitConverter.ToInt32(buildBytes, nameLenOffset);
            if (actualLen != expectedLen)
            {
                return;
            }

            string actualName = Encoding.ASCII.GetString(buildBytes, nameDataOffset, actualLen);
            if (!string.Equals(actualName, expectedName, StringComparison.Ordinal))
            {
                return;
            }

            byte[] replacementBytes = Encoding.ASCII.GetBytes(replacementName);
            Buffer.BlockCopy(replacementBytes, 0, buildBytes, nameDataOffset, expectedLen);
        }
    }
}
