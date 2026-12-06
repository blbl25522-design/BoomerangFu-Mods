using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace HideSeekPlus
{
    /// <summary>Plays the procedural whistles through the game's FMOD core system.</summary>
    internal static class WhistlePlayer
    {
        private static FMOD.Sound[] sounds;
        private static bool failed;

        private static bool EnsureLoaded()
        {
            if (sounds != null)
            {
                return true;
            }
            if (failed)
            {
                return false;
            }
            try
            {
                FMOD.System core = FMODUnity.RuntimeManager.CoreSystem;
                sounds = new FMOD.Sound[Whistle.Names.Length];
                for (int i = 0; i < Whistle.Names.Length; i++)
                {
                    byte[] wav = Whistle.ToWav(Whistle.Generate(Whistle.Names[i], 1234 + i));
                    FMOD.CREATESOUNDEXINFO ex = new FMOD.CREATESOUNDEXINFO();
                    ex.cbsize = Marshal.SizeOf(typeof(FMOD.CREATESOUNDEXINFO));
                    ex.length = (uint)wav.Length;
                    FMOD.RESULT r = core.createSound(wav, FMOD.MODE.OPENMEMORY | FMOD.MODE.CREATESAMPLE | FMOD.MODE.LOOP_OFF | FMOD.MODE._2D,
                        ref ex, out sounds[i]);
                    if (r != FMOD.RESULT.OK)
                    {
                        throw new Exception("createSound(" + Whistle.Names[i] + ") = " + r);
                    }
                }
                Plugin.Log.LogInfo("Whistle sounds created: " + Whistle.Names.Length);
                return true;
            }
            catch (Exception e)
            {
                failed = true;
                sounds = null;
                Plugin.Log.LogError("Could not create whistle sounds, falling back to game sounds: " + e.Message);
                return false;
            }
        }

        public static bool Play(Vector3 worldPos, float volume, out string name)
        {
            name = null;
            if (!EnsureLoaded())
            {
                return false;
            }
            int idx = UnityEngine.Random.Range(0, sounds.Length);
            name = "whistle:" + Whistle.Names[idx];
            FMOD.System core = FMODUnity.RuntimeManager.CoreSystem;
            FMOD.ChannelGroup master;
            core.getMasterChannelGroup(out master);
            FMOD.Channel ch;
            FMOD.RESULT r = core.playSound(sounds[idx], master, true, out ch);
            if (r != FMOD.RESULT.OK)
            {
                Plugin.Log.LogWarning("playSound = " + r);
                return false;
            }
            float sfx = Mathf.Clamp01(Singleton<SettingsManager>.Instance.GameOptions.sfxVolume / 10f);
            ch.setVolume(Mathf.Clamp01(volume) * sfx);
            ch.setPitch(UnityEngine.Random.Range(0.92f, 1.08f)); // every whistle sounds a bit different
            Vector2 rel = ArenaPosition(worldPos);
            float width = Mathf.Max(1f, Plugin.PanWidth.Value);
            float x = Mathf.Clamp(rel.x * width, -1f, 1f); // -1 = fully left, +1 = fully right
            float y = Mathf.Clamp(rel.y * width, -1f, 1f); // -1 = bottom of screen, +1 = top
            ApplyPosition(core, ch, x, y);
            ch.setPaused(false);
            name += " pan=" + x.ToString("0.00") + " depth=" + y.ToString("0.00");
            return true;
        }

        /// <summary>Position of a point inside the arena, -1..1 on each axis (0,0 = centre).</summary>
        internal static Vector2 ArenaPosition(Vector3 worldPos)
        {
            LevelManager lm = Singleton<LevelManager>.Instance;
            // The playable area is best described by the player spawn points (they sit near the edges of every map);
            // the level box is usually much bigger than what players can reach.
            if (lm != null && lm.level != null && lm.level.playerSpawnPoints != null && lm.level.playerSpawnPoints.Count >= 3)
            {
                Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
                Vector2 max = new Vector2(float.MinValue, float.MinValue);
                foreach (Transform t in lm.level.playerSpawnPoints)
                {
                    if (t == null) continue;
                    min = Vector2.Min(min, t.position);
                    max = Vector2.Max(max, t.position);
                }
                Vector2 ext = (max - min) * 0.5f * 1.15f;
                Vector2 c = (min + max) * 0.5f;
                if (ext.x > 2f && ext.y > 2f)
                {
                    return new Vector2((worldPos.x - c.x) / ext.x, (worldPos.y - c.y) / ext.y);
                }
            }
            if (lm != null && lm.level != null && lm.level.box != null)
            {
                Bounds b = lm.level.box.bounds;
                if (b.extents.x > 0.1f && b.extents.y > 0.1f)
                {
                    return new Vector2((worldPos.x - b.center.x) / b.extents.x, (worldPos.y - b.center.y) / b.extents.y);
                }
            }
            Camera cam = Camera.main;
            if (cam != null)
            {
                Vector3 vp = cam.WorldToViewportPoint(worldPos);
                return new Vector2(vp.x * 2f - 1f, vp.y * 2f - 1f);
            }
            return Vector2.zero;
        }

        /// <summary>
        /// Stereo: hard left/right pan. 5.1 / 7.1: also front (top of screen) / back (bottom of screen).
        /// </summary>
        private static void ApplyPosition(FMOD.System core, FMOD.Channel ch, float x, float y)
        {
            int rate, raw;
            FMOD.SPEAKERMODE mode;
            core.getSoftwareFormat(out rate, out mode, out raw);
            if (mode == FMOD.SPEAKERMODE._5POINT1 || mode == FMOD.SPEAKERMODE._7POINT1 || mode == FMOD.SPEAKERMODE._7POINT1POINT4)
            {
                float left = Mathf.Sqrt((1f - x) * 0.5f);
                float right = Mathf.Sqrt((1f + x) * 0.5f);
                float front = Mathf.Sqrt((1f + y) * 0.5f);
                float back = Mathf.Sqrt((1f - y) * 0.5f);
                float centre = front * (1f - Mathf.Abs(x)) * 0.5f;
                if (mode == FMOD.SPEAKERMODE._5POINT1)
                {
                    ch.setMixLevelsOutput(front * left, front * right, centre, 0f, back * left, back * right, 0f, 0f);
                }
                else
                {
                    // 7.1: side speakers get the middle, back speakers the bottom of the screen
                    float side = Mathf.Sqrt(1f - Mathf.Abs(y)) * 0.8f;
                    float rear = back * Mathf.Clamp01(-y);
                    ch.setMixLevelsOutput(front * left, front * right, centre, 0f, side * left, side * right, rear * left, rear * right);
                }
            }
            else
            {
                ch.setPan(x);
            }
        }
    }
}
