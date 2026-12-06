# Boomerang Fu Mods — Players8 & HideSeekPlus

BepInEx 5 mods for **Boomerang Fu** (Steam, PC).

| Mod | What it does |
| --- | --- |
| **Players8** | Raises local multiplayer from 6 to **8 players**: lobby slots, HUD, score screens, spawn points on every map. |
| **HideSeekPlus** | Hide and Seek upgrades for hiders (positional whistle that shakes the disguise, risk bonus points, a bit more escape speed, short sprint) + Circle-button disguise in normal matches. |

![8-player lobby](docs/screenshot_lobby_8_players.webp)

> Arabic translation of the game (التعريب) is a separate mod: see **[BoomerangFu-Arabic](https://github.com/blbl25522-design/BoomerangFu-Arabic)**.

## Download & install

1. Download the zips from **[Releases](../../releases)**.
2. **Players8_MOD_v1.1.0.zip**: extract everything into the game folder
   (`Steam > Boomerang Fu > Manage > Browse local files`). BepInEx is included.
3. **HideSeekPlus_v1.3.1.zip** (optional, needs Players8 / BepInEx): extract into the same folder.
4. Start the game. You can connect up to 8 controllers (keyboard counts as one player).

Uninstall: delete `winhttp.dll`, `doorstop_config.ini` and the `BepInEx` folder.

## Players8

- Config: `BepInEx\config\com.local.boomerangfu.players8.cfg` → `MaxPlayers` (6–8).
- Extra spawn points are generated on safe ground on maps made for 6, inside the map and reachable from the original spawns (checked on all 78 maps).

## HideSeekPlus (hiders only)

- **Whistle:** Circle (PS) / B (Xbox) / Q or Backspace. Human-like whistle (4 kinds), the disguise gives a small shake, 3 s cooldown.
  Positional: a hider on the right of the map is heard only from the right speaker, left only from the left. On 5.1/7.1, top of the screen = front, bottom = back.
- **Risk bonuses** (+1 each, hider must survive the round): whistled 3 times; changed into another object while the seeker hunts.
- **Escape speed:** hiders move at 38% of normal speed while hunted (game: 33%).
- **Sprint:** hold Dash (Cross/R1/L1, A/RB/LB, J/C) while moving in the seeking phase: ~80% speed, 1.2 s stamina, refills in 8 s, leaves a dust trail.
- **Normal matches (free-for-all / teams):** press Circle / B / Q (the Wave button) to turn into an object; press again, move fast or attack to come out.
- Config: `BepInEx\config\com.local.boomerangfu.hideseekplus.cfg`.

---

## بالعربي

مودات للعبة **Boomerang Fu** (نسخة ستيم على الكمبيوتر):

- **Players8:** يرفع عدد اللاعبين المحليين من 6 إلى **8 لاعبين**.
- **HideSeekPlus:** تحسينات لطور الغميضة (Hide and Seek):
  - صفير يوضح مكان المختبئ (يمين أو يسار) ويهز الجماد هزة خفيفة.
  - نقطة إضافية لمن يصفّر 3 مرات ويبقى حياً، ونقطة لمن يغيّر شكله أثناء الملاحقة ويبقى حياً.
  - سرعة هروب أعلى قليلاً وركض قصير بستامينا قليلة.
  - في المباريات العادية: زر الدائرة يحولك إلى جماد.

**التثبيت:**

1. حمّل الملفات من صفحة **Releases**.
2. فك ضغط `Players8_MOD_v1.1.0.zip` داخل مجلد اللعبة. للوصول إليه: ستيم ← كليك يمين على اللعبة ← Manage ← Browse local files.
3. (اختياري) فك ضغط `HideSeekPlus_v1.3.1.zip` في نفس المجلد.
4. شغّل اللعبة.

**أزرار المختبئ:**

- الصفير: دائرة / B / Q.
- الركض: اضغط مطولاً على زر الاندفاع وأنت تتحرك.
- تغيير الشكل: زر الضرب (يعطي نقطة إذا كان أثناء الملاحقة وبقيت حياً).
- في المباريات العادية: زر الدائرة (B / Q) = تتحول إلى جماد، واضغطه مرة أخرى للخروج.

## Build from source

Requires the .NET SDK and the game with BepInEx installed.

```
dotnet build Players8/Players8.csproj -c Release -p:GamePath="C:\path\to\Boomerang Fu"
dotnet build HideSeekPlus/HideSeekPlus.csproj -c Release -p:GamePath="C:\path\to\Boomerang Fu"
```

The build copies the DLL into `BepInEx\plugins\<Mod>`. No game files are included in this repository.

## Credits

- Made with [BepInEx](https://github.com/BepInEx/BepInEx) and [HarmonyX](https://github.com/BepInEx/HarmonyX).
- Written with help from Claude (AI).
- Boomerang Fu © Cranky Watermelon. This is an unofficial fan mod.

License: MIT
