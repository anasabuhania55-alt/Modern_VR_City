# Modern VR City — مدينة الواقع الافتراضي الحديثة

مشروع Unity لنظارة **Meta Quest 3** مبني على **Meta XR SDK (All-in-One) v209** و OpenXR و URP.
المشروع منفّذ حسب ملف المقترح `Modern_VR_City_Proposal.docx`.

- **نسخة Unity:** 6000.3.19f1
- **المشهد:** `Assets/ModernVRCity/Scenes/ModernVRCity.unity`
- **منصة البناء:** Android (ARM64، IL2CPP)

## محتوى المدينة (حسب المقترح)

| عنصر المقترح | الموجود في المشهد |
|---|---|
| مباني حديثة (8 مباني بالحد الأقصى) | 8 مباني: Azure Tower، Meridian Offices، Helix Residences (برج ملتوي)، Cascade Terraces (مدرّج بأسطح خضراء)، Orbit Tower (أسطواني)، Cantilever Gallery، Linea Apartments (بلكونات)، Prism Tech Center (سقف شمسي) |
| شوارع وأرصفة | شارع دائري + Main Street + شارعين داخليين، خطوط صفراء وبيضاء، ممرات مشاة (zebra)، أرصفة مرفوعة مع حجر رصيف (curbs) |
| أشجار ومساحات خضراء | Central Park مع نافورة، حدائق خلف المباني، أشجار شوارع، أحواض زرع (planters)، أسيجة نباتية |
| سيارات | 10 سيارات تتحرك على الشارع الدائري (بتوقف قدام اللاعب وقدام بعضها) + سيارات مصفوفة بمواقف على جوانب الشوارع |
| سوق تجاري صغير | City Market: 8 محلات بواجهات ويافطات (Café، Bakery، Books، Fashion، Pharmacy، Grocery، Electronics، Flowers)، بسطات فواكه، بوابة "CITY MARKET" |

## طريقة اللعب (جولة في المدينة)

اللاعب بيبدأ بالـ Central Park. في **10 معالم** (8 مباني + السوق + الحديقة)، وكل معلم إله لوحة معلومات (الاسم، الطول، عدد الطوابق).
لما تقرب من اللوحة بينحسب المعلم ضمن الجولة، وبتطلع رسالة قدامك. بس تزور كل المعالم بتخلص الجولة.

### التحكم بالنظارة (Quest 3 Touch Plus)

| الزر | الوظيفة |
|---|---|
| Left thumbstick | المشي (باتجاه نظرك) |
| Left trigger (مع العصا) | الركض |
| Right thumbstick يمين/يسار | لف بزاوية 45° (snap turn، ما بعمل دوخة) |
| **B** | عرض تقدم الجولة وأقرب معلم ما زرته |
| **Y** | الرجوع للحديقة (نقطة البداية) |

### التحكم بالكمبيوتر (بدون نظارة، للتجربة جوا Unity)

`WASD` مشي · `Shift` ركض · `Q / E` لف · زر الماوس اليمين مع التحريك للنظر · `Tab` التقدم · `R` الرجوع للحديقة

## التشغيل

1. افتح **Unity Hub** ← **Add** ← **Add project from disk** ← اختار المجلد `D:\Modern_VR_City`.
2. افتح المشهد `Assets/ModernVRCity/Scenes/ModernVRCity.unity`.
3. **للتجربة مع النظارة:** شغّل Meta Quest Link (كيبل أو Air Link) واضغط Play.
4. **لتنزيلها على النظارة:** فعّل Developer Mode على النظارة من تطبيق Meta Horizon، وصّل النظارة بالكيبل، وبعدين:
   - من القائمة **Modern VR City ▸ Build Quest APK**، أو **File ▸ Build Profiles ▸ Android ▸ Build And Run**.
   - أو نزّل الـ APK الجاهز: `adb install -r Builds/ModernVRCity.apk`

## قائمة Modern VR City جوا Unity

- **Build City Scene:** بيرجع يبني المدينة كاملة بالكود (المواد والخامات والمشهد). استعمله إذا عدّلت سكربتات البناء.
  > تنبيه: بيمسح التعديلات اليدوية على المشهد. إذا بدك تعدل بإيدك، اعمل نسخة من المشهد أول.
- **Capture Screenshots:** صور للمدينة بمجلد `Screenshots/` (مفيدة للتقرير).
- **Build Quest APK:** بيبني `Builds/ModernVRCity.apk`.

## هيكل المشروع

```
Assets/ModernVRCity/
  Scripts/   VRCityPlayer.cs     حركة اللاعب (OVRInput) + بديل كيبورد وماوس
             CarDriver.cs        قيادة السيارات على مسار، والتوقف للاعب وللسيارات
             CityLandmark.cs     معلم ضمن الجولة
             CityTourManager.cs  الجولة، الرسائل قدام اللاعب، أزرار B و Y
  Editor/    CityBuilder.*.cs    مولّد المدينة (شوارع، مباني، حديقة، سوق، سيارات، Meta rig)
             CityCapture.cs      الصور
             QuestBuild.cs       بناء الـ APK
  Tests/     CityPlayModeTests.cs  اختبارات Play Mode (السير، الاصطدام، توقف السيارات، الجولة)
  Scenes/    ModernVRCity.unity
  Generated/ خامات ومواد ومجسمات بيولّدها CityBuilder
```

## الأداء على Quest 3

- كل المدينة static batched، والخامات صغيرة (256px) ومولّدة بالكود.
- URP Mobile: MSAA 4x، HDR off، shadow distance 50 m، render scale 1.0.
- ما في lightmap baking: الإضاءة شمس realtime + ambient من 3 ألوان (trilight) + cubemap للانعكاسات.
