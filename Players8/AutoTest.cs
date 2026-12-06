using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Players8
{
    /// <summary>
    /// Developer self-test, only active when the environment variable P8_AUTOTEST=1 is set.
    /// Fills the lobby with 8 bots, starts a deathmatch and logs the match state.
    /// </summary>
    internal class AutoTest : MonoBehaviour
    {
        internal static void TryStart(GameObject host)
        {
            if (Environment.GetEnvironmentVariable("P8_SPAWNTEST") == "1")
            {
                host.AddComponent<SpawnTest>();
            }
            else if (Environment.GetEnvironmentVariable("P8_AUTOTEST") == "1")
            {
                host.AddComponent<AutoTest>();
            }
        }

        private IEnumerator Start()
        {
            Plugin.Log.LogInfo("[AutoTest] waiting for lobby");
            UIMenuLobby lobby = null;
            while (lobby == null || lobby.uiPlayers == null || lobby.uiPlayers.Length < Plugin.MaxPlayers)
            {
                yield return new WaitForSecondsRealtime(1f);
                if (Singleton<UIManager>.Instance != null)
                {
                    lobby = Singleton<UIManager>.Instance.GetMenu(UIMenuBase.MenuType.Lobby) as UIMenuLobby;
                }
            }
            yield return new WaitForSecondsRealtime(5f);

            SettingsManager s = Singleton<SettingsManager>.Instance;
            s.teamMatch = false;
            s.matchType = SettingsManager.MatchType.DeathMatch;
            s.SelectVictoryCondition(0);
            s.botDifficulty = SettingsManager.BotDifficulty.medium;
            s.MatchSettings.includeTutorial = false;
            int goal;
            s.matchScoreGoal = int.TryParse(Environment.GetEnvironmentVariable("P8_GOAL"), out goal) ? goal : 2;
            lobby.ResetAllPlayers();
            int added = 0;
            while (added < Plugin.MaxPlayers && lobby.AddBot())
            {
                added++;
            }
            s.numBots = added;
            s.numPlayers = 0;
            Plugin.Log.LogInfo("[AutoTest] bots added: " + added);
            Singleton<UIManager>.Instance.StartCoroutine(Singleton<UIManager>.Instance.WaitForMatchStartThenClose());

            int lastRound = -1;
            for (int i = 0; i < 400; i++)
            {
                yield return new WaitForSecondsRealtime(3f);
                GameManager gm = Singleton<GameManager>.Instance;
                if (gm.gameState == GameManager.GameState.Playing)
                {
                    Time.timeScale = 3f;
                }
                int alive = 0;
                foreach (Player p in gm.players)
                {
                    if (p != null && p.actorState != Actor.ActorState.Dead)
                    {
                        alive++;
                    }
                }
                Level lvl = Singleton<LevelManager>.Instance != null ? Singleton<LevelManager>.Instance.level : null;
                UIMenuBase menu = Singleton<UIManager>.Instance.GetCurrentMenu();
                if (menu is UIMenuInstructions instructions)
                {
                    instructions.UIResponse_Continue();
                }
                else if (menu is UIMenuRoundEnd || (menu != null && menu.MenuID == UIMenuBase.MenuType.RoundEnd))
                {
                    // press "continue" on the scoreboard when it becomes available
                    UIMenuRoundEnd re = menu as UIMenuRoundEnd;
                    if (re != null && re.continueButton != null && re.continueButton.gameObject.activeInHierarchy)
                    {
                        re.UIResponse_Continue();
                    }
                }
                Plugin.Log.LogInfo("[AutoTest] state=" + gm.gameState + " players=" + gm.players.Count + " alive=" + alive +
                                   " round=" + gm.roundNumber + " level=" + (lvl != null ? lvl.name : "-") +
                                   " spawns=" + (lvl != null ? lvl.playerSpawnPoints.Count : 0) +
                                   " menu=" + (menu != null ? menu.MenuID.ToString() : "-"));
                if (gm.roundNumber != lastRound)
                {
                    lastRound = gm.roundNumber;
                    string ids = "";
                    foreach (Player p in gm.players)
                    {
                        ids += p.playerID + ":" + (Vector2)p.transform.position + " ";
                    }
                    Plugin.Log.LogInfo("[AutoTest] player ids/positions: " + ids);
                    if (lvl != null)
                    {
                        LevelManager lm = Singleton<LevelManager>.Instance;
                        int bad = 0;
                        string info = "";
                        foreach (Transform t in lvl.playerSpawnPoints)
                        {
                            bool ok = lm.IsInBounds(t.position) && !lm.IsPointOnHazard(t.position);
                            if (!ok)
                            {
                                bad++;
                            }
                            info += t.name + (ok ? " ok, " : " OUT, ");
                        }
                        Plugin.Log.LogInfo("[AutoTest] SPAWNCHECK level=" + lvl.name + " bad=" + bad + " : " + info);
                    }
                }
                if (menu != null && menu.MenuID == UIMenuBase.MenuType.MatchEnd)
                {
                    Plugin.Log.LogInfo("[AutoTest] reached match end - PASS");
                    yield return new WaitForSecondsRealtime(8f);
                    Application.Quit();
                    yield break;
                }
            }
            Plugin.Log.LogWarning("[AutoTest] timed out before match end");
            Application.Quit();
        }
    }

    /// <summary>
    /// Developer test (P8_SPAWNTEST=1): loads every map from the lobby and checks the 2 extra spawn points,
    /// old v1.0.0 method (with the previous map's boundary, as in a real match) against the new one.
    /// </summary>
    internal class SpawnTest : MonoBehaviour
    {
        private IEnumerator Start()
        {
            while (Singleton<UIManager>.Instance == null || !(Singleton<UIManager>.Instance.GetMenu(UIMenuBase.MenuType.Lobby) is UIMenuLobby))
            {
                yield return new WaitForSecondsRealtime(1f);
            }
            yield return new WaitForSecondsRealtime(5f);
            LevelManager lm = Singleton<LevelManager>.Instance;
            int levels = 0, legacyBad = 0, newBad = 0;
            BoxCollider2D prevBox = null;
            foreach (LevelAsset la in lm.levelAssets)
            {
                if (la == null || string.IsNullOrEmpty(la.path) || la.complexity == LevelAsset.Complexity.Tutorial)
                {
                    continue;
                }
                AsyncOperation op = null;
                try
                {
                    op = SceneManager.LoadSceneAsync(la.path, LoadSceneMode.Additive);
                }
                catch (Exception e)
                {
                    Plugin.Log.LogWarning("[SpawnTest] cannot load " + la.path + ": " + e.Message);
                }
                if (op == null)
                {
                    continue;
                }
                yield return op;
                yield return null;
                Scene scene = SceneManager.GetSceneByPath(la.path);
                Level level = null;
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    level = root.GetComponentInChildren<Level>(true);
                    if (level != null) break;
                }
                if (level != null && level.playerSpawnPoints != null && level.playerSpawnPoints.Count > 0 && level.playerSpawnPoints.Count < 8)
                {
                    levels++;
                    // as in a real match: the boundary still has the previous map's box during Level.Init
                    if (prevBox != null)
                    {
                        lm.levelBoundary.size = prevBox.size;
                        lm.levelBoundary.offset = prevBox.offset;
                        lm.levelBoundary.transform.position = prevBox.transform.position;
                        lm.levelBoundary.transform.rotation = prevBox.transform.rotation;
                    }
                    int lb = Check(lm, level, Patch_LevelInit.ComputeExtraSpawns(level, 8, true), "old");
                    int nb = Check(lm, level, Patch_LevelInit.ComputeExtraSpawns(level, 8, false), "new");
                    legacyBad += lb;
                    newBad += nb;
                    prevBox = null; // the box belongs to the scene that is about to be unloaded; keep a copy instead
                    GameObject copy = new GameObject("P8_PrevBox");
                    copy.transform.position = level.box.transform.position;
                    copy.transform.rotation = level.box.transform.rotation;
                    copy.transform.localScale = level.box.transform.lossyScale;
                    BoxCollider2D cb = copy.AddComponent<BoxCollider2D>();
                    cb.isTrigger = true;
                    cb.enabled = false;
                    cb.size = level.box.size;
                    cb.offset = level.box.offset;
                    prevBox = cb;
                }
                yield return SceneManager.UnloadSceneAsync(scene);
                yield return null;
            }
            Plugin.Log.LogInfo("[SpawnTest] maps=" + levels + " bad points old=" + legacyBad + " new=" + newBad + " -> " + (newBad == 0 ? "PASS" : "FAIL"));
            yield return new WaitForSecondsRealtime(1f);
            Application.Quit();
        }

        private static int Check(LevelManager lm, Level level, List<Vector2> pts, string label)
        {
            List<Vector2> originals = new List<Vector2>();
            foreach (Transform t in level.playerSpawnPoints)
            {
                originals.Add(t.position);
            }
            int bad = 0;
            string info = "";
            foreach (Vector2 p in pts)
            {
                bool inBox = level.box == null || Patch_LevelInit.InBox(level.box, p, 0f);
                bool floor = !lm.IsPointOnHazard(p);
                bool reach = Patch_LevelInit.IsReachable(lm, p, originals, LayerMask.GetMask("Obstacle"));
                bool ok = inBox && floor && reach;
                if (!ok) bad++;
                info += p.ToString("0.0") + (ok ? " ok " : " BAD(box=" + inBox + " floor=" + floor + " reach=" + reach + ") ");
            }
            Plugin.Log.LogInfo("[SpawnTest] " + level.gameObject.scene.name + " " + label + ": " + info);
            return bad;
        }
    }
}
