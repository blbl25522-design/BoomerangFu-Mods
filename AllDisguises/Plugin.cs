using System;
using System.Collections;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace AllDisguises
{
    /// <summary>
    /// Hide and Seek: when a hider changes disguise (attack button), cycle through every object shape the game has,
    /// not only the objects of the current map. The first disguise still comes from the map, so hiders blend in.
    /// </summary>
    [BepInPlugin("com.local.boomerangfu.alldisguises", "AllDisguises", "1.0.0")]
    public class Plugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log;
        internal static ConfigEntry<bool> Enabled;
        internal static ConfigEntry<bool> RandomFirst;

        private void Awake()
        {
            Log = Logger;
            Enabled = Config.Bind("General", "Enabled", true,
                "Changing disguise cycles through all object shapes, even ones that are not on the current map.");
            RandomFirst = Config.Bind("General", "AnyShapeAtStart", false,
                "Also the first disguise can be any shape (false = the first disguise matches an object of the map).");
            new Harmony("com.local.boomerangfu.alldisguises").PatchAll(typeof(Plugin).Assembly);
            if (Environment.GetEnvironmentVariable("ADG_TEST") == "1")
            {
                gameObject.AddComponent<SelfTest>();
            }
            Log.LogInfo("AllDisguises loaded (enabled=" + Enabled.Value + ")");
        }

        /// <summary>Every shape the player prefab has (index 0 is skipped by the game as well when it picks a random one).</summary>
        internal static Player.DisguiseType[] AllTypes(Player p)
        {
            List<Player.DisguiseType> list = new List<Player.DisguiseType>();
            foreach (Player.Disguise d in p.disguises)
            {
                if (d != null && d.gameObject != null && d.type != Player.DisguiseType.None && !list.Contains(d.type))
                {
                    list.Add(d.type);
                }
            }
            return list.ToArray();
        }
    }

    /// <summary>The game only switches to shapes listed in level.availableDisguiseTypes: widen the list for the switch.</summary>
    [HarmonyPatch(typeof(Player), "SwitchDisguise")]
    internal static class Patch_SwitchDisguise
    {
        private static void Prefix(Player __instance, out Player.DisguiseType[] __state)
        {
            __state = null;
            Level level = Singleton<LevelManager>.Instance != null ? Singleton<LevelManager>.Instance.level : null;
            if (!Plugin.Enabled.Value || level == null || __instance.disguises == null)
            {
                return;
            }
            __state = level.availableDisguiseTypes;
            level.availableDisguiseTypes = Plugin.AllTypes(__instance);
        }

        private static void Postfix(Player.DisguiseType[] __state)
        {
            Level level = Singleton<LevelManager>.Instance != null ? Singleton<LevelManager>.Instance.level : null;
            if (__state != null && level != null)
            {
                level.availableDisguiseTypes = __state;
            }
        }
    }

    /// <summary>Optional: the first disguise can be any shape too.</summary>
    [HarmonyPatch(typeof(Player), nameof(Player.IsDisguised), MethodType.Setter)]
    internal static class Patch_FirstDisguise
    {
        private static void Prefix(Player __instance, bool value, out Player.DisguiseType[] __state)
        {
            __state = null;
            Level level = Singleton<LevelManager>.Instance != null ? Singleton<LevelManager>.Instance.level : null;
            if (!value || !Plugin.Enabled.Value || !Plugin.RandomFirst.Value || level == null || __instance.disguises == null || __instance.IsDisguised)
            {
                return;
            }
            // no "nearest object" match outside the map list -> the game picks randomly from the (widened) list
            __state = level.availableDisguiseTypes;
            Player.DisguiseType[] all = Plugin.AllTypes(__instance);
            level.availableDisguiseTypes = new[] { all[UnityEngine.Random.Range(0, all.Length)] };
        }

        private static void Postfix(Player.DisguiseType[] __state)
        {
            Level level = Singleton<LevelManager>.Instance != null ? Singleton<LevelManager>.Instance.level : null;
            if (__state != null && level != null)
            {
                level.availableDisguiseTypes = __state;
            }
        }
    }

    /// <summary>Developer test (ADG_TEST=1, together with HideSeekPlus HSP_AUTOTEST=1 which starts a Hide and Seek match).</summary>
    internal class SelfTest : MonoBehaviour
    {
        private IEnumerator Start()
        {
            for (int t = 0; t < 400; t++)
            {
                yield return new WaitForSecondsRealtime(1f);
                GameManager gm = Singleton<GameManager>.Instance;
                if (gm == null || gm.gameState != GameManager.GameState.Playing || Singleton<LevelManager>.Instance.level == null)
                {
                    continue;
                }
                Player hider = null;
                foreach (Player p in gm.players)
                {
                    if (p != null && p.IsHider && p.IsDisguised && p.actorState == Actor.ActorState.Alive)
                    {
                        hider = p;
                        break;
                    }
                }
                if (hider == null)
                {
                    continue;
                }
                Level level = Singleton<LevelManager>.Instance.level;
                Player.DisguiseType[] all = Plugin.AllTypes(hider);
                string mapTypes = string.Join(",", level.availableDisguiseTypes);
                HashSet<Player.DisguiseType> seen = new HashSet<Player.DisguiseType>();
                var switchMethod = AccessTools.Method(typeof(Player), "SwitchDisguise");
                for (int i = 0; i < all.Length + 2; i++)
                {
                    switchMethod.Invoke(hider, null);
                    foreach (Player.Disguise d in hider.disguises)
                    {
                        if (d.gameObject != null && d.gameObject.activeSelf)
                        {
                            seen.Add(d.type);
                        }
                    }
                }
                bool restored = string.Join(",", level.availableDisguiseTypes) == mapTypes;
                bool pass = seen.Count >= all.Length && restored;
                Plugin.Log.LogInfo("[ADGTest] map=" + level.name + " map shapes=" + level.availableDisguiseTypes.Length + " (" + mapTypes + ")");
                Plugin.Log.LogInfo("[ADGTest] all shapes=" + all.Length + " seen while switching=" + seen.Count + " (" + string.Join(",", seen) + ")");
                Plugin.Log.LogInfo("[ADGTest] " + (pass ? "PASS" : "FAIL") + " restored map list=" + restored);
                yield return new WaitForSecondsRealtime(2f);
                Application.Quit();
                yield break;
            }
            Plugin.Log.LogWarning("[ADGTest] no disguised hider found");
            Application.Quit();
        }
    }
}
