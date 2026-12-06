HideSeekPlus v1.3.1 - تحسينات طور الغميضة (Hide and Seek) + التخفي في المباريات العادية - Boomerang Fu
=====================================================================================================

[العربي]

أولاً: طور الغميضة (للمختبئين / الجماد)

1) الصفير:
   - ذراع بلايستيشن: دائرة O   - ذراع Xbox: B   - كيبورد: Q أو Backspace
   - صفير يشبه صفير الإنسان (4 أنواع عشوائية، ونبرة مختلفة قليلاً كل مرة).
   - مع كل صفرة يهتز الجماد اهتزازاً خفيفاً حتى يسهل على الشرطي ملاحظته.
   - انتظار 3 ثوانٍ بين كل صفرة.
   - الصوت يوضح المكان: إذا كان المختبئ في يمين الخريطة يخرج الصوت من اليمين فقط،
     وفي اليسار من اليسار فقط، وفي الوسط من الجهتين.
     مع نظام صوت محيطي 5.1 / 7.1: أعلى الشاشة من الأمام وأسفلها من الخلف.

2) نقاط المخاطرة (كل واحدة نقطة إضافية، بشرط أن يبقى المختبئ حياً حتى نهاية الجولة):
   - صفّر 3 مرات في نفس الجولة = +1 نقطة.
   - غيّر شكله إلى جماد آخر بعد انتهاء وقت الاختباء (أثناء ملاحقة الشرطي) = +1 نقطة.
   - يمكن جمع النقطتين معاً في نفس الجولة، مع لمعة وصوت نقطة عند الكشف.

3) سرعة الهروب والركض:
   - المختبئ أسرع قليلاً أثناء الملاحقة: 38% من السرعة العادية بدل 33%.
   - الركض: اضغط مع الاستمرار زر الاندفاع وأنت تتحرك
     (بلايستيشن: X أو R1 أو L1 - Xbox: A أو RB أو LB - كيبورد: J أو C).
   - سرعة الركض حوالي 80% من السرعة العادية.
   - الستامينا تكفي 1.2 ثانية فقط، وتمتلئ خلال 8 ثوانٍ.
   - إذا انتهت يجب أن تمتلئ 40% قبل أن تركض مرة أخرى.
   - أثناء الركض يظهر غبار خلفك (قد يكشفك!).

ثانياً: المباريات العادية (كل واحد لحاله أو فريق ضد فريق)
   - اضغط زر الدائرة O (Xbox: B - كيبورد: Q) لتتحول إلى جماد، نفس زر الصفير في الغميضة.
   - للخروج: اضغط الدائرة مرة أخرى، أو تحرك بسرعة، أو اضرب.
   - في هذه المباريات زر الدائرة لم يعد يعمل ترحيباً (Wave).

الإعدادات: BepInEx\config\com.local.boomerangfu.hideseekplus.cfg
- Jiggle = اهتزاز الجماد عند الصفير
- WhistlesForBonus = عدد الصفرات المطلوبة للنقطة (3)
- ChangeDisguiseBonus = نقطة تغيير الشكل أثناء الملاحقة
- EscapeSpeedMultiplier = سرعة الهروب (1.15)
- SpeedMultiplier = سرعة الركض، StaminaSeconds = مدة الستامينا
- CircleDisguise = التخفي بزر الدائرة في المباريات العادية
- Style / WhistleVolume / PanWidth = نوع الصفير وعلوه وقوة توجيهه

[English]

Hide and Seek (hiders only):
1) Whistle: Circle (PS) / B (Xbox) / Q or Backspace. Human-like whistle (4 kinds). The disguise gives a small
   shake with every whistle so seekers can spot it. 3 s cooldown.
   Positional: a hider on the right of the map is heard only from the right speaker, left only from the left.
   On 5.1/7.1: top of the screen = front, bottom = back.
2) Risk bonuses (+1 each, hider must survive the round):
   - whistled 3 times in the round;
   - changed into another object after the hiding time ended (while the seeker hunts).
3) Escape speed: hiders move at 38% of normal speed while hunted (game: 33%).
   Sprint: hold Dash (Cross/R1/L1, A/RB/LB, J/C) while moving: about 80% speed, 1.2 s stamina,
   8 s refill, must refill to 40% after running out. Leaves a dust trail.

Normal matches (free-for-all or teams):
   Press Circle (PS) / B (Xbox) / Q to turn into an object (same button as the whistle). Press again, move fast or attack
   to come out. In these matches the button no longer waves.

Config: BepInEx\config\com.local.boomerangfu.hideseekplus.cfg
Install: extract into the game folder (requires BepInEx, included with Players8).
