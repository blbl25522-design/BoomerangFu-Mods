# Boomerang Fu Mods — 8 Players, Hide and Seek, Arabic

BepInEx 5 mods for **Boomerang Fu** (Steam, PC). Each mod is a separate download: install only what you want.

| Mod | What it does |
| --- | --- |
| **Players8** | Raises local multiplayer from 6 to **8 players**: lobby slots, HUD, score screens, spawn points on every map. |
| **HideSeekPlus** | Hide and Seek upgrades for hiders (positional whistle that shakes the disguise, risk bonus points, a bit more escape speed, short sprint) + Circle-button disguise in normal matches. |
| **AllDisguises** | Hide and Seek: changing disguise cycles through all 26 object shapes, not only the current map's objects. |
| **ArabicBF** | Full **Arabic translation** of the game (التعريب الكامل): menus, settings, in-game texts. |

![8-player lobby](docs/screenshot_lobby_8_players.webp)

## Download & install

**Easiest:** download **BoomerangFu_AllMods_v1.2.0.zip** from **[Releases](../../releases)** (all four mods in one file), extract it into the game folder (`Steam > Boomerang Fu > Manage > Browse local files`) and start the game.

Or install single mods:

1. Download the zips from **[Releases](../../releases)**.
2. **Players8_MOD_v1.1.0.zip**: extract everything into the game folder
   (`Steam > Boomerang Fu > Manage > Browse local files`). BepInEx is included.
3. Optional, each one on its own (they need BepInEx, which comes with Players8), extract into the same folder:
   - **HideSeekPlus_v1.3.1.zip**
   - **AllDisguises_v1.0.0.zip**
   - **ArabicBF_v1.0.0.zip**, then Options > Language > العربية
4. Start the game. You can connect up to 8 controllers (keyboard counts as one player).

To remove one mod, delete its folder in `BepInEx\plugins`. To remove everything: delete `winhttp.dll`, `doorstop_config.ini` and the `BepInEx` folder.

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

## AllDisguises

- Hide and Seek: the attack button (change disguise) cycles through **all 26 object shapes** of the game, even ones that are not on the current map.
- The first disguise still matches the map. Config `AnyShapeAtStart` makes it random too.
- Config: `BepInEx\config\com.local.boomerangfu.alldisguises.cfg`.

## ArabicBF — Arabic translation

![Options in Arabic](docs/options_ar.webp)

| | |
| --- | --- |
| ![Game modes](docs/matchsettings_ar.webp) | ![Choose characters](docs/lobby_ar.webp) |

- Adds **العربية** to Options > Language and translates the game's texts (credits names stay in English).
- Right-to-left text with joined letters; multi-line texts keep the correct line order.
- Font: Windows Segoe UI Bold, added at runtime as a fallback font (nothing to download).
- Translations live in `BepInEx\plugins\ArabicBF\ar.tsv` (key, TAB, text). Corrections are welcome as pull requests.

---

## بالعربي

مودات للعبة **Boomerang Fu** (نسخة ستيم على الكمبيوتر). كل مود ملف مستقل، ثبّت فقط ما تريده:

- **Players8:** يرفع عدد اللاعبين المحليين من 6 إلى **8 لاعبين**.
- **HideSeekPlus:** تحسينات لطور الغميضة (Hide and Seek):
  - صفير يوضح مكان المختبئ (يمين أو يسار) ويهز الجماد هزة خفيفة.
  - نقطة إضافية لمن يصفّر 3 مرات ويبقى حياً، ونقطة لمن يغيّر شكله أثناء الملاحقة ويبقى حياً.
  - سرعة هروب أعلى قليلاً وركض قصير بستامينا قليلة.
  - في المباريات العادية: زر الدائرة يحولك إلى جماد.
- **AllDisguises:** في الغميضة، زر الضرب يغيّر شكلك إلى أي جماد من كل أشكال اللعبة (26 شكلاً) وليس فقط أشكال الخريطة.
- **ArabicBF:** تعريب كامل للعبة: القوائم والإعدادات وأطوار اللعب والشخصيات والقدرات، و"استعد" و"انطلق" والجوائز، بكتابة صحيحة من اليمين لليسار.

**التثبيت:**

**الأسهل:** حمّل `BoomerangFu_AllMods_v1.2.0.zip` من صفحة **Releases** (كل المودات في ملف واحد)، وفك ضغطه في مجلد اللعبة، وشغّل اللعبة.

أو ثبّت مودات منفصلة:

1. حمّل الملفات من صفحة **Releases**.
2. فك ضغط `Players8_MOD_v1.1.0.zip` داخل مجلد اللعبة (فيه BepInEx). للوصول للمجلد: ستيم ← كليك يمين على اللعبة ← Manage ← Browse local files.
3. اختياري، كل واحد لوحده وفي نفس المجلد:
   - `HideSeekPlus_v1.3.1.zip`
   - `AllDisguises_v1.0.0.zip`
   - `ArabicBF_v1.0.0.zip`، ثم من داخل اللعبة: Options ← Language ← العربية.
4. شغّل اللعبة.

**أزرار المختبئ:**

- الصفير: دائرة / B / Q.
- الركض: اضغط مطولاً على زر الاندفاع وأنت تتحرك.
- تغيير الشكل: زر الضرب (يعطي نقطة إذا كان أثناء الملاحقة وبقيت حياً، ومع AllDisguises يتنقل بين كل الأشكال).
- في المباريات العادية: زر الدائرة (B / Q) = تتحول إلى جماد، واضغطه مرة أخرى للخروج.

**تعديل الترجمة:** الملف `BepInEx\plugins\ArabicBF\ar.tsv`، كل سطر = اسم النص ثم Tab ثم الترجمة. احفظه بترميز UTF-8.

## Build from source

Requires the .NET SDK and the game with BepInEx installed.

```
dotnet build Players8/Players8.csproj -c Release -p:GamePath="C:\path\to\Boomerang Fu"
dotnet build HideSeekPlus/HideSeekPlus.csproj -c Release -p:GamePath="C:\path\to\Boomerang Fu"
dotnet build AllDisguises/AllDisguises.csproj -c Release -p:GamePath="C:\path\to\Boomerang Fu"
dotnet build ArabicBF/ArabicBF.csproj -c Release -p:GamePath="C:\path\to\Boomerang Fu"
```

The build copies the DLL (and `ar.tsv` for ArabicBF) into `BepInEx\plugins\<Mod>`. No game files are included in this repository.

## Credits

- Made with [BepInEx](https://github.com/BepInEx/BepInEx) and [HarmonyX](https://github.com/BepInEx/HarmonyX).
- Written with help from Claude (AI).
- Boomerang Fu © Cranky Watermelon. These are unofficial fan mods and an unofficial fan translation.

License: MIT
