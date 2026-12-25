using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace AvianBastion.EditorTools
{
    public struct DoodleUIArtBundle
    {
        public Sprite WoodPanel;
        public Sprite ParchmentCard;
        public Sprite ParchmentPanel;
        public Sprite StagePlaque;
        public Sprite WoodButton;
        public Sprite HubInkCard;
        public Sprite HubInkButton;
        public Sprite ButtonGreen;
        public Sprite ButtonGold;
        public Sprite ButtonRed;
        public Sprite ButtonBlue;
        public Sprite ProgressBarFrame;
        public Sprite ProgressBarFill;
        public Sprite IconSlotExpand;
        public Sprite IconHeartShield;
        public Sprite IconChaosBolt;
        public Sprite IconSoundOn;
        public Sprite IconSoundOff;
        public Sprite HubSanctuaryBg;
        public TMP_FontAsset ComicFontAsset;
    }

    /// <summary>
    /// Procedurally generates crisp 9-slice Indie Doodle / Comic UI sprites with thick 6px black ink borders,
    /// tactile 3D button bevels/highlights, organic wood grain & parchment paper textures, plus a saved
    /// Dynamic SDFAA TMP_FontAsset supporting full Turkish characters without manual TMP setup.
    /// </summary>
    public static class UIArtGenerator
    {
        public const string UIArtFolder = "Assets/_Project/Art/UI";
        public const string FontsFolder = UIArtFolder + "/Fonts";

        public const string WoodPanelPath = UIArtFolder + "/UI_WoodPanel.png";
        public const string ParchmentCardPath = UIArtFolder + "/UI_ParchmentCard.png";
        public const string ParchmentPanelPath = UIArtFolder + "/UI_ParchmentPanel.png";
        public const string StagePlaquePath = UIArtFolder + "/UI_StagePlaque.png";
        public const string WoodButtonPath = UIArtFolder + "/UI_WoodButton.png";
        public const string HubInkCardPath = UIArtFolder + "/UI_HubInkCard.png";
        public const string HubInkButtonPath = UIArtFolder + "/UI_HubInkButton.png";
        public const string ButtonGreenPath = UIArtFolder + "/UI_ButtonGreen.png";
        public const string ButtonGoldPath = UIArtFolder + "/UI_ButtonGold.png";
        public const string ButtonRedPath = UIArtFolder + "/UI_ButtonRed.png";
        public const string ButtonBluePath = UIArtFolder + "/UI_ButtonBlue.png";
        public const string ProgressFramePath = UIArtFolder + "/UI_ProgressBarFrame.png";
        public const string ProgressFillPath = UIArtFolder + "/UI_ProgressBarFill.png";
        public const string IconSlotExpandPath = UIArtFolder + "/UI_Icon_SlotExpand.png";
        public const string IconHeartShieldPath = UIArtFolder + "/UI_Icon_HeartShield.png";
        public const string IconChaosBoltPath = UIArtFolder + "/UI_Icon_ChaosBolt.png";
        public const string IconSoundOnPath = UIArtFolder + "/UI_Icon_SoundOn.png";
        public const string IconSoundOffPath = UIArtFolder + "/UI_Icon_SoundOff.png";
        public const string HubSanctuaryBgPath = UIArtFolder + "/UI_HubSanctuaryBG.png";

        public const string FontTtfPath = FontsFolder + "/AvianBastion_Bold.ttf";
        public const string FontAssetPath = FontsFolder + "/AvianBastion_SDF.asset";

        private static readonly Color InkBlack = new Color(0.08f, 0.05f, 0.03f, 1f);

        public static DoodleUIArtBundle GenerateAndLoadAll(
            Sprite preConvertedHubBg = null,
            Sprite preConvertedParchmentPanel = null,
            Sprite preConvertedWoodButton = null)
        {
            if (!Directory.Exists(UIArtFolder)) Directory.CreateDirectory(UIArtFolder);
            if (!Directory.Exists(FontsFolder)) Directory.CreateDirectory(FontsFolder);

            Sprite resolvedHubBg = preConvertedHubBg != null
                ? preConvertedHubBg
                : GenerateHubSanctuaryBackground(HubSanctuaryBgPath);

            Sprite resolvedParchmentPanel = preConvertedParchmentPanel != null
                ? preConvertedParchmentPanel
                : GenerateHandDrawnParchmentPanelFallback(ParchmentPanelPath);
            Sprite resolvedWoodButton = preConvertedWoodButton != null
                ? preConvertedWoodButton
                : GenerateHandDrawnWoodButtonFallback(WoodButtonPath);

            DoodleUIArtBundle bundle = new DoodleUIArtBundle
            {
                WoodPanel = resolvedParchmentPanel,
                ParchmentCard = resolvedParchmentPanel,
                ParchmentPanel = resolvedParchmentPanel,
                StagePlaque = LoadExistingOrGenerate(StagePlaquePath, _ => resolvedParchmentPanel),
                WoodButton = resolvedWoodButton,
                HubInkCard = resolvedParchmentPanel,
                HubInkButton = resolvedWoodButton,
                ButtonGreen = resolvedWoodButton,
                ButtonGold = resolvedWoodButton,
                ButtonRed = resolvedWoodButton,
                ButtonBlue = resolvedWoodButton,
                ProgressBarFrame = LoadExistingOrGenerate(ProgressFramePath, GenerateProgressBarFrameSprite),
                ProgressBarFill = LoadExistingOrGenerate(ProgressFillPath, GenerateProgressBarFillSprite),
                IconSlotExpand = LoadExistingOrGenerate(IconSlotExpandPath, GenerateSlotExpandIcon),
                IconHeartShield = LoadExistingOrGenerate(IconHeartShieldPath, GenerateHeartShieldIcon),
                IconChaosBolt = LoadExistingOrGenerate(IconChaosBoltPath, GenerateChaosBoltIcon),
                IconSoundOn = LoadExistingOrGenerate(IconSoundOnPath, p => GenerateSpeakerIcon(p, muted: false)),
                IconSoundOff = LoadExistingOrGenerate(IconSoundOffPath, p => GenerateSpeakerIcon(p, muted: true)),
                HubSanctuaryBg = resolvedHubBg,
                ComicFontAsset = GetOrCreateDynamicTmpFontAsset()
            };

            return bundle;
        }

        private static Sprite LoadExistingOrGenerate(string assetPath, System.Func<string, Sprite> generator)
        {
            if (File.Exists(assetPath))
            {
                Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
                if (existing != null) return existing;
            }
            return generator(assetPath);
        }

        private static TMP_FontAsset GetOrCreateDynamicTmpFontAsset()
        {
            TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
            if (existing != null && existing.material != null && existing.atlasTexture != null && existing.atlasWidth >= 2048)
            {
                return existing;
            }

            // Copy a crisp bold system TTF with full Turkish support into Assets/_Project/Art/UI/Fonts
            Font sourceFont = null;
            if (!File.Exists(FontTtfPath))
            {
                string[] candidates =
                {
                    @"C:\Windows\Fonts\segoeuib.ttf",
                    @"C:\Windows\Fonts\trebucbd.ttf",
                    @"C:\Windows\Fonts\arialbd.ttf",
                    @"C:\Windows\Fonts\verdanab.ttf"
                };

                for (int i = 0; i < candidates.Length; i++)
                {
                    if (File.Exists(candidates[i]))
                    {
                        File.Copy(candidates[i], FontTtfPath, overwrite: true);
                        break;
                    }
                }
            }

            if (File.Exists(FontTtfPath))
            {
                AssetDatabase.ImportAsset(FontTtfPath, ImportAssetOptions.ForceUpdate);
                sourceFont = AssetDatabase.LoadAssetAtPath<Font>(FontTtfPath);
            }

            if (sourceFont == null)
            {
                sourceFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }

            if (sourceFont == null)
            {
                Debug.LogError("[UIArtGenerator] Kaynak TTF font bulunamadı; TMP_FontAsset üretilemedi.");
                return null;
            }

            TMP_FontAsset created = TMP_FontAsset.CreateFontAsset(
                sourceFont,
                samplingPointSize: 96,
                atlasPadding: 10,
                renderMode: GlyphRenderMode.SDFAA,
                atlasWidth: 2048,
                atlasHeight: 2048,
                atlasPopulationMode: AtlasPopulationMode.Dynamic);

            if (created == null)
            {
                return null;
            }

            created.name = "AvianBastion_SDF";
            if (created.atlasTexture != null) created.atlasTexture.name = "AvianBastion_SDF Atlas";
            if (created.material != null) created.material.name = "AvianBastion_SDF Material";

            if (File.Exists(FontAssetPath))
            {
                AssetDatabase.DeleteAsset(FontAssetPath);
            }

            AssetDatabase.CreateAsset(created, FontAssetPath);
            if (created.atlasTexture != null)
            {
                AssetDatabase.AddObjectToAsset(created.atlasTexture, created);
            }

            if (created.material != null)
            {
                AssetDatabase.AddObjectToAsset(created.material, created);
            }

            EditorUtility.SetDirty(created);
            AssetDatabase.SaveAssets();
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
        }

        /// <summary>
        /// Hand-drawn thick-ink fallback parchment panel framed in dark oak wood & brass rivets
        /// (512x384, 9-Slice 64,64,64,64) used if UI_ParchmentPanel is missing from Raw.
        /// </summary>
        private static Sprite GenerateHandDrawnParchmentPanelFallback(string assetPath)
        {
            const int w = 512;
            const int h = 384;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[w * h];

            Color oakFrame = new Color(0.42f, 0.27f, 0.15f, 1f);
            Color oakDark = new Color(0.29f, 0.18f, 0.10f, 1f);
            Color brassGold = new Color(0.76f, 0.58f, 0.24f, 1f);
            Color creamMain = new Color(0.961f, 0.902f, 0.784f, 1f);
            Color creamLight = new Color(0.99f, 0.955f, 0.875f, 1f);
            Color creamEdge = new Color(0.86f, 0.76f, 0.60f, 1f);

            Vector2[] rivets =
            {
                new Vector2(28f, 28f),
                new Vector2(w - 28f, 28f),
                new Vector2(28f, h - 28f),
                new Vector2(w - 28f, h - 28f)
            };

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float wobble = Mathf.Sin(x * 0.06f) * 1.1f + Mathf.Cos(y * 0.06f) * 1.1f;
                    float outerSdf = RoundedRectSdf(x + 0.5f, y + 0.5f, w * 0.5f, h * 0.5f, w * 0.5f - 6f, h * 0.5f - 6f, 18f) + wobble;
                    if (outerSdf > 0f)
                    {
                        px[y * w + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    if (outerSdf > -6.5f)
                    {
                        px[y * w + x] = (Color32)InkBlack;
                        continue;
                    }

                    float innerSdf = RoundedRectSdf(x + 0.5f, y + 0.5f, w * 0.5f, h * 0.5f, w * 0.5f - 34f, h * 0.5f - 34f, 10f) + wobble * 0.6f;
                    Color col;
                    if (innerSdf < 0f)
                    {
                        if (innerSdf > -5.0f)
                        {
                            col = InkBlack;
                        }
                        else
                        {
                            float grain = Mathf.PerlinNoise(x * 0.03f, y * 0.03f);
                            col = Color.Lerp(creamMain, creamLight, (grain - 0.35f) * 0.55f);
                            if (innerSdf > -18f) col = Color.Lerp(col, creamEdge, 0.45f);
                        }
                    }
                    else
                    {
                        float grain = Mathf.Sin(y * 0.22f + Mathf.Sin(x * 0.04f) * 2.5f);
                        col = grain > 0.35f ? oakDark : oakFrame;
                        Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                        for (int r = 0; r < rivets.Length; r++)
                        {
                            float d = Vector2.Distance(p, rivets[r]);
                            if (d < 13f) col = d > 8.5f ? InkBlack : brassGold;
                        }
                    }

                    px[y * w + x] = (Color32)col;
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            return Save9SliceSprite(tex, assetPath, pixelsPerUnit: 100f, border: new Vector4(64f, 64f, 64f, 64f));
        }

        /// <summary>
        /// Hand-drawn thick-ink fallback wooden plank button with 4 brass rivets
        /// (512x192, 9-Slice 48,32,48,32) used if UI_WoodButton is missing from Raw.
        /// </summary>
        private static Sprite GenerateHandDrawnWoodButtonFallback(string assetPath)
        {
            const int w = 512;
            const int h = 192;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[w * h];

            Color woodTop = new Color(0.84f, 0.60f, 0.34f, 1f);
            Color woodMid = new Color(0.74f, 0.48f, 0.24f, 1f);
            Color woodGrain = new Color(0.60f, 0.36f, 0.17f, 1f);
            Color woodBevel = new Color(0.48f, 0.28f, 0.12f, 1f);
            Color brassGold = new Color(0.92f, 0.78f, 0.36f, 1f);

            Vector2[] rivets =
            {
                new Vector2(36f, 36f),
                new Vector2(w - 36f, 36f),
                new Vector2(36f, h - 36f),
                new Vector2(w - 36f, h - 36f)
            };

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float wobble = Mathf.Sin(x * 0.05f) * 1.2f + Mathf.Cos(y * 0.09f) * 0.9f;
                    float sdf = RoundedRectSdf(x + 0.5f, y + 0.5f, w * 0.5f, h * 0.5f, w * 0.5f - 8f, h * 0.5f - 8f, 20f) + wobble;
                    if (sdf > 0f)
                    {
                        px[y * w + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    if (sdf > -7.0f || (y < 14 && sdf > -12f))
                    {
                        px[y * w + x] = (Color32)InkBlack;
                        continue;
                    }

                    float grain = Mathf.Sin(y * 0.18f + Mathf.Sin(x * 0.03f) * 3.0f);
                    Color col = grain > 0.42f ? woodGrain : Color.Lerp(woodMid, woodTop, (float)y / h);
                    if (y < 24) col = woodBevel;

                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    for (int r = 0; r < rivets.Length; r++)
                    {
                        float d = Vector2.Distance(p, rivets[r]);
                        if (d < 14f) col = d > 9.5f ? InkBlack : brassGold;
                    }

                    px[y * w + x] = (Color32)col;
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            return Save9SliceSprite(tex, assetPath, pixelsPerUnit: 100f, border: new Vector4(48f, 32f, 48f, 32f));
        }

        private static Sprite GenerateWoodPanelSprite(string assetPath)
        {
            const int size = 192;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[size * size];

            Color oakBase = new Color(0.28f, 0.17f, 0.10f, 1f);
            Color oakGrainDark = new Color(0.21f, 0.12f, 0.07f, 1f);
            Color oakRimLight = new Color(0.42f, 0.26f, 0.15f, 1f);
            Color oakBevelBottom = new Color(0.16f, 0.09f, 0.05f, 1f);
            Color rivetGold = new Color(0.88f, 0.68f, 0.24f, 1f);

            Vector2[] rivets =
            {
                new Vector2(22f, 24f),
                new Vector2(size - 22f, 24f),
                new Vector2(22f, size - 22f),
                new Vector2(size - 22f, size - 22f)
            };

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float sdf = RoundedRectSdf(x + 0.5f, y + 0.5f, size * 0.5f, size * 0.5f, 88f, 88f, 22f);
                    if (sdf > 0f)
                    {
                        px[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    // Thick 6px black ink outline + thicker bottom shadow lip
                    if (sdf > -6.5f || (y < 14 && sdf > -14f))
                    {
                        px[y * size + x] = (Color32)InkBlack;
                        continue;
                    }

                    // Subtle organic wood grain waves
                    float wave = Mathf.Sin(y * 0.28f + Mathf.Sin(x * 0.06f) * 2.5f);
                    Color col = wave > 0.35f ? oakGrainDark : oakBase;

                    // Top highlight bevel & bottom recessed bevel
                    if (y > size - 20) col = oakRimLight;
                    else if (y < 22) col = oakBevelBottom;
                    else if (sdf > -13f) col = Color.Lerp(col, oakRimLight, 0.45f);

                    // Corner rivets/runes
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    for (int r = 0; r < rivets.Length; r++)
                    {
                        float d = Vector2.Distance(p, rivets[r]);
                        if (d < 8.5f)
                        {
                            col = d > 5.2f ? InkBlack : rivetGold;
                        }
                    }

                    px[y * size + x] = (Color32)col;
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            return Save9SliceSprite(tex, assetPath, pixelsPerUnit: 100f, border: new Vector4(36f, 36f, 36f, 36f));
        }

        private static Sprite GenerateParchmentCardSprite(string assetPath)
        {
            const int size = 192;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[size * size];

            Color creamMain = new Color(0.961f, 0.902f, 0.784f, 1f); // #F5E6C8
            Color creamLight = new Color(0.99f, 0.955f, 0.87f, 1f);
            Color creamEdge = new Color(0.86f, 0.76f, 0.60f, 1f);
            Color sketchLine = new Color(0.72f, 0.60f, 0.44f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float wobble = Mathf.Sin(x * 0.14f) * 0.8f + Mathf.Cos(y * 0.13f) * 0.8f;
                    float sdf = RoundedRectSdf(x + 0.5f, y + 0.5f, size * 0.5f, size * 0.5f, 88f, 88f, 20f) + wobble;

                    if (sdf > 0f)
                    {
                        px[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    // Thick 6px black ink outline + bottom drop thickness
                    if (sdf > -6.5f || (y < 12 && sdf > -12f))
                    {
                        px[y * size + x] = (Color32)InkBlack;
                        continue;
                    }

                    // Organic paper grain
                    float grain = Mathf.PerlinNoise(x * 0.08f, y * 0.08f);
                    Color col = Color.Lerp(creamMain, creamLight, (grain - 0.35f) * 0.6f);

                    if (y < 22) col = creamEdge;
                    else if (sdf > -14f) col = Color.Lerp(col, creamEdge, 0.55f);

                    // Subtle inner hand-drawn sketch frame
                    if (sdf < -15f && sdf > -18f)
                    {
                        col = sketchLine;
                    }

                    px[y * size + x] = (Color32)col;
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            return Save9SliceSprite(tex, assetPath, pixelsPerUnit: 100f, border: new Vector4(32f, 32f, 32f, 32f));
        }

        /// <summary>
        /// Delicate hand-drawn thin-ink parchment card (warm translucent cream + 3px sepia ink frame)
        /// designed to sit cleanly over the hand-painted Sacred Oak parchment clearing without boxy edges.
        /// </summary>
        private static Sprite GenerateHubInkCardSprite(string assetPath)
        {
            const int size = 192;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[size * size];

            Color sepiaInk = new Color(0.24f, 0.15f, 0.09f, 0.92f);
            Color warmCream = new Color(0.965f, 0.918f, 0.812f, 0.84f);
            Color warmCreamTop = new Color(0.985f, 0.952f, 0.875f, 0.88f);
            Color warmShade = new Color(0.875f, 0.790f, 0.640f, 0.86f);
            Color innerHairline = new Color(0.48f, 0.34f, 0.22f, 0.42f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float wobble = Mathf.Sin(x * 0.11f) * 0.55f + Mathf.Cos(y * 0.12f) * 0.55f;
                    float sdf = RoundedRectSdf(x + 0.5f, y + 0.5f, size * 0.5f, size * 0.5f, 90f, 90f, 18f) + wobble;

                    if (sdf > 0f)
                    {
                        px[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    if (sdf > -3.2f)
                    {
                        px[y * size + x] = (Color32)sepiaInk;
                        continue;
                    }

                    float tY = (float)y / size;
                    float grain = Mathf.PerlinNoise(x * 0.06f, y * 0.06f);
                    Color col = Color.Lerp(warmCream, warmCreamTop, tY * 0.65f + (grain - 0.5f) * 0.25f);
                    if (y < 14) col = Color.Lerp(col, warmShade, 0.55f);
                    else if (sdf > -10f && sdf < -7.5f) col = Color.Lerp(col, innerHairline, 0.55f);

                    px[y * size + x] = (Color32)col;
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            return Save9SliceSprite(tex, assetPath, pixelsPerUnit: 100f, border: new Vector4(26f, 26f, 26f, 26f));
        }

        /// <summary>
        /// Clean storybook parchment button with crisp 3.5px sepia-ink outline and soft warm tint.
        /// Can be tinted via Image.color (warm olive, golden amber, clay cream, dark espresso).
        /// </summary>
        private static Sprite GenerateHubInkButtonSprite(string assetPath)
        {
            const int w = 192;
            const int h = 112;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[w * h];

            Color sepiaInk = new Color(0.20f, 0.12f, 0.07f, 0.96f);
            Color fillTop = new Color(1.00f, 0.98f, 0.93f, 0.96f);
            Color fillMid = new Color(0.95f, 0.90f, 0.80f, 0.95f);
            Color fillBot = new Color(0.84f, 0.76f, 0.62f, 0.96f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float wobble = Mathf.Sin(x * 0.10f) * 0.45f + Mathf.Cos(y * 0.14f) * 0.45f;
                    float sdf = RoundedRectSdf(x + 0.5f, y + 0.5f, w * 0.5f, h * 0.5f, 91f, 51f, 18f) + wobble;

                    if (sdf > 0f)
                    {
                        px[y * w + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    if (sdf > -3.6f || (y < 9 && sdf > -7.0f))
                    {
                        px[y * w + x] = (Color32)sepiaInk;
                        continue;
                    }

                    float tY = (float)y / h;
                    Color col = tY > 0.72f ? fillTop : (tY < 0.22f ? fillBot : fillMid);
                    px[y * w + x] = (Color32)col;
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            return Save9SliceSprite(tex, assetPath, pixelsPerUnit: 100f, border: new Vector4(26f, 24f, 26f, 24f));
        }

        private static Sprite GenerateTactileButtonSprite(
            string assetPath,
            Color fillTop,
            Color fillMain,
            Color bevelDark,
            Color highlight)
        {
            const int w = 192;
            const int h = 128;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[w * h];

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float sdf = RoundedRectSdf(x + 0.5f, y + 0.5f, w * 0.5f, h * 0.5f, 89f, 57f, 22f);
                    if (sdf > 0f)
                    {
                        px[y * w + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    // Thick 6px black ink border
                    if (sdf > -6.5f)
                    {
                        px[y * w + x] = (Color32)InkBlack;
                        continue;
                    }

                    Color col;
                    // Tactile 3D darker bottom depth lip
                    if (y < 22)
                    {
                        col = bevelDark;
                    }
                    else if (y < 26)
                    {
                        col = Color.Lerp(bevelDark, InkBlack, 0.35f);
                    }
                    else if (y > h - 24 && x > 20 && x < w - 20)
                    {
                        // Hand-drawn glossy top highlight band
                        bool inGloss = y > h - 19 && y < h - 11 && x > 28 && x < w - 28;
                        col = inGloss ? highlight : fillTop;
                    }
                    else
                    {
                        float t = Mathf.Clamp01((y - 26f) / (h - 50f));
                        col = Color.Lerp(fillMain, fillTop, t * 0.65f);
                    }

                    px[y * w + x] = (Color32)col;
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            return Save9SliceSprite(tex, assetPath, pixelsPerUnit: 100f, border: new Vector4(30f, 30f, 30f, 30f));
        }

        private static Sprite GenerateProgressBarFrameSprite(string assetPath)
        {
            const int w = 192;
            const int h = 64;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[w * h];

            Color troughBg = new Color(0.14f, 0.08f, 0.05f, 1f);
            Color troughTopShadow = new Color(0.09f, 0.05f, 0.03f, 1f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float sdf = RoundedRectSdf(x + 0.5f, y + 0.5f, w * 0.5f, h * 0.5f, 90f, 26f, 16f);
                    if (sdf > 0f)
                    {
                        px[y * w + x] = new Color32(0, 0, 0, 0);
                    }
                    else if (sdf > -6f)
                    {
                        px[y * w + x] = (Color32)InkBlack;
                    }
                    else
                    {
                        px[y * w + x] = (Color32)(y > h - 16 ? troughTopShadow : troughBg);
                    }
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            return Save9SliceSprite(tex, assetPath, pixelsPerUnit: 100f, border: new Vector4(24f, 18f, 24f, 18f));
        }

        private static Sprite GenerateProgressBarFillSprite(string assetPath)
        {
            const int w = 128;
            const int h = 48;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[w * h];

            Color bright = Color.white;
            Color mid = new Color(0.90f, 0.90f, 0.90f, 1f);
            Color low = new Color(0.76f, 0.76f, 0.76f, 1f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float sdf = RoundedRectSdf(x + 0.5f, y + 0.5f, w * 0.5f, h * 0.5f, 60f, 20f, 12f);
                    if (sdf > 0f)
                    {
                        px[y * w + x] = new Color32(0, 0, 0, 0);
                    }
                    else if (y > h - 16)
                    {
                        px[y * w + x] = (Color32)bright;
                    }
                    else if (y < 12)
                    {
                        px[y * w + x] = (Color32)low;
                    }
                    else
                    {
                        px[y * w + x] = (Color32)mid;
                    }
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            return Save9SliceSprite(tex, assetPath, pixelsPerUnit: 100f, border: new Vector4(16f, 12f, 16f, 12f));
        }

        private static Sprite GenerateSlotExpandIcon(string assetPath)
        {
            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[size * size];
            Color slotBlue = new Color(0.24f, 0.74f, 0.92f, 1f);
            Color plusGold = new Color(1.00f, 0.84f, 0.22f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float c1 = RoundedRectSdf(p.x, p.y, 40f, 88f, 22f, 22f, 8f);
                    float c2 = RoundedRectSdf(p.x, p.y, 88f, 88f, 22f, 22f, 8f);
                    float c3 = RoundedRectSdf(p.x, p.y, 40f, 40f, 22f, 22f, 8f);
                    float c4 = RoundedRectSdf(p.x, p.y, 88f, 40f, 22f, 22f, 8f);
                    float sdf = Mathf.Min(Mathf.Min(c1, c2), Mathf.Min(c3, c4));

                    if (sdf > 0f) { px[y * size + x] = new Color32(0, 0, 0, 0); continue; }
                    if (sdf > -6f) { px[y * size + x] = (Color32)InkBlack; continue; }

                    bool isNewCell = c4 < 0f;
                    px[y * size + x] = (Color32)(isNewCell ? plusGold : slotBlue);
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            return Save9SliceSprite(tex, assetPath, pixelsPerUnit: 128f, border: Vector4.zero);
        }

        private static Sprite GenerateHeartShieldIcon(string assetPath)
        {
            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[size * size];
            Color emerald = new Color(0.22f, 0.78f, 0.36f, 1f);
            Color heartRed = new Color(0.94f, 0.26f, 0.28f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float shieldTop = RoundedRectSdf(p.x, p.y, 64f, 74f, 44f, 36f, 16f);
                    float shieldBot = Vector2.Distance(new Vector2((p.x - 64f) * 1.15f, p.y - 46f), Vector2.zero) - 36f;
                    float sdf = Mathf.Min(shieldTop, shieldBot);

                    if (sdf > 0f) { px[y * size + x] = new Color32(0, 0, 0, 0); continue; }
                    if (sdf > -7f) { px[y * size + x] = (Color32)InkBlack; continue; }

                    // Center comic heart emblem
                    float hL = Vector2.Distance(p, new Vector2(54f, 74f)) - 14f;
                    float hR = Vector2.Distance(p, new Vector2(74f, 74f)) - 14f;
                    float hB = Vector2.Distance(new Vector2((p.x - 64f) * 1.2f, p.y - 58f), Vector2.zero) - 16f;
                    float heart = Mathf.Min(hB, Mathf.Min(hL, hR));

                    Color col = emerald;
                    if (heart < 3.5f) col = heart > 0f ? InkBlack : heartRed;
                    px[y * size + x] = (Color32)col;
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            return Save9SliceSprite(tex, assetPath, pixelsPerUnit: 128f, border: Vector4.zero);
        }

        private static Sprite GenerateChaosBoltIcon(string assetPath)
        {
            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[size * size];
            Color purple = new Color(0.56f, 0.24f, 0.88f, 1f);
            Color boltGold = new Color(1.00f, 0.90f, 0.22f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float orb = Vector2.Distance(p, new Vector2(64f, 64f)) - 50f;
                    if (orb > 0f) { px[y * size + x] = new Color32(0, 0, 0, 0); continue; }
                    if (orb > -7f) { px[y * size + x] = (Color32)InkBlack; continue; }

                    // Jagged lightning bolt across the purple orb
                    float b1 = CapsuleSdf(p, new Vector2(74f, 102f), new Vector2(50f, 64f), 9f);
                    float b2 = CapsuleSdf(p, new Vector2(50f, 64f), new Vector2(78f, 64f), 8f);
                    float b3 = CapsuleSdf(p, new Vector2(78f, 64f), new Vector2(54f, 26f), 9f);
                    float bolt = Mathf.Min(b1, Mathf.Min(b2, b3));

                    Color col = purple;
                    if (bolt < 4f) col = bolt > 0f ? InkBlack : boltGold;
                    px[y * size + x] = (Color32)col;
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            return Save9SliceSprite(tex, assetPath, pixelsPerUnit: 128f, border: Vector4.zero);
        }

        private static Sprite GenerateSpeakerIcon(string assetPath, bool muted)
        {
            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[size * size];

            Color cream = new Color(1.00f, 0.973f, 0.906f, 1f);
            Color gold = new Color(1.00f, 0.824f, 0.298f, 1f);
            Color slashRed = new Color(0.95f, 0.28f, 0.24f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);

                    // Left speaker body rectangle + flared cone
                    float box = RoundedRectSdf(p.x, p.y, 34f, 64f, 14f, 16f, 5f);
                    float cone = 100f;
                    if (p.x >= 38f && p.x <= 68f)
                    {
                        float t = (p.x - 38f) / 30f;
                        float halfH = Mathf.Lerp(16f, 38f, t);
                        float dy = Mathf.Abs(p.y - 64f) - halfH;
                        float dx = Mathf.Max(38f - p.x, p.x - 68f);
                        cone = Mathf.Max(dx, dy);
                    }
                    else
                    {
                        // Smooth exterior distance for thick ink outline around cone edges
                        float eTop = CapsuleSdf(p, new Vector2(38f, 80f), new Vector2(68f, 102f), 2f);
                        float eBot = CapsuleSdf(p, new Vector2(38f, 48f), new Vector2(68f, 26f), 2f);
                        float eRight = CapsuleSdf(p, new Vector2(68f, 26f), new Vector2(68f, 102f), 2f);
                        cone = Mathf.Min(eTop, Mathf.Min(eBot, eRight));
                    }

                    float speaker = Mathf.Min(box, cone);

                    Color col = new Color(0f, 0f, 0f, 0f);
                    if (speaker <= 5.5f)
                    {
                        col = speaker <= 0f ? cream : InkBlack;
                    }

                    if (!muted)
                    {
                        // Two crisp curved sound wave arcs on the right side
                        float distFromMouth = Vector2.Distance(p, new Vector2(66f, 64f));
                        bool rightArcCone = p.x > 72f && Mathf.Abs(p.y - 64f) <= (p.x - 62f) * 1.15f;
                        if (rightArcCone)
                        {
                            float w1 = Mathf.Abs(distFromMouth - 24f) - 4.5f;
                            float w2 = Mathf.Abs(distFromMouth - 40f) - 4.5f;
                            float waveSdf = Mathf.Min(w1, w2);
                            if (waveSdf <= 3.5f)
                            {
                                col = waveSdf <= 0f ? gold : InkBlack;
                            }
                        }
                    }
                    else
                    {
                        // Bold red X cross on the right for unmistakably muted state
                        float x1 = CapsuleSdf(p, new Vector2(78f, 86f), new Vector2(110f, 42f), 5.5f);
                        float x2 = CapsuleSdf(p, new Vector2(78f, 42f), new Vector2(110f, 86f), 5.5f);
                        float xSdf = Mathf.Min(x1, x2);
                        if (xSdf <= 4f)
                        {
                            col = xSdf <= 0f ? slashRed : InkBlack;
                        }
                    }

                    px[y * size + x] = (Color32)col;
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            return Save9SliceSprite(tex, assetPath, pixelsPerUnit: 128f, border: Vector4.zero);
        }

        /// <summary>
        /// Generates a warm, full-portrait Indie Doodle parchment & oak-framed Kutsal Ağaç & Kuşhane
        /// (Sacred Tree & Aviary) sanctuary backdrop so the Main Hub is 100% independent of the combat lane.
        /// </summary>
        private static Sprite GenerateHubSanctuaryBackground(string assetPath)
        {
            const int w = 540;
            const int h = 960;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[w * h];

            Color skyTop = new Color(0.96f, 0.90f, 0.76f, 1f);
            Color skyMid = new Color(0.93f, 0.83f, 0.64f, 1f);
            Color skyLow = new Color(0.84f, 0.70f, 0.48f, 1f);
            Color sunRay = new Color(1.00f, 0.96f, 0.82f, 1f);

            Color meadowLight = new Color(0.50f, 0.67f, 0.30f, 1f);
            Color meadowDark = new Color(0.32f, 0.48f, 0.20f, 1f);

            Color barkMain = new Color(0.42f, 0.26f, 0.14f, 1f);
            Color barkDark = new Color(0.28f, 0.16f, 0.08f, 1f);
            Color barkHighlight = new Color(0.56f, 0.37f, 0.20f, 1f);
            Color amberVein = new Color(0.98f, 0.74f, 0.18f, 1f);

            Color leafBright = new Color(0.42f, 0.72f, 0.26f, 1f);
            Color leafMid = new Color(0.26f, 0.56f, 0.20f, 1f);
            Color leafDark = new Color(0.16f, 0.38f, 0.14f, 1f);

            Color oakFrame = new Color(0.26f, 0.15f, 0.09f, 1f);
            Color oakFrameLight = new Color(0.38f, 0.23f, 0.13f, 1f);
            Color perchWood = new Color(0.60f, 0.40f, 0.20f, 1f);
            Color lanternGlow = new Color(1.00f, 0.86f, 0.32f, 1f);

            Vector2 sunOrigin = new Vector2(w * 0.5f, h * 0.72f);

            Vector3[] canopyPuffs =
            {
                new Vector3(270f, 650f, 148f),
                new Vector3(145f, 600f, 118f),
                new Vector3(395f, 600f, 118f),
                new Vector3(95f, 520f, 88f),
                new Vector3(445f, 520f, 88f),
                new Vector3(205f, 715f, 96f),
                new Vector3(335f, 715f, 96f),
                new Vector3(270f, 560f, 115f)
            };

            Vector2[] lanterns =
            {
                new Vector2(118f, 452f),
                new Vector2(422f, 452f),
                new Vector2(182f, 488f),
                new Vector2(358f, 488f)
            };

            for (int y = 0; y < h; y++)
            {
                float ny = (float)y / h;
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);

                    Color col = ny > 0.45f
                        ? Color.Lerp(skyMid, skyTop, (ny - 0.45f) / 0.55f)
                        : Color.Lerp(skyLow, skyMid, ny / 0.45f);

                    float paperNoise = Mathf.PerlinNoise(x * 0.035f, y * 0.035f);
                    col = Color.Lerp(col, skyTop, (paperNoise - 0.5f) * 0.16f);

                    Vector2 fromSun = p - sunOrigin;
                    float rayAngle = Mathf.Atan2(fromSun.y, fromSun.x);
                    float rays = Mathf.Sin(rayAngle * 14f) * 0.5f + 0.5f;
                    float sunGlow = Mathf.Exp(-fromSun.magnitude / 380f);
                    col = Color.Lerp(col, sunRay, (rays * 0.14f + sunGlow * 0.30f));

                    float hillFar = 340f + Mathf.Sin(x * 0.011f + 0.5f) * 32f + Mathf.Cos(x * 0.022f) * 14f;
                    if (y < hillFar)
                    {
                        col = Color.Lerp(new Color(0.68f, 0.68f, 0.44f, 1f), new Color(0.56f, 0.60f, 0.36f, 1f), Mathf.Clamp01((hillFar - y) / 140f));
                    }

                    float mound = 295f + Mathf.Cos((x - 270f) * 0.009f) * 58f + Mathf.Sin(x * 0.04f) * 6f;
                    if (y < mound)
                    {
                        float moundEdge = mound - y;
                        col = moundEdge < 5.5f
                            ? InkBlack
                            : Color.Lerp(meadowLight, meadowDark, Mathf.Clamp01(moundEdge / 180f));
                    }

                    float trunkSway = Mathf.Sin(y * 0.012f) * 8f;
                    float trunkHalfW = y < 310f
                        ? Mathf.Lerp(108f, 54f, Mathf.Clamp01((y - 190f) / 120f))
                        : Mathf.Lerp(54f, 34f, Mathf.Clamp01((y - 310f) / 240f));
                    float trunkDist = (y >= 175f && y <= 575f)
                        ? (Mathf.Abs(p.x - (270f + trunkSway)) - trunkHalfW)
                        : 999f;

                    float branchL1 = CapsuleSdf(p, new Vector2(248f, 470f), new Vector2(105f, 530f), 19f);
                    float branchR1 = CapsuleSdf(p, new Vector2(292f, 470f), new Vector2(435f, 530f), 19f);
                    float branchL2 = CapsuleSdf(p, new Vector2(252f, 520f), new Vector2(158f, 588f), 15f);
                    float branchR2 = CapsuleSdf(p, new Vector2(288f, 520f), new Vector2(382f, 588f), 15f);
                    float rootL = CapsuleSdf(p, new Vector2(236f, 275f), new Vector2(142f, 226f), 22f);
                    float rootR = CapsuleSdf(p, new Vector2(304f, 275f), new Vector2(398f, 226f), 22f);

                    float woodSdf = Mathf.Min(
                        Mathf.Min(trunkDist, Mathf.Min(rootL, rootR)),
                        Mathf.Min(Mathf.Min(branchL1, branchR1), Mathf.Min(branchL2, branchR2)));

                    if (woodSdf <= 0f)
                    {
                        if (woodSdf > -5.5f)
                        {
                            col = InkBlack;
                        }
                        else
                        {
                            float barkStripe = Mathf.Sin((p.x - 270f) * 0.24f + Mathf.Sin(y * 0.04f) * 1.8f);
                            col = barkStripe > 0.35f ? barkHighlight : (barkStripe < -0.35f ? barkDark : barkMain);

                            float hollowDist = Vector2.Distance(new Vector2((p.x - 270f) * 1.15f, (p.y - 385f) * 0.85f), Vector2.zero);
                            if (hollowDist < 32f)
                            {
                                col = hollowDist > 26f ? InkBlack : Color.Lerp(amberVein, lanternGlow, 1f - hollowDist / 26f);
                            }
                        }
                    }

                    float canopySdf = 999f;
                    for (int c = 0; c < canopyPuffs.Length; c++)
                    {
                        Vector3 puff = canopyPuffs[c];
                        float angle = Mathf.Atan2(p.y - puff.y, p.x - puff.x);
                        float scallop = Mathf.Sin(angle * 9f + c) * 6.5f;
                        float d = Vector2.Distance(p, new Vector2(puff.x, puff.y)) - (puff.z + scallop);
                        if (d < canopySdf) canopySdf = d;
                    }

                    if (canopySdf <= 0f)
                    {
                        if (canopySdf > -5.5f)
                        {
                            col = InkBlack;
                        }
                        else
                        {
                            float leafTex = Mathf.Sin(p.x * 0.08f) * Mathf.Cos(p.y * 0.08f);
                            float shade = Mathf.Clamp01((p.y - 470f) / 290f);
                            col = shade > 0.58f
                                ? (leafTex > 0.1f ? leafBright : leafMid)
                                : (shade > 0.24f ? leafMid : leafDark);
                        }
                    }

                    float perchSdf = RoundedRectSdf(p.x, p.y, 270f, 326f, 178f, 11f, 6f);
                    if (perchSdf <= 0f)
                    {
                        col = perchSdf > -4.5f ? InkBlack : (p.y > 328f ? Color.Lerp(perchWood, sunRay, 0.25f) : perchWood);
                    }

                    for (int l = 0; l < lanterns.Length; l++)
                    {
                        Vector2 lp = lanterns[l];
                        if (Mathf.Abs(p.x - lp.x) < 2.2f && p.y > lp.y + 12f && p.y < lp.y + 48f)
                        {
                            col = InkBlack;
                        }

                        float ld = Vector2.Distance(p, lp);
                        if (ld < 36f && ld > 14f)
                        {
                            col = Color.Lerp(col, lanternGlow, (1f - (ld - 14f) / 22f) * 0.35f);
                        }
                        else if (ld <= 14f)
                        {
                            col = ld > 10.5f ? InkBlack : Color.Lerp(lanternGlow, Color.white, 1f - ld / 11f);
                        }
                    }

                    bool inBorder = x < 18 || x >= w - 18 || y < 14 || y >= h - 14;
                    if (inBorder)
                    {
                        bool innerEdge = x == 18 || x == 17 || x == w - 19 || x == w - 18 || y == 14 || y == 13 || y == h - 15 || y == h - 14;
                        float grain = Mathf.Sin(y * 0.14f + x * 0.08f);
                        col = innerEdge ? InkBlack : (grain > 0.2f ? oakFrameLight : oakFrame);
                    }

                    px[y * w + x] = (Color32)col;
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            return Save9SliceSprite(tex, assetPath, pixelsPerUnit: 100f, border: Vector4.zero);
        }

        private static Sprite Save9SliceSprite(Texture2D texture, string assetPath, float pixelsPerUnit, Vector4 border)
        {
            byte[] pngBytes = texture.EncodeToPNG();
            Object.DestroyImmediate(texture);

            string directory = Path.GetDirectoryName(assetPath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllBytes(assetPath, pngBytes);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);

            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = pixelsPerUnit;
                importer.spriteBorder = border;
                importer.filterMode = FilterMode.Bilinear;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static float RoundedRectSdf(float px, float py, float cx, float cy, float halfW, float halfH, float radius)
        {
            float qx = Mathf.Abs(px - cx) - (halfW - radius);
            float qy = Mathf.Abs(py - cy) - (halfH - radius);
            float outside = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f));
            float inside = Mathf.Min(Mathf.Max(qx, qy), 0f);
            return outside + inside - radius;
        }

        private static float CapsuleSdf(Vector2 p, Vector2 a, Vector2 b, float radius)
        {
            Vector2 pa = p - a;
            Vector2 ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(0.0001f, Vector2.Dot(ba, ba)));
            return (pa - ba * h).magnitude - radius;
        }
    }
}
