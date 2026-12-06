using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using Rewired;
using UnityEngine;

namespace Players8
{
    [BepInPlugin("com.local.boomerangfu.players8", "Players8", "1.1.0")]
    public class Plugin : BaseUnityPlugin
    {
        public const int VanillaMax = 6;
        internal static int MaxPlayers = 8;
        internal static ManualLogSource Log;

        private void Awake()
        {
            Log = Logger;
            ConfigEntry<int> cfg = Config.Bind("General", "MaxPlayers", 8,
                new ConfigDescription("Maximum number of players (humans + bots).",
                    new AcceptableValueRange<int>(6, 8)));
            MaxPlayers = Mathf.Clamp(cfg.Value, VanillaMax, 8);
            Harmony harmony = new Harmony("com.local.boomerangfu.players8");
            foreach (Type t in typeof(Plugin).Assembly.GetTypes())
            {
                if (t.GetCustomAttributes(typeof(HarmonyPatch), false).Length == 0)
                {
                    continue;
                }
                try
                {
                    harmony.CreateClassProcessor(t).Patch();
                }
                catch (Exception e)
                {
                    Log.LogError("Patch " + t.Name + " failed: " + e.Message);
                }
            }
            AutoTest.TryStart(gameObject);
            Log.LogInfo("Players8 loaded, MaxPlayers=" + MaxPlayers + ", Rewired ready=" + ReInput.isReady);
        }

        /// <summary>Grow a serialized array of components by cloning its last element next to it.</summary>
        internal static T[] Extend<T>(T[] arr, int size, string what) where T : Component
        {
            if (arr == null || arr.Length == 0 || arr.Length >= size)
            {
                return arr;
            }
            T[] result = new T[size];
            Array.Copy(arr, result, arr.Length);
            T template = arr[arr.Length - 1];
            Transform parent = template.transform.parent;
            int sibling = template.transform.GetSiblingIndex();
            bool wasActive = template.gameObject.activeSelf;
            for (int i = arr.Length; i < size; i++)
            {
                T clone = UnityEngine.Object.Instantiate(template, parent, false);
                clone.gameObject.name = template.gameObject.name.Replace("(Clone)", "") + "_P8_" + (i + 1);
                clone.transform.SetSiblingIndex(++sibling);
                clone.gameObject.SetActive(wasActive);
                result[i] = clone;
            }
            Log.LogInfo("Extended " + what + " from " + arr.Length + " to " + size);
            return result;
        }
    }

    // ---------------------------------------------------------------- Rewired: 8 input players
    [HarmonyPatch(typeof(InputManager_Base), "Awake")]
    internal static class Patch_RewiredAwake
    {
        private static void Prefix(InputManager_Base __instance)
        {
            try
            {
                Rewired.Data.UserData ud = __instance.userData;
                if (ud == null)
                {
                    return;
                }
                Plugin.Log.LogInfo("Rewired players in config: " + string.Join(", ", ud.GetPlayerNames()));
                int template = ud.playerCount - 1;
                // userData also contains the hidden "System" player, so we need MaxPlayers + 1 entries.
                int target = Plugin.MaxPlayers + (Array.IndexOf(ud.GetPlayerNames(), "System") >= 0 ? 1 : 0);
                while (ud.playerCount < target)
                {
                    ud.DuplicatePlayer(ud.playerCount - 1);
                }
                if (template + 1 != ud.playerCount)
                {
                    Plugin.Log.LogInfo("Rewired players now: " + string.Join(", ", ud.GetPlayerNames()) +
                                       " ids: " + string.Join(", ", ud.GetPlayerIds()));
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("Failed to add Rewired players: " + e);
            }
        }
    }

    // ---------------------------------------------------------------- Lobby slots
    [HarmonyPatch(typeof(UIMenuLobby), nameof(UIMenuLobby.Setup))]
    internal static class Patch_LobbySetup
    {
        private static void Prefix(UIMenuLobby __instance)
        {
            __instance.uiPlayers = Plugin.Extend(__instance.uiPlayers, Plugin.MaxPlayers, "lobby slots");
        }
    }

    [HarmonyPatch(typeof(UICharacterGridCell), nameof(UICharacterGridCell.SetupCharacter))]
    internal static class Patch_GridCellIcons
    {
        private static void Postfix(UICharacterGridCell __instance)
        {
            UIMenuLobby lobby = Singleton<UIManager>.Instance.GetMenu(UIMenuBase.MenuType.Lobby) as UIMenuLobby;
            if (lobby == null)
            {
                return;
            }
            for (int i = 0; i < Plugin.MaxPlayers; i++)
            {
                if (__instance.playerIconPool.ContainsKey(i))
                {
                    continue;
                }
                UICharacterGridPlayerIcon icon = UnityEngine.Object.Instantiate(lobby.characterGridPlayerIconPrefab, __instance.container, false);
                icon.SetPlayer(i, PlayerType.Human);
                __instance.playerIconPool.Add(icon.playerID, icon);
                icon.SetActive(false);
            }
        }
    }

    // ---------------------------------------------------------------- In-game HUD bars
    [HarmonyPatch(typeof(GameManager), nameof(GameManager.Setup))]
    internal static class Patch_GameManagerSetup
    {
        private static void Postfix(GameManager __instance)
        {
            int n = Plugin.MaxPlayers;
            __instance.powerupBars = Plugin.Extend(__instance.powerupBars, n, "powerup bars");
            for (int i = 0; i < __instance.powerupBars.Length; i++)
            {
                __instance.powerupBars[i].IsDisplayed = false;
            }
            __instance.hintBars = Plugin.Extend(__instance.hintBars, n, "hint bars");
            __instance.alertBars = Plugin.Extend(__instance.alertBars, n, "alert bars");
            __instance.healthBars = Plugin.Extend(__instance.healthBars, n, "health bars");
            __instance.decoyHealthBars = Plugin.Extend(__instance.decoyHealthBars, n, "decoy health bars");
        }
    }

    // ---------------------------------------------------------------- Round-end score rows / match-end podium
    [HarmonyPatch(typeof(UIMenuRoundEnd), nameof(UIMenuRoundEnd.Setup))]
    internal static class Patch_RoundEndSetup
    {
        private static void Prefix(UIMenuRoundEnd __instance)
        {
            __instance.uiScoreRows = Plugin.Extend(__instance.uiScoreRows, Plugin.MaxPlayers, "score rows");
        }
    }

    [HarmonyPatch(typeof(UIMenuMatchEnd), nameof(UIMenuMatchEnd.Init))]
    internal static class Patch_MatchEndSetup
    {
        private static void Prefix(UIMenuMatchEnd __instance)
        {
            __instance.uiPlayers = Plugin.Extend(__instance.uiPlayers, Plugin.MaxPlayers, "match-end players");
        }
    }

    // ---------------------------------------------------------------- Levels: allow 8 and add spawn points
    [HarmonyPatch(typeof(LevelManager), nameof(LevelManager.BuildMatchPlaylist))]
    internal static class Patch_Playlist
    {
        private static void Prefix(LevelManager __instance)
        {
            if (__instance.levelAssets == null)
            {
                return;
            }
            foreach (LevelAsset la in __instance.levelAssets)
            {
                if (la != null && la.maxPlayers >= Plugin.VanillaMax && la.maxPlayers < Plugin.MaxPlayers)
                {
                    la.maxPlayers = Plugin.MaxPlayers;
                }
            }
        }
    }

    [HarmonyPatch(typeof(Level), nameof(Level.Init))]
    internal static class Patch_LevelInit
    {
        private static void Prefix(Level __instance)
        {
            try
            {
                int needed = Singleton<GameManager>.Instance.players.Count;
                List<Transform> spawns = __instance.playerSpawnPoints;
                if (spawns == null || spawns.Count == 0 || spawns.Count >= needed)
                {
                    return;
                }
                float z = spawns[0].position.z;
                List<Vector2> extra = ComputeExtraSpawns(__instance, needed, false);
                foreach (Vector2 best in extra)
                {
                    GameObject go = new GameObject("P8_SpawnPoint_" + (spawns.Count + 1));
                    go.transform.SetParent(__instance.transform, true);
                    go.transform.position = new Vector3(best.x, best.y, z);
                    spawns.Add(go.transform);
                }
                Plugin.Log.LogInfo("Added " + extra.Count + " spawn points to " + __instance.name);
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("Spawn point patch failed: " + e);
            }
        }

        /// <summary>
        /// Picks safe extra spawn points. The original spawn points define the playable area: new points must stay
        /// inside their bounding box and be reachable from one of them in a straight line over floor without walls.
        /// legacy = the v1.0.0 method (only used by the spawn self-test for comparison).
        /// </summary>
        internal static List<Vector2> ComputeExtraSpawns(Level level, int needed, bool legacy)
        {
            List<Transform> spawns = level.playerSpawnPoints;
            List<Vector2> result = new List<Vector2>();
            Physics2D.SyncTransforms();
            LevelManager lm = Singleton<LevelManager>.Instance;
            int obstacleMask = LayerMask.GetMask("Obstacle");

            List<Vector2> originals = new List<Vector2>();
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
            Vector2 max = new Vector2(float.MinValue, float.MinValue);
            foreach (Transform t in spawns)
            {
                originals.Add(t.position);
                min = Vector2.Min(min, t.position);
                max = Vector2.Max(max, t.position);
            }
            // note: LevelManager.levelBoundary still holds the PREVIOUS map's box while Level.Init runs,
            // so the bounds check uses this level's own box instead.
            BoxCollider2D box = level.box;
            bool useBox = !legacy && box != null && originals.TrueForAll(p => InBox(box, p, 0f));

            List<Vector2> candidates = new List<Vector2>();
            for (int i = 0; i < originals.Count; i++)
            {
                for (int j = i + 1; j < originals.Count; j++)
                {
                    candidates.Add((originals[i] + originals[j]) * 0.5f);
                }
            }
            foreach (Transform t in level.discSpawnPoints)
            {
                if (t != null)
                {
                    candidates.Add(t.position);
                }
            }
            for (int i = 0; i < 120; i++)
            {
                candidates.Add(legacy && i < 60 ? lm.GetRandomPointInLevelBounds()
                    : new Vector2(UnityEngine.Random.Range(min.x, max.x), UnityEngine.Random.Range(min.y, max.y)));
            }
            if (!legacy)
            {
                candidates.RemoveAll(c => c.x < min.x - 0.5f || c.x > max.x + 0.5f || c.y < min.y - 0.5f || c.y > max.y + 0.5f ||
                                          (useBox && !InBox(box, c, 1f)) || !IsReachable(lm, c, originals, obstacleMask));
            }

            List<Vector2> taken = new List<Vector2>(originals);
            int count = spawns.Count;
            while (count < needed)
            {
                Vector2 best = Vector2.zero;
                float bestScore = -1f;
                foreach (Vector2 c in candidates)
                {
                    if (!lm.IsPointOnSolidGround(c, 0.7f) || lm.IsPositionTouchingHazard(c, 1f) ||
                        Physics2D.OverlapCircle(c, 0.7f, obstacleMask) != null)
                    {
                        continue;
                    }
                    float minDist = float.MaxValue;
                    foreach (Vector2 p in taken)
                    {
                        minDist = Mathf.Min(minDist, (p - c).sqrMagnitude);
                    }
                    if (minDist > bestScore)
                    {
                        bestScore = minDist;
                        best = c;
                    }
                }
                if (bestScore < 0f)
                {
                    // nothing safe found: a step from an original spawn point towards the middle of the map
                    Vector2 from = originals[result.Count % originals.Count];
                    best = Vector2.MoveTowards(from, (min + max) * 0.5f, 1.5f);
                    Plugin.Log.LogWarning("No safe extra spawn point found; using offset spawn");
                }
                result.Add(best);
                taken.Add(best);
                count++;
            }
            return result;
        }

        /// <summary>True if p is inside the level box, at least margin units from its edge (same maths as LevelManager.IsInBounds).</summary>
        internal static bool InBox(BoxCollider2D box, Vector2 p, float margin)
        {
            Vector2 local = (Vector2)box.transform.InverseTransformPoint(p) - box.offset;
            float hx = box.size.x * 0.5f - margin;
            float hy = box.size.y * 0.5f - margin;
            return local.x < hx && local.x > -hx && local.y < hy && local.y > -hy;
        }

        /// <summary>True if some original spawn point can walk to c in a straight line: no wall in between and floor all the way.</summary>
        internal static bool IsReachable(LevelManager lm, Vector2 c, List<Vector2> originals, int obstacleMask)
        {
            foreach (Vector2 o in originals)
            {
                if (Physics2D.Linecast(o, c, obstacleMask).collider != null)
                {
                    continue;
                }
                float dist = Vector2.Distance(o, c);
                int steps = Mathf.Max(1, Mathf.CeilToInt(dist / 0.5f));
                bool floor = true;
                for (int s = 1; s <= steps && floor; s++)
                {
                    floor = !lm.IsPointOnHazard(Vector2.Lerp(o, c, (float)s / steps));
                }
                if (floor)
                {
                    return true;
                }
            }
            return false;
        }
    }

    // Golden boomerang goal time for 7-8 players (vanilla falls back to the 2-player value).
    [HarmonyPatch(typeof(SettingsManager), nameof(SettingsManager.SetupGoldenDisc))]
    internal static class Patch_GoldenDisc
    {
        private static void Postfix(SettingsManager __instance)
        {
            int count = Singleton<GameManager>.Instance.players.Count;
            if (count > Plugin.VanillaMax && __instance.GetVictoryCondition == VictoryCondition.Survival)
            {
                __instance.goalTimeStart = 9f - (count - Plugin.VanillaMax) * 0.5f;
            }
        }
    }
}
