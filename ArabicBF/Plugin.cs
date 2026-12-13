using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using I2.Loc;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;

namespace ArabicBF
{
    /// <summary>
    /// Adds Arabic ("العربية") as a full game language: all menu / settings / in-game texts from ar.tsv,
    /// an Arabic font (from Windows) as a fallback for the game's fonts, and right-to-left shaping via I2 Localization.
    /// </summary>
    [BepInPlugin("com.local.boomerangfu.arabic", "ArabicBF", "1.0.0")]
    public class Plugin : BaseUnityPlugin
    {
        internal const string LanguageName = "Arabic";
        internal const string LanguageCode = "ar";
        internal const int ArabicIndex = 19; // the game knows languages 0..18

        internal static ManualLogSource Log;
        internal static ConfigEntry<string> FontFiles;
        internal static Font MarkerFont;
        internal static string FontPath;
        internal static TMP_FontAsset ArabicFont;

        private static readonly Dictionary<string, string> translations = new Dictionary<string, string>();
        private static bool languageAdded;
        private static bool materialCopied;

        private void Awake()
        {
            Log = Logger;
            FontFiles = Config.Bind("Font", "FontFiles", "segoeuib.ttf;tahomabd.ttf;arialbd.ttf;arial.ttf",
                "Arabic font files to try, in order (a full path, a file next to the DLL, or a name in C:\\Windows\\Fonts).");

            LoadTranslations();
            new Harmony("com.local.boomerangfu.arabic").PatchAll(typeof(Plugin).Assembly);
            CreateFont();
            EnsureLanguage();
            SceneManager.sceneLoaded += (s, m) => AttachFallbacks();
            if (Environment.GetEnvironmentVariable("AR_NOLINES") != "1")
            {
                RtlLines.Install();
            }

            if (Environment.GetEnvironmentVariable("AR_DUMP") == "1")
            {
                gameObject.AddComponent<Dumper>();
            }
            if (Environment.GetEnvironmentVariable("AR_TEST") == "1")
            {
                gameObject.AddComponent<SelfTest>();
            }
            Log.LogInfo("ArabicBF loaded: " + translations.Count + " translations, font=" + (ArabicFont != null ? Path.GetFileName(FontPath) : "NONE"));
        }

        private void LoadTranslations()
        {
            string file = Path.Combine(Path.GetDirectoryName(Info.Location), "ar.tsv");
            if (!File.Exists(file))
            {
                Log.LogError("ar.tsv not found next to the DLL: " + file);
                return;
            }
            foreach (string raw in File.ReadAllLines(file, Encoding.UTF8))
            {
                int tab = raw.IndexOf('\t');
                if (tab <= 0)
                {
                    continue;
                }
                translations[raw.Substring(0, tab).Trim()] = raw.Substring(tab + 1).Replace("\\n", "\n");
            }
        }

        /// <summary>Adds the Arabic column to every I2 language source (safe to call many times).</summary>
        internal static void EnsureLanguage()
        {
            if (languageAdded)
            {
                return;
            }
            try
            {
                LocalizationManager.InitializeIfNeeded();
                if (LocalizationManager.Sources.Count == 0)
                {
                    return;
                }
                int filled = 0, total = 0;
                foreach (LanguageSourceData src in LocalizationManager.Sources)
                {
                    int en = src.GetLanguageIndex("English", true, false);
                    src.AddLanguage(LanguageName, LanguageCode);
                    int ar = src.GetLanguageIndex(LanguageName, false, false);
                    if (ar < 0)
                    {
                        continue;
                    }
                    src.mLanguages[ar].Flags = 0; // loaded and enabled
                    foreach (TermData term in src.mTerms)
                    {
                        total++;
                        string t;
                        if (translations.TryGetValue(term.Term, out t))
                        {
                            filled++;
                        }
                        else
                        {
                            t = en >= 0 && term.Languages.Length > en ? term.Languages[en] : null; // names, credits, fan credits
                        }
                        term.Languages[ar] = t;
                    }
                    src.UpdateDictionary(true);
                }
                languageAdded = true;
                Log.LogInfo("Arabic language added: " + filled + "/" + total + " terms translated");
            }
            catch (Exception e)
            {
                Log.LogError("EnsureLanguage failed: " + e);
            }
        }

        private void CreateFont()
        {
            string dllDir = Path.GetDirectoryName(Info.Location);
            string winFonts = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Fonts");
            foreach (string name in FontFiles.Value.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string n = name.Trim();
                foreach (string candidate in new[] { n, Path.Combine(dllDir, n), Path.Combine(winFonts, n) })
                {
                    if (File.Exists(candidate) && FontEngine.LoadFontFace(candidate, 90) == FontEngineError.Success)
                    {
                        FontPath = candidate;
                        break;
                    }
                }
                if (FontPath != null)
                {
                    break;
                }
            }
            if (FontPath == null)
            {
                Log.LogError("No Arabic font file found; Arabic text will show as boxes.");
                return;
            }
            try
            {
                // TMP can only build font assets from a Font object; a marker Font is redirected to the file (Patch_LoadFontFace)
                MarkerFont = Font.CreateDynamicFontFromOSFont("Arial", 90);
                MarkerFont.name = "ArabicBF " + Path.GetFileNameWithoutExtension(FontPath);
                ArabicFont = TMP_FontAsset.CreateFontAsset(MarkerFont, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024,
                    AtlasPopulationMode.Dynamic, true);
                if (ArabicFont == null)
                {
                    Log.LogError("Could not create the Arabic TMP font from " + FontPath);
                    return;
                }
                ArabicFont.name = "ArabicBF SDF";
                UnityEngine.Object.DontDestroyOnLoad(ArabicFont);
                UnityEngine.Object.DontDestroyOnLoad(MarkerFont);
                AttachFallbacks();
            }
            catch (Exception e)
            {
                Log.LogError("CreateFont failed: " + e);
            }
        }

        /// <summary>Adds the Arabic font as a fallback to every TMP font (characters missing in the game fonts come from it).</summary>
        internal static void AttachFallbacks()
        {
            if (ArabicFont == null)
            {
                return;
            }
            try
            {
                TMP_FontAsset[] all = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
                EnsureMaterial(all);
                if (ArabicFont.material == null)
                {
                    return; // never attach a font without material: TMP would throw while drawing every text
                }
                foreach (TMP_FontAsset fa in all)
                {
                    if (fa == null || fa == ArabicFont)
                    {
                        continue;
                    }
                    if (fa.fallbackFontAssetTable == null)
                    {
                        fa.fallbackFontAssetTable = new List<TMP_FontAsset>();
                    }
                    if (!fa.fallbackFontAssetTable.Contains(ArabicFont))
                    {
                        fa.fallbackFontAssetTable.Add(ArabicFont);
                    }
                }
            }
            catch (Exception e)
            {
                Log.LogWarning("AttachFallbacks: " + e.Message);
            }
        }

        /// <summary>Gives the Arabic font a usable material, copied from a game SDF font when TMP could not create one.</summary>
        private static void EnsureMaterial(TMP_FontAsset[] all)
        {
            Material m = ArabicFont.material;
            if (materialCopied || m != null && m.shader != null && m.shader.isSupported)
            {
                return;
            }
            foreach (TMP_FontAsset fa in all)
            {
                if (fa == null || fa == ArabicFont || fa.material == null || fa.material.shader == null || !fa.material.shader.name.Contains("Distance Field"))
                {
                    continue;
                }
                Material copy = new Material(fa.material);
                copy.name = "ArabicBF SDF Material";
                copy.SetTexture(ShaderUtilities.ID_MainTex, ArabicFont.atlasTexture);
                copy.SetFloat(ShaderUtilities.ID_TextureWidth, ArabicFont.atlasWidth);
                copy.SetFloat(ShaderUtilities.ID_TextureHeight, ArabicFont.atlasHeight);
                copy.SetFloat(ShaderUtilities.ID_GradientScale, ArabicFont.atlasPadding + 1);
                copy.SetFloat(ShaderUtilities.ID_WeightNormal, ArabicFont.normalStyle);
                copy.SetFloat(ShaderUtilities.ID_WeightBold, ArabicFont.boldStyle);
                ArabicFont.material = copy;
                materialCopied = true;
                UnityEngine.Object.DontDestroyOnLoad(copy);
                Log.LogInfo("Arabic font material copied from " + fa.name + (m == null ? " (TMP made none)" : " (shader unsupported)"));
                return;
            }
        }

        internal static string Shape(string s)
        {
            return LocalizationManager.ApplyRTLfix(s, 0, true);
        }
    }

    // ------------------------------------------------------------------ font file redirect

    [HarmonyPatch(typeof(FontEngine), nameof(FontEngine.LoadFontFace), new[] { typeof(Font), typeof(int) })]
    internal static class Patch_LoadFontFace
    {
        private static bool Prefix(Font font, int pointSize, ref FontEngineError __result)
        {
            if (Plugin.MarkerFont != null && font == Plugin.MarkerFont)
            {
                __result = FontEngine.LoadFontFace(Plugin.FontPath, pointSize);
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(FontEngine), nameof(FontEngine.LoadFontFace), new[] { typeof(Font) })]
    internal static class Patch_LoadFontFace1
    {
        private static bool Prefix(Font font, ref FontEngineError __result)
        {
            if (Plugin.MarkerFont != null && font == Plugin.MarkerFont)
            {
                __result = FontEngine.LoadFontFace(Plugin.FontPath);
                return false;
            }
            return true;
        }
    }

    // ------------------------------------------------------------------ language list

    [HarmonyPatch(typeof(SettingsManager), nameof(SettingsManager.ChangeLanguage))]
    internal static class Patch_ChangeLanguage
    {
        private static void Prefix()
        {
            Plugin.EnsureLanguage();
            Plugin.AttachFallbacks();
        }
    }

    [HarmonyPatch(typeof(SettingsManager), nameof(SettingsManager.GetLanguageString))]
    internal static class Patch_GetLanguageString
    {
        private static void Postfix(int value, ref string __result)
        {
            if (value == Plugin.ArabicIndex)
            {
                __result = Plugin.LanguageName;
            }
        }
    }

    [HarmonyPatch(typeof(SettingsManager), nameof(SettingsManager.GetCurrentLanguageIndex))]
    internal static class Patch_GetCurrentLanguageIndex
    {
        private static void Postfix(ref int __result)
        {
            if (LocalizationManager.CurrentLanguage == Plugin.LanguageName)
            {
                __result = Plugin.ArabicIndex;
            }
        }
    }

    [HarmonyPatch(typeof(UIMenuOptions), nameof(UIMenuOptions.OnEnable))]
    internal static class Patch_OptionsOnEnable
    {
        private static void Prefix(UIMenuOptions __instance)
        {
            UISliderButtonNoLocalization slider = __instance.language;
            if (slider == null || slider.rawStringMap == null)
            {
                return;
            }
            if (slider.rawStringMap.Length <= Plugin.ArabicIndex)
            {
                string[] map = new string[Plugin.ArabicIndex + 1];
                for (int i = 0; i < map.Length; i++)
                {
                    map[i] = i < slider.rawStringMap.Length ? slider.rawStringMap[i] : "English";
                }
                map[Plugin.ArabicIndex] = Plugin.Shape("العربية");
                slider.rawStringMap = map;
            }
            if (slider.maxValue < Plugin.ArabicIndex)
            {
                slider.maxValue = Plugin.ArabicIndex;
            }
        }
    }
}

namespace ArabicBF
{
    /// <summary>English names / credits have no Arabic letters: leave them as they are (I2 would reverse multi-line Latin text).</summary>
    [HarmonyPatch(typeof(LocalizationManager), nameof(LocalizationManager.ApplyRTLfix), new[] { typeof(string), typeof(int), typeof(bool) })]
    internal static class Patch_ApplyRTLfix
    {
        private static bool Prefix(string line, ref string __result)
        {
            if (string.IsNullOrEmpty(line))
            {
                return true;
            }
            foreach (char c in line)
            {
                if (c >= '\u0600' && c <= '\u06FF')
                {
                    return true;
                }
            }
            __result = line;
            return false;
        }
    }

    /// <summary>The language row shows a translator credit for each language; give Arabic one instead of the "Helper text" placeholder.</summary>
    [HarmonyPatch(typeof(UIHelperText), nameof(UIHelperText.SetValue))]
    internal static class Patch_HelperText
    {
        private static bool Prefix(UIHelperText __instance)
        {
            UISliderButton slider = __instance.GetComponent<UISliderButton>();
            if (slider == null || !(slider is UISliderButtonNoLocalization) || slider.value != Plugin.ArabicIndex ||
                __instance.strings == null || __instance.strings.Length > Plugin.ArabicIndex || __instance.helperTarget == null)
            {
                return true;
            }
            TMPro.TextMeshProUGUI t = __instance.helperTarget.GetComponent<TMPro.TextMeshProUGUI>();
            if (t != null)
            {
                t.text = Plugin.Shape("تعريب غير رسمي (مود)");
            }
            return false;
        }
    }
}

namespace ArabicBF
{
    /// <summary>Some game strings (round titles) are set up to skip the Arabic fix; in Arabic always shape and order them.</summary>
    [HarmonyPatch(typeof(LocalizedString), nameof(LocalizedString.ToString))]
    internal static class Patch_LocalizedStringToString
    {
        private static bool Prefix(ref LocalizedString __instance, ref string __result)
        {
            if (!LocalizationManager.IsRight2Left || !__instance.mRTL_IgnoreArabicFix)
            {
                return true;
            }
            string translation = LocalizationManager.GetTranslation(__instance.mTerm, true, __instance.mRTL_MaxLineLength, !__instance.mRTL_ConvertNumbers, true);
            LocalizationManager.ApplyLocalizationParams(ref translation, !__instance.m_DontLocalizeParameters);
            __result = translation;
            return false;
        }
    }
}

namespace ArabicBF
{
    /// <summary>Round titles (Ready / Go / Hide and Seek titles) can reach the screen without the Arabic fix: shape them here.</summary>
    [HarmonyPatch(typeof(UIMenuRoundTitles), "ShowString")]
    internal static class Patch_RoundTitles
    {
        private static void Postfix(UIMenuRoundTitles __instance)
        {
            if (LocalizationManager.IsRight2Left && __instance.titleText != null)
            {
                string t = __instance.titleText.text;
                // the text is already shaped and put in visual order by I2; TMP's own RTL mode would flip it back
                if (RtlLines.HasArabic(t))
                {
                    __instance.titleText.isRightToLeftText = false;
                }
                if (RtlLines.NeedsShaping(t))
                {
                    __instance.titleText.text = Plugin.Shape(t);
                }
            }
        }
    }

    /// <summary>
    /// I2 hands TMP the Arabic text already reversed, so when TMP wraps it the lines come out bottom-to-top.
    /// After TMP builds a text with Arabic and several lines, move the lines so the first line is on top again.
    /// </summary>
    internal static class RtlLines
    {
        internal static void Install()
        {
            TMPro_EventManager.TEXT_CHANGED_EVENT.Add(OnTextChanged);
        }

        internal static bool HasArabic(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            foreach (char c in s)
            {
                if (c >= '\u0600' && c <= '\u06FF' || c >= '\uFB50' && c <= '\uFEFF') return true;
            }
            return false;
        }

        /// <summary>True for Arabic letters that were never shaped (no presentation forms at all).</summary>
        internal static bool NeedsShaping(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            bool basic = false;
            foreach (char c in s)
            {
                if (c >= '\uFB50' && c <= '\uFEFF') return false;
                if (c >= '\u0621' && c <= '\u064A') basic = true;
            }
            return basic;
        }

        private static readonly HashSet<int> hooked = new HashSet<int>();

        // TEXT_CHANGED fires after TMP uploads the mesh; changing the mesh there freezes the game, so it is only used
        // to find texts and hook their OnPreRenderText, which runs right before the upload (safe to edit vertices).
        private static void OnTextChanged(UnityEngine.Object obj)
        {
            TMP_Text text = obj as TMP_Text;
            if (text == null || !hooked.Add(text.GetInstanceID())) return;
            text.OnPreRenderText += FixLines;
        }

        private static void FixLines(TMP_TextInfo info)
        {
            if (!LocalizationManager.IsRight2Left || info == null || info.lineCount < 2) return;
            try
            {
                TMP_Text text = info.textComponent;
                if (text == null || text.isRightToLeftText || !HasArabic(text.text) || text.text.IndexOf('\n') >= 0) return; // explicit breaks are already in order
                int n = info.lineCount;
                float[] baselines = new float[n];
                for (int i = 0; i < n; i++) baselines[i] = info.lineInfo[i].baseline;
                for (int i = 0; i < n; i++)
                {
                    float dy = baselines[n - 1 - i] - baselines[i];
                    if (Mathf.Abs(dy) < 0.001f) continue;
                    TMP_LineInfo line = info.lineInfo[i];
                    for (int c = line.firstCharacterIndex; c <= line.lastCharacterIndex && c < info.characterCount; c++)
                    {
                        TMP_CharacterInfo ch = info.characterInfo[c];
                        if (!ch.isVisible) continue;
                        Vector3[] v = info.meshInfo[ch.materialReferenceIndex].vertices;
                        int vi = ch.vertexIndex;
                        for (int k = 0; k < 4; k++) v[vi + k].y += dy;
                    }
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("RtlLines: " + e.Message);
            }
        }
    }
}
