using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using I2.Loc;
using TMPro;
using UnityEngine;

namespace ArabicBF
{
    /// <summary>Developer tool (AR_DUMP=1): exports the game's I2 terms and font list to D:\BF8\ArabicBF\dump.</summary>
    internal class Dumper : MonoBehaviour
    {
        private IEnumerator Start()
        {
            yield return new WaitForSecondsRealtime(20f);
            string dir = Path.Combine(Path.GetDirectoryName(typeof(Plugin).Assembly.Location), "dump");
            Directory.CreateDirectory(dir);
            int i = 0;
            foreach (LanguageSourceData src in LocalizationManager.Sources)
            {
                File.WriteAllText(Path.Combine(dir, "source" + i + ".csv"), src.Export_CSV(null, ',', true, true), new UTF8Encoding(false));
                i++;
            }
            Plugin.Log.LogInfo("[Dump] done, sources=" + i);
        }
    }

    /// <summary>Test only: the game pauses when its window loses focus; keep the bot match running.</summary>
    [HarmonyLib.HarmonyPatch(typeof(UIManager), "OnApplicationFocus")]
    internal static class Patch_TestNoFocusPause
    {
        private static bool Prefix()
        {
            return Environment.GetEnvironmentVariable("AR_SHOT") != "2";
        }
    }

    /// <summary>Developer self-test (AR_TEST=1): switches to Arabic, opens menus and checks every visible text.</summary>
    internal class SelfTest : MonoBehaviour
    {
        private IEnumerator Start()
        {
            UIManager ui = null;
            while (ui == null || !(ui.GetMenu(UIMenuBase.MenuType.Lobby) is UIMenuLobby))
            {
                yield return new WaitForSecondsRealtime(1f);
                ui = Singleton<UIManager>.Instance;
            }
            yield return new WaitForSecondsRealtime(4f);
            Singleton<SettingsManager>.Instance.ChangeLanguage(Plugin.LanguageName);
            yield return new WaitForSecondsRealtime(1f);
            if (Environment.GetEnvironmentVariable("AR_SHOT") == "2")
            {
                // match screenshots (the Players8 auto-test plays the match and quits)
                string dir = Path.Combine(Path.GetDirectoryName(typeof(Plugin).Assembly.Location), "shots");
                Directory.CreateDirectory(dir);
                Application.runInBackground = true;
                for (int n = 0; n < 60; n++)
                {
                    yield return new WaitForSecondsRealtime(4f);
                    ScreenCapture.CaptureScreenshot(Path.Combine(dir, "match_" + n.ToString("00") + ".png"), 1);
                }
                yield break;
            }
            string opt = LocalizationManager.GetTranslation("ui_options");
            Plugin.Log.LogInfo("[ArTest] current=" + LocalizationManager.CurrentLanguage + " rtl=" + LocalizationManager.IsRight2Left +
                               " index=" + Singleton<SettingsManager>.Instance.GetCurrentLanguageIndex() + " ui_options=" + opt);
            int bad = 0;
            foreach (UIMenuBase.MenuType t in new[] { UIMenuBase.MenuType.Lobby, UIMenuBase.MenuType.MatchSettings, UIMenuBase.MenuType.Options, UIMenuBase.MenuType.Credits })
            {
                UIMenuBase m = ui.GetMenu(t);
                if (m == null) continue;
                try { ui.PushMenu(m); } catch (Exception e) { Plugin.Log.LogWarning("[ArTest] push " + t + ": " + e.Message); }
                yield return new WaitForSecondsRealtime(3.5f);
                if (t == UIMenuBase.MenuType.Options)
                {
                    UISliderButtonNoLocalization s = (m as UIMenuOptions).language;
                    Plugin.Log.LogInfo("[ArTest] language slider value=" + s.value + " max=" + s.maxValue + " shown=" + (s.text != null ? s.text.text : "-"));
                }
                bad += Scan(m.gameObject, t.ToString());
                if (Environment.GetEnvironmentVariable("AR_SHOT") == "1")
                {
                    string dir = Path.Combine(Path.GetDirectoryName(typeof(Plugin).Assembly.Location), "shots");
                    Directory.CreateDirectory(dir);
                    ScreenCapture.CaptureScreenshot(Path.Combine(dir, t + ".png"));
                    yield return new WaitForSecondsRealtime(1f);
                }
            }
            Plugin.Log.LogInfo("[ArTest] " + (bad == 0 && LocalizationManager.IsRight2Left ? "PASS" : "CHECK") + " missing glyph texts=" + bad);
            Application.Quit();
        }

        private static int Scan(GameObject root, string label)
        {
            int bad = 0, arabic = 0, latin = 0;
            StringBuilder latinList = new StringBuilder();
            foreach (TMP_Text txt in root.GetComponentsInChildren<TMP_Text>(false))
            {
                string s = txt.text;
                if (string.IsNullOrEmpty(s)) continue;
                bool hasAr = false, hasLatin = false, missing = false;
                foreach (char c in s)
                {
                    if (c >= 0x0600 && c <= 0x06FF || c >= 0xFB50 && c <= 0xFEFF) hasAr = true;
                    if (c >= 'A' && c <= 'Z' || c >= 'a' && c <= 'z') hasLatin = true;
                    if (c > 32 && txt.font != null && !txt.font.HasCharacter(c, true, true)) missing = true;
                }
                if (hasAr) arabic++;
                if (hasLatin && !hasAr) { latin++; latinList.Append("'" + s.Replace("\n", " ") + "' "); }
                if (missing) { bad++; Plugin.Log.LogWarning("[ArTest] missing glyphs in '" + s + "' font=" + txt.font.name); }
            }
            Plugin.Log.LogInfo("[ArTest] menu " + label + ": arabic=" + arabic + " latin-only=" + latin + " " + latinList);
            return bad;
        }
    }
}
