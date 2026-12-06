using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using Rewired;
using UnityEngine;

namespace HideSeekPlus
{
    /// <summary>
    /// Hide and Seek improvements for hiders (the disguised "objects"):
    ///  - Whistle: press Wave to whistle (positional sound + small jiggle of the disguise).
    ///  - Bonus points: 3 whistles and survive = +1, change disguise while the seeker hunts and survive = +1.
    ///  - Escape speed: hiders move a little faster during seeking, plus a short sprint on Dash.
    /// Normal matches (free-for-all / teams): the Wave button (Circle / B / Q) turns a player into an object.
    /// </summary>
    [BepInPlugin("com.local.boomerangfu.hideseekplus", "HideSeekPlus", "1.3.1")]
    public class Plugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log;

        internal static ConfigEntry<bool> TauntEnabled;
        internal static ConfigEntry<float> TauntCooldown;
        internal static ConfigEntry<string> TauntSounds;
        internal static ConfigEntry<string> TauntStyle;
        internal static ConfigEntry<float> TauntVolume;
        internal static ConfigEntry<float> PanWidth;
        internal static ConfigEntry<bool> TauntJiggle;
        internal static ConfigEntry<bool> TauntBonus;
        internal static ConfigEntry<int> TauntsForBonus;
        internal static ConfigEntry<bool> SwitchBonus;
        internal static ConfigEntry<float> EscapeSpeed;
        internal static ConfigEntry<bool> SprintEnabled;
        internal static ConfigEntry<float> SprintMultiplier;
        internal static ConfigEntry<float> SprintSeconds;
        internal static ConfigEntry<float> RegenSeconds;
        internal static ConfigEntry<float> RecoverFraction;
        internal static ConfigEntry<bool> DpadDisguise;

        // Rewired action ids used by the game (see RewiredController.Update)
        internal const int ActionDash = 2;
        internal const int ActionWave = 5;

        private static readonly MethodInfo JiggleMethod = AccessTools.Method(typeof(Player), "JiggleDisguise");

        private readonly Dictionary<Player, HiderState> states = new Dictionary<Player, HiderState>();
        private readonly Dictionary<Player, ModDisguise> modDisguises = new Dictionary<Player, ModDisguise>();
        private string[] tauntSoundList = new string[0];
        private bool wasHidingPhase;

        internal static Plugin Instance;

        private void Awake()
        {
            Instance = this;
            Log = Logger;
            TauntEnabled = Config.Bind("Taunt", "Enabled", true, "Hiders can press the Wave/emote button to make a sound.");
            TauntCooldown = Config.Bind("Taunt", "CooldownSeconds", 3f, "Seconds between two taunts of the same hider.");
            TauntStyle = Config.Bind("Taunt", "Style", "whistle",
                new ConfigDescription("whistle = human-like whistles made by the mod, game = sounds from the game (list below).",
                    new AcceptableValueList<string>("whistle", "game")));
            TauntVolume = Config.Bind("Taunt", "WhistleVolume", 0.8f, "Whistle volume 0-1 (also scaled by the game's SFX volume).");
            PanWidth = Config.Bind("Taunt", "PanWidth", 2f,
                "How strongly the whistle follows the hider's side of the screen. 1 = only the far edge is fully left/right, 2 = everything in the outer half is fully left/right.");
            TauntJiggle = Config.Bind("Taunt", "Jiggle", true, "The disguise shakes a little when its hider whistles.");
            TauntBonus = Config.Bind("Taunt", "BonusPoint", true,
                "A hider who whistled enough times (WhistlesForBonus) and survives to the end of the round gets 1 extra point.");
            TauntsForBonus = Config.Bind("Taunt", "WhistlesForBonus", 3, "How many whistles in one round are needed for the bonus point.");
            TauntSounds = Config.Bind("Taunt", "Sounds",
                "event:/combat/hop;event:/ui/nope;event:/environment/bull_snort;event:/combat/high_five",
                "FMOD events played at random when a hider taunts (separated by ;).");
            SwitchBonus = Config.Bind("Bonus", "ChangeDisguiseBonus", true,
                "A hider who changes into another object while the seeker is hunting and survives the round gets 1 extra point.");
            EscapeSpeed = Config.Bind("Sprint", "EscapeSpeedMultiplier", 1.15f,
                "Hiders' normal speed while the seeker hunts. The game uses 33% of normal speed; 1.15 = about 38%.");
            SprintEnabled = Config.Bind("Sprint", "Enabled", true, "Hiders can hold Dash during the seeking phase to run.");
            SprintMultiplier = Config.Bind("Sprint", "SpeedMultiplier", 2.1f,
                "Extra speed multiplier while sprinting, on top of the escape speed. 2.1 = about 80% of normal speed.");
            SprintSeconds = Config.Bind("Sprint", "StaminaSeconds", 1.2f, "How many seconds a full stamina bar lasts.");
            RegenSeconds = Config.Bind("Sprint", "RegenSeconds", 8f, "Seconds to refill stamina from empty to full.");
            RecoverFraction = Config.Bind("Sprint", "RecoverFraction", 0.4f,
                "After running out, stamina must refill to this fraction (0-1) before sprinting again.");
            DpadDisguise = Config.Bind("Disguise", "CircleDisguise", true,
                "In normal matches (free-for-all and teams) press Wave (Circle / B / Q) to turn into an object; press again, move fast or attack to come out. Replaces the wave in those matches.");

            tauntSoundList = TauntSounds.Value.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);

            Harmony harmony = new Harmony("com.local.boomerangfu.hideseekplus");
            foreach (Type t in typeof(Plugin).Assembly.GetTypes())
            {
                try
                {
                    harmony.CreateClassProcessor(t).Patch();
                }
                catch (Exception e)
                {
                    Log.LogError("Patch " + t.Name + " failed: " + e.Message);
                }
            }
            SelfTest.TryStart(gameObject);
            StartCoroutine(LogBindings());
            Log.LogInfo("HideSeekPlus loaded (taunt=" + TauntEnabled.Value + ", sprint=" + SprintEnabled.Value + ", circle disguise=" + DpadDisguise.Value + ")");
        }

        /// <summary>Writes which keys/buttons are mapped to Dash and Wave into the BepInEx log.</summary>
        private System.Collections.IEnumerator LogBindings()
        {
            while (!ReInput.isReady)
            {
                yield return null;
            }
            yield return new WaitForSecondsRealtime(3f);
            try
            {
                foreach (int action in new[] { ActionDash, ActionWave })
                {
                    InputAction a = ReInput.mapping.GetAction(action);
                    string found = "";
                    foreach (Rewired.Player rp in ReInput.players.Players)
                    {
                        foreach (ActionElementMap m in rp.controllers.maps.ElementMapsWithAction(action, false))
                        {
                            string entry = m.controllerMap.controllerType + ":" + m.elementIdentifierName;
                            if (!found.Contains(entry))
                            {
                                found += entry + ", ";
                            }
                        }
                    }
                    Log.LogInfo("Action " + action + " (" + (a != null ? a.name : "?") + ") mapped to: " + found);
                }
            }
            catch (Exception e)
            {
                Log.LogWarning("Could not read bindings: " + e.Message);
            }
        }

        internal HiderState GetState(Player p)
        {
            HiderState s;
            if (!states.TryGetValue(p, out s))
            {
                s = new HiderState { Stamina = SprintSeconds.Value };
                states[p] = s;
            }
            return s;
        }

        internal static bool IsHideAndSeek()
        {
            return Singleton<SettingsManager>.Instance != null &&
                   Singleton<SettingsManager>.Instance.matchType == SettingsManager.MatchType.HideAndSeek;
        }

        private void Update()
        {
            GameManager gm = Singleton<GameManager>.Instance;
            if (gm == null)
            {
                return;
            }
            if (gm.gameState == GameManager.GameState.Menu)
            {
                states.Clear();
                modDisguises.Clear();
            }
            if (!IsHideAndSeek())
            {
                UpdateDpadDisguise(gm);
                return;
            }
            // a new round starts with a hiding phase: whistle counts, bonuses and stamina start fresh
            bool hiding = gm.IsInHidingPhase;
            if (hiding && !wasHidingPhase)
            {
                states.Clear();
            }
            wasHidingPhase = hiding;
            if (gm.gameState != GameManager.GameState.Playing)
            {
                return;
            }

            float dt = Time.deltaTime;
            for (int i = 0; i < gm.players.Count; i++)
            {
                Player p = gm.players[i];
                if (p == null || p.actorState != Actor.ActorState.Alive || !p.IsHider)
                {
                    continue;
                }
                HiderState s = GetState(p);
                Rewired.Player input = GetRewiredPlayer(p);

                // ---- taunt
                bool tauntPressed = input != null && input.GetButtonDown(ActionWave);
                if (s.ForceTaunt)
                {
                    tauntPressed = true;
                    s.ForceTaunt = false;
                }
                if (tauntPressed && TauntEnabled.Value)
                {
                    TryTaunt(p, s);
                }

                // ---- sprint (only while the seeker is hunting: hiders can use the normal dash before that)
                bool wantsSprint = (input != null && input.GetButton(ActionDash)) || s.ForceSprint;
                bool moving = p.playerInput != null && p.playerInput.inputMove.magnitude > 0.1f || s.ForceSprint;
                bool canSprint = SprintEnabled.Value && gm.IsInSeekingPhase && wantsSprint && moving && !s.Exhausted;

                if (canSprint)
                {
                    s.Stamina -= dt;
                    s.DustTimer -= dt;
                    if (s.DustTimer <= 0f)
                    {
                        s.DustTimer = 0.3f;
                        Singleton<ParticleManager>.Instance.PlayPFX(PFXType.CloudPuffMini, p.transform.position);
                    }
                    if (!s.Sprinting)
                    {
                        p.character.SetFacialExpression(FacialExpression.panic, 0.5f);
                    }
                    s.Sprinting = true;
                    if (s.Stamina <= 0f)
                    {
                        s.Stamina = 0f;
                        s.Exhausted = true;
                        s.Sprinting = false;
                        p.character.SetFacialExpression(FacialExpression.sad, 1.5f);
                        Singleton<ParticleManager>.Instance.PlayPFX(PFXType.CloudPuff, p.transform.position);
                    }
                }
                else
                {
                    s.Sprinting = false;
                    float max = SprintSeconds.Value;
                    s.Stamina = Mathf.Min(max, s.Stamina + dt * max / Mathf.Max(0.1f, RegenSeconds.Value));
                    if (s.Exhausted && s.Stamina >= max * Mathf.Clamp01(RecoverFraction.Value))
                    {
                        s.Exhausted = false;
                    }
                }
            }
        }

        private static Rewired.Player GetRewiredPlayer(Player p)
        {
            if (p.playerInput == null || p.playerInput.rewiredController == null)
            {
                return null; // bot
            }
            return p.playerInput.rewiredController.rewiredPlayer;
        }

        private void TryTaunt(Player p, HiderState s)
        {
            float now = Time.time;
            if (now - s.LastTaunt < TauntCooldown.Value || tauntSoundList.Length == 0)
            {
                return;
            }
            s.LastTaunt = now;
            s.TauntCount++;
            string what;
            if (TauntStyle.Value == "whistle" && WhistlePlayer.Play(p.transform.position, TauntVolume.Value, out what))
            {
                // played a human-like whistle
            }
            else
            {
                what = tauntSoundList[UnityEngine.Random.Range(0, tauntSoundList.Length)];
                Singleton<AudioManager>.Instance.PlayOneShotAt(what, p.transform.position);
            }
            if (p.IsDisguised)
            {
                if (TauntJiggle.Value && JiggleMethod != null)
                {
                    JiggleMethod.Invoke(p, null); // the game's own small shake of the disguise
                }
            }
            else
            {
                p.character.SetFacialExpression(FacialExpression.happy, 0.8f);
            }
            Log.LogInfo("Taunt " + s.TauntCount + " by player " + p.playerID + " (" + what + ")");
        }

        /// <summary>Called after a hider changed into another object.</summary>
        internal void OnDisguiseSwitched(Player p)
        {
            GameManager gm = Singleton<GameManager>.Instance;
            if (gm != null && gm.IsInSeekingPhase && IsHideAndSeek())
            {
                HiderState s = GetState(p);
                if (!s.SwitchedWhileSeeking)
                {
                    Log.LogInfo("Player " + p.playerID + " changed disguise while the seeker hunts");
                }
                s.SwitchedWhileSeeking = true;
            }
        }

        /// <summary>Called when the game gives a surviving hider their point at the end of the round.</summary>
        internal void OnHiderPoint(GameManager gm, Player p)
        {
            HiderState s;
            if (!states.TryGetValue(p, out s))
            {
                return;
            }
            if (TauntBonus.Value && !s.TauntBonusGiven && s.TauntCount >= Mathf.Max(1, TauntsForBonus.Value))
            {
                s.TauntBonusGiven = true;
                GiveBonus(gm, p, "whistling " + s.TauntCount + " times");
            }
            if (SwitchBonus.Value && !s.SwitchBonusGiven && s.SwitchedWhileSeeking)
            {
                s.SwitchBonusGiven = true;
                GiveBonus(gm, p, "changing disguise while hunted");
            }
        }

        private static void GiveBonus(GameManager gm, Player p, string reason)
        {
            int id = p.playerID;
            MatchScore score;
            if (!gm.matchScores.TryGetValue(id, out score))
            {
                return;
            }
            score.Points++;
            gm.matchScores[id] = score;
            if (score.Points >= Singleton<SettingsManager>.Instance.matchScoreGoal && !gm.matchWinners.Contains(id))
            {
                gm.matchWinners.Add(id);
            }
            Singleton<ParticleManager>.Instance.PlayPFX(PFXType.SparkleBurst, p.transform.position);
            Singleton<AudioManager>.Instance.PlayOneShotAt("event:/ui/add_point", p.transform.position);
            Log.LogInfo("Bonus point to player " + id + " for " + reason + " (points now " + score.Points + ")");
        }

        internal bool IsSprinting(Player p)
        {
            HiderState s;
            return states.TryGetValue(p, out s) && s.Sprinting;
        }

        // ------------------------------------------------------------------ Wave-button disguise (normal matches)

        private void UpdateDpadDisguise(GameManager gm)
        {
            // players whose mod disguise ended lose the borrowed disguise ability again
            if (modDisguises.Count > 0)
            {
                List<Player> ended = null;
                foreach (KeyValuePair<Player, ModDisguise> kv in modDisguises)
                {
                    Player p = kv.Key;
                    if (p == null || !p.IsDisguised || p.actorState != Actor.ActorState.Alive)
                    {
                        (ended ?? (ended = new List<Player>())).Add(p);
                    }
                }
                if (ended != null)
                {
                    foreach (Player p in ended)
                    {
                        EndModDisguise(p);
                    }
                }
            }
            if (!DpadDisguise.Value || gm.gameState != GameManager.GameState.Playing)
            {
                return;
            }
            for (int i = 0; i < gm.players.Count; i++)
            {
                Player p = gm.players[i];
                if (p == null || p.actorState != Actor.ActorState.Alive)
                {
                    continue;
                }
                Rewired.Player input = GetRewiredPlayer(p);
                if (input != null && DisguisePressed(input))
                {
                    ToggleModDisguise(p);
                }
            }
        }

        /// <summary>The Wave button (Circle / B / Q / Backspace), the same button hiders whistle with.</summary>
        private static bool DisguisePressed(Rewired.Player input)
        {
            return input.GetButtonDown(ActionWave);
        }

        /// <summary>True when the Wave button turns players into objects (normal matches), so the game's own wave is skipped:
        /// the wave sets isShowingOff, which makes Player.Update break the disguise at once.</summary>
        internal static bool CircleDisguiseActive()
        {
            GameManager gm = Singleton<GameManager>.Instance;
            return DpadDisguise.Value && gm != null && gm.gameState == GameManager.GameState.Playing && !IsHideAndSeek();
        }

        internal bool ToggleModDisguise(Player p)
        {
            if (p.IsDisguised)
            {
                if (modDisguises.ContainsKey(p))
                {
                    p.IsDisguised = false;
                    EndModDisguise(p);
                    Singleton<ParticleManager>.Instance.PlayPFX(PFXType.CloudPuffMini, p.transform.position);
                }
                return false;
            }
            if (p.IsStunned || p.IsFrozen || p.IsHidden || p.IsInManhole || p.IsDashing)
            {
                return false;
            }
            bool had = p.activePowerup.HasPowerup(PowerupType.Disguise);
            // the game keeps a disguise only while the player has the Disguise power-up, so lend it
            p.activePowerup |= PowerupType.Disguise;
            p.velocity = Vector2.zero;
            p.IsDisguised = true;
            p.timeInCurrentDisguise = 0f;
            modDisguises[p] = new ModDisguise { HadPowerup = had };
            Singleton<ParticleManager>.Instance.PlayPFX(PFXType.CloudPuffMini, p.transform.position);
            Log.LogInfo("Player " + p.playerID + " disguised with the Wave button");
            return true;
        }

        private void EndModDisguise(Player p)
        {
            ModDisguise d;
            if (p != null && modDisguises.TryGetValue(p, out d) && !d.HadPowerup)
            {
                p.activePowerup &= ~PowerupType.Disguise;
            }
            modDisguises.Remove(p);
        }

        internal bool HasModDisguise(Player p)
        {
            return modDisguises.ContainsKey(p);
        }
    }

    internal class HiderState
    {
        public float Stamina;
        public bool Exhausted;
        public bool Sprinting;
        public float LastTaunt = -999f;
        public float DustTimer;
        public int TauntCount;
        public bool TauntBonusGiven;
        public bool SwitchedWhileSeeking;
        public bool SwitchBonusGiven;
        public bool ForceTaunt;  // used by the self-test
        public bool ForceSprint; // used by the self-test
    }

    internal class ModDisguise
    {
        public bool HadPowerup;
    }

    [HarmonyPatch(typeof(Player), nameof(Player.Wave))]
    internal static class Patch_Wave
    {
        private static bool Prefix(bool forceWave)
        {
            return forceWave || !Plugin.CircleDisguiseActive();
        }
    }

    [HarmonyPatch(typeof(GameManager), nameof(GameManager.AddHideAndSeekPoint))]
    internal static class Patch_HiderPoint
    {
        private static void Postfix(GameManager __instance, Player player)
        {
            if (Plugin.Instance != null && player != null && player.IsHider && player.actorState == Actor.ActorState.Alive)
            {
                Plugin.Instance.OnHiderPoint(__instance, player);
            }
        }
    }

    [HarmonyPatch(typeof(Player), "SwitchDisguise")]
    internal static class Patch_SwitchDisguise
    {
        private static void Prefix(Player __instance, out bool __state)
        {
            __state = __instance.IsDisguised; // the game only switches when already disguised
        }

        private static void Postfix(Player __instance, bool __state)
        {
            if (__state && Plugin.Instance != null && __instance.IsHider)
            {
                Plugin.Instance.OnDisguiseSwitched(__instance);
            }
        }
    }

    [HarmonyPatch(typeof(Player), "GetMoveSpeed")]
    internal static class Patch_MoveSpeed
    {
        private static void Postfix(Player __instance, ref float __result)
        {
            if (Plugin.Instance == null || !__instance.IsHider || !Plugin.IsHideAndSeek())
            {
                return;
            }
            GameManager gm = Singleton<GameManager>.Instance;
            if (gm == null || !gm.IsInSeekingPhase)
            {
                return;
            }
            __result *= Mathf.Clamp(Plugin.EscapeSpeed.Value, 0.5f, 3f);
            if (Plugin.Instance.IsSprinting(__instance))
            {
                __result *= Plugin.SprintMultiplier.Value;
            }
        }
    }
}
