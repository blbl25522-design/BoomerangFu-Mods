using System;
using System.Collections;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace HideSeekPlus
{
    /// <summary>
    /// Developer self-test, only active with the environment variable HSP_AUTOTEST=1.
    /// Starts a Hide and Seek match with bots and checks taunt + sprint on a bot hider.
    /// </summary>
    internal class SelfTest : MonoBehaviour
    {
        private static readonly MethodInfo GetMoveSpeed = AccessTools.Method(typeof(Player), "GetMoveSpeed");

        internal static void TryStart(GameObject host)
        {
            string mode = Environment.GetEnvironmentVariable("HSP_AUTOTEST");
            if (mode == "1" || mode == "2")
            {
                host.AddComponent<SelfTest>();
            }
        }

        private IEnumerator Start()
        {
            UIMenuLobby lobby = null;
            while (lobby == null)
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
            bool dpadMode = Environment.GetEnvironmentVariable("HSP_AUTOTEST") == "2";
            s.matchType = dpadMode ? SettingsManager.MatchType.DeathMatch : SettingsManager.MatchType.HideAndSeek;
            s.SelectVictoryCondition(0);
            s.MatchSettings.includeTutorial = false;
            s.matchScoreGoal = 3;
            lobby.ResetAllPlayers();
            int added = 0;
            while (added < 4 && lobby.AddBot())
            {
                added++;
            }
            s.numBots = added;
            s.numPlayers = 0;
            Plugin.Log.LogInfo("[SelfTest] " + s.matchType + " with " + added + " bots");
            Singleton<UIManager>.Instance.StartCoroutine(Singleton<UIManager>.Instance.WaitForMatchStartThenClose());

            GameManager gm = Singleton<GameManager>.Instance;
            if (dpadMode)
            {
                yield return DpadTest(gm);
                yield break;
            }
            bool tested = false;
            for (int i = 0; i < 300 && !tested; i++)
            {
                yield return new WaitForSecondsRealtime(1f);
                UIMenuBase menu = Singleton<UIManager>.Instance.GetCurrentMenu();
                if (menu is UIMenuInstructions instructions)
                {
                    instructions.UIResponse_Continue();
                }
                if (i == 6)
                {
                    string states = "";
                    foreach (UILobbyPlayer lp in lobby.uiPlayers)
                    {
                        states += lp.playerID + ":" + lp.readyState + "/" + lp.playerType + " ";
                    }
                    Plugin.Log.LogInfo("[SelfTest] diag players=" + gm.players.Count + " lobby=" + states +
                                       " matchType=" + s.matchType + " menus=" + Singleton<UIManager>.Instance.GetNumMenusInStack());
                }
                if (i % 5 == 0)
                {
                    Plugin.Log.LogInfo("[SelfTest] state=" + gm.gameState + " hiding=" + gm.IsInHidingPhase + " seeking=" + gm.IsInSeekingPhase +
                                       " menu=" + (menu != null ? menu.MenuID.ToString() : "-"));
                }
                if (gm.gameState != GameManager.GameState.Playing || !gm.IsInSeekingPhase)
                {
                    continue;
                }
                Player hider = null;
                foreach (Player p in gm.players)
                {
                    if (p.IsHider && p.actorState == Actor.ActorState.Alive)
                    {
                        hider = p;
                        break;
                    }
                }
                if (hider == null)
                {
                    continue;
                }
                HiderState st = Plugin.Instance.GetState(hider);

                float before = (float)GetMoveSpeed.Invoke(hider, null);
                st.ForceTaunt = true;
                st.ForceSprint = true;
                yield return new WaitForSeconds(0.3f);
                float during = (float)GetMoveSpeed.Invoke(hider, null);
                Plugin.Log.LogInfo("[SelfTest] speed before=" + before + " sprinting=" + during + " stamina=" + st.Stamina +
                                   " taunts=" + st.TauntCount + " disguised=" + hider.IsDisguised);
                yield return new WaitForSeconds(Plugin.SprintSeconds.Value + 0.5f);
                float exhausted = (float)GetMoveSpeed.Invoke(hider, null);
                Plugin.Log.LogInfo("[SelfTest] after stamina runs out: speed=" + exhausted + " exhausted=" + st.Exhausted + " stamina=" + st.Stamina);
                st.ForceSprint = false;
                st.ForceTaunt = true; // second taunt inside cooldown must be ignored
                yield return new WaitForSeconds(0.2f);
                int taunts = st.TauntCount;
                yield return new WaitForSeconds(3f);
                Plugin.Log.LogInfo("[SelfTest] stamina after 3s rest=" + st.Stamina + " exhausted=" + st.Exhausted);

                bool pass = during > before * 1.5f && Mathf.Abs(exhausted - before) < 0.01f && taunts == 1;
                Plugin.Log.LogInfo("[SelfTest] RESULT " + (pass ? "PASS" : "FAIL") + " (taunts counted=" + taunts + ")");
                Plugin.Log.LogInfo("[SelfTest] escape speed " + before + " = " + (before / 66f * 0.33f * 100f).ToString("0") + "% of normal, sprint " +
                                   (during / 66f * 0.33f * 100f).ToString("0") + "%");

                // two more whistles (cooldown skipped) -> 3 whistles for the bonus
                for (int k = 0; k < 2; k++)
                {
                    st.LastTaunt = -999f;
                    st.ForceTaunt = true;
                    yield return new WaitForSeconds(0.3f);
                }
                Plugin.Log.LogInfo("[SelfTest] whistles this round=" + st.TauntCount);

                // change disguise while the seeker hunts
                AccessTools.Method(typeof(Player), "SwitchDisguise").Invoke(hider, null);
                Plugin.Log.LogInfo("[SelfTest] switched disguise, flag=" + st.SwitchedWhileSeeking + " disguised=" + hider.IsDisguised);

                // whistle position: arena coordinates of every player
                foreach (Player p in gm.players)
                {
                    Vector2 rel = WhistlePlayer.ArenaPosition(p.transform.position);
                    float panX = Mathf.Clamp(rel.x * Plugin.PanWidth.Value, -1f, 1f);
                    Plugin.Log.LogInfo("[SelfTest] player " + p.playerID + " at " + (Vector2)p.transform.position +
                                       " arena=" + rel + " -> pan " + panX.ToString("0.00") +
                                       (panX <= -0.99f ? " (LEFT only)" : panX >= 0.99f ? " (RIGHT only)" : ""));
                }

                // bonus point: hider whistled (TauntCount > 0) -> the game's point + 1 bonus, only once per round
                if (hider.actorState == Actor.ActorState.Alive)
                {
                    int p0 = gm.matchScores[hider.playerID].Points;
                    gm.AddHideAndSeekPoint(hider);
                    int p1 = gm.matchScores[hider.playerID].Points;
                    gm.AddHideAndSeekPoint(hider);
                    int p2 = gm.matchScores[hider.playerID].Points;
                    bool bonusPass = p1 - p0 == 3 && p2 - p1 == 1; // game point + whistle bonus + disguise-change bonus
                    Plugin.Log.LogInfo("[SelfTest] BONUS " + (bonusPass ? "PASS" : "FAIL") + " points " + p0 + " -> " + p1 + " -> " + p2);
                }
                else
                {
                    Plugin.Log.LogWarning("[SelfTest] hider died before bonus test");
                }
                tested = true;
            }
            if (!tested)
            {
                Plugin.Log.LogWarning("[SelfTest] never reached seeking phase");
            }
            yield return new WaitForSecondsRealtime(2f);
            Application.Quit();
        }
    
        private IEnumerator DpadTest(GameManager gm)
        {
            for (int i = 0; i < 120; i++)
            {
                yield return new WaitForSecondsRealtime(1f);
                UIMenuBase menu = Singleton<UIManager>.Instance.GetCurrentMenu();
                if (menu is UIMenuInstructions instructions)
                {
                    instructions.UIResponse_Continue();
                }
                if (gm.gameState != GameManager.GameState.Playing)
                {
                    continue;
                }
                yield return new WaitForSeconds(1.5f);
                Player p = null;
                foreach (Player x in gm.players)
                {
                    if (x.actorState == Actor.ActorState.Alive && !x.activePowerup.HasPowerup(PowerupType.Disguise))
                    {
                        p = x;
                        break;
                    }
                }
                if (p == null)
                {
                    continue;
                }
                bool on = Plugin.Instance.ToggleModDisguise(p);
                yield return null;
                bool disguised = p.IsDisguised;
                bool lent = p.activePowerup.HasPowerup(PowerupType.Disguise);
                // pressing Circle also calls Player.Wave(); it must not start the show-off that breaks the disguise
                p.Wave();
                bool waveBlocked = !HarmonyLib.Traverse.Create(p).Field("isShowingOff").GetValue<bool>();
                Plugin.Instance.ToggleModDisguise(p);
                yield return null;
                yield return null;
                bool off = !p.IsDisguised && !p.activePowerup.HasPowerup(PowerupType.Disguise) && !Plugin.Instance.HasModDisguise(p);
                bool pass = on && disguised && lent && waveBlocked && off;
                Plugin.Log.LogInfo("[SelfTest] CIRCLE " + (pass ? "PASS" : "FAIL") + " on=" + on + " disguised=" + disguised + " lent=" + lent + " waveBlocked=" + waveBlocked + " off=" + off);
                break;
            }
            yield return new WaitForSecondsRealtime(2f);
            Application.Quit();
        }
    }
}
