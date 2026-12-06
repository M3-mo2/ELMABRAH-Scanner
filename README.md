# ELMABRAH Scanner

## العربية

**ELMABRAH Scanner** تطبيق سطح مكتب لنظام Windows 7 SP1 وما بعده، يعمل على .NET Framework 4.8،
ويحسّن صور الأشعة (الراديوجراف) بمعالجات جودة من ImageMagick. يختار المستخدم الخوارزمية بنفسه،
أو يتركها لتحليل صغير يقرأ الصورة ويقترح الأنسب لها مع سبب واضح بالعربية.

التطبيق يعمل دون اتصال بالإنترنت، ولا يحتاج إلى مثبّت ولا إلى صلاحيات مسؤول، ولا يعدّل الملف
الأصلي مطلقاً. لا يوجد إرسال أو مزامنة أو قياس عن بُعد: كل شيء يبقى على الجهاز.

### المعالجات الثلاث

| المعرّف | الاسم العربي | ماذا يفعل | متى يكون مناسباً |
|---|---|---|---|
| `clahe` | توازن الأنسجة | تباين محلي بتقييد القص (`-clahe 40x40%+128+2`) | الصورة المتوازنة والأنسجة الكثيفة |
| `normalize` | التطبيع التبايني | تطبيع ثم مدّ التباين مع قص 1% من الطرفين | الصورة الباهتة أو منخفضة التباين |
| `detail` | إبراز التفاصيل | رفع الدرجات المتوسطة (`gamma 1.3`) ثم مدّ التباين | الصورة الداكنة أو ناقصة التعريض |

الخيار الرابع في الواجهة هو **ذكي (توصية تلقائية)**، وهو ليس معالجاً رابعاً بل يترك القرار
للمحلّل.

### كيف يقرر المحلّل

يقرأ المحلّل إحصاءات الصورة فقط: المتوسط، والانحراف المعياري، والمدى، والهستوجرام، ونسب
البكسلات المقصوصة عند الطرفين. القرار حتمي ونقي ولا يعتمد على الشبكة:

- الصورة الداكنة (متوسط منخفض أو ظلال مقصوصة) تُقترح لها **إبراز التفاصيل**.
- الصورة الباهتة أو منخفضة التباين (متوسط مرتفع أو انحراف صغير أو مدى ضيق) تُقترح لها
  **التطبيع التبايني**.
- الصورة المتوازنة تُقترح لها **توازن الأنسجة**.
- الصورة شبه الخالية من البيانات تُقترح لها **التطبيع التبايني** كخيار آمن.

وتُعرض التوصية مع سببها في لوحة الخوارزميات، وتُستخدم أيضاً في أول تشغيل تلقائياً.

### مسارا البناء

**المسار الأول: مخرجات GitHub Actions.** كل دفعة إلى الفرع الرئيسي تشغّل سير العمل
`.github/workflows/ci.yml` على `windows-latest`، فيبني الحل ويشغّل الاختبارات وينشر نسخة
محمولة، ثم يرفع:

- `elmabrah-portable`: ملف مضغوط يحتوي `Elmabrah.App.exe` وكل تبعياته، ومكتبات
  Magick.NET الأصلية لنظامي 32 و64 بت، وملف `RUNNING.txt`.
- `elmabrah-screenshots`: لقطات الشاشة المولّدة حديثاً.

**المسار الثاني: البناء محلياً على Windows.** ثبّت .NET SDK 8 ثم:

```bat
dotnet restore Elmabrah.sln
dotnet build Elmabrah.sln -c Release
dotnet test tests\Elmabrah.Core.Tests -c Release
dotnet publish src\Elmabrah.App -c Release -o dist\portable
```

ثم انقر نقراً مزدوجاً على `dist\portable\Elmabrah.App.exe`. لا يوجد مثبّت. يلزم
[.NET Framework 4.8](https://dotnet.microsoft.com/download/dotnet-framework/net48).

على Linux يمكن بناء `Elmabrah.Core` وتشغيل اختباراته فقط؛ واجهة WPF لا تعمل هناك. أداة
اللقطات `tools/Elmabrah.Shots` هي تطبيق WPF أيضاً، لذلك تعمل على Windows فقط.

### بنية المجلدات

```
src/Elmabrah.Core/       المعالجات والمحلّل وخط المعالجة والتصدير (netstandard2.0)
src/Elmabrah.App/        واجهة WPF والصفحات والخدمات والنصوص العربية (net48)
tests/Elmabrah.Core.Tests/  اختبارات xunit تعمل على net8.0
tools/Elmabrah.Shots/    أداة لقطات الشاشة بلا واجهة (net48)
docs/                    الوثائق، ومنها SPEC.md وARCHITECTURE.md وNON_GOALS.md
docs/screenshots/        نسخ اللقطات التي يراجعها المالك (يولّدها سير العمل)
packaging/RUNNING.txt    تعليمات التشغيل التي تُضاف إلى ملف النشر المضغوط
.github/workflows/       البناء والاختبارات والنشر واللقطات
```

### خارج النطاق

لا DICOM، ولا PACS أو HL7، ولا سحابة أو حسابات أو تراخيص، ولا قياس عن بُعد، ولا اتصال
بالإنترنت وقت التشغيل. القائمة الكاملة في [`docs/NON_GOALS.md`](docs/NON_GOALS.md).

### لقطات الشاشة

تولّد مهمة `screenshots` في Actions الصور الحقيقية للواجهات بالسمة الحقيقية. تُحفظ النسخ
المراجعة في `docs/screenshots/` عندما يقرر المالك تثبيتها؛ أما النسخ الطازجة فتُرفع كأثر
`elmabrah-screenshots` في كل تشغيل.

---

## English

**ELMABRAH Scanner** is a Windows 7 SP1 desktop application on .NET Framework 4.8 that
enhances radiographs with ImageMagick quality operators. The user picks an operator, or lets a
small analyser read the image and recommend the one that suits it, with a reason in formal
Arabic.

It runs offline, needs no installer and no administrator rights, and never modifies the
original file. There is no upload, sync, or telemetry: nothing leaves the machine.

### The three operators

| id | Arabic name | What it does | When it is right |
|---|---|---|---|
| `clahe` | توازن الأنسجة | Local contrast with clip limit (`-clahe 40x40%+128+2`) | Balanced images and dense tissue |
| `normalize` | التطبيع التبايني | Normalise, then stretch with a 1% tail trim | Washed or low-contrast images |
| `detail` | إبراز التفاصيل | Lift mid-tones (`gamma 1.3`), then stretch | Dark or underexposed images |

The fourth choice in the interface, **ذكي (توصية تلقائية)**, is not a fourth operator; it hands
the decision to the analyser.

### How the analyser decides

The analyser reads only image statistics: mean, standard deviation, range, histogram, and the
clipped fractions at both ends. The decision is pure and deterministic, with no network access:

- A dark image (low mean or many clipped shadows) suggests **detail**.
- A washed or low-contrast image (high mean, small deviation, narrow range) suggests
  **normalize**.
- A balanced image suggests **clahe**.
- An image with almost no usable data falls back to **normalize** as the safe choice.

The recommendation and its reason appear in the algorithms panel, and the first run uses it
automatically.

### Two build paths

**Path one: GitHub Actions artefacts.** Every push runs `.github/workflows/ci.yml` on
`windows-latest`, which builds the solution, runs the tests, publishes a portable folder, and
uploads:

- `elmabrah-portable`: a zip with `Elmabrah.App.exe`, all dependencies, the native Magick.NET
  libraries for both 32-bit and 64-bit Windows, and `RUNNING.txt`.
- `elmabrah-screenshots`: freshly rendered screenshots.

**Path two: build locally on Windows.** Install .NET SDK 8, then:

```bat
dotnet restore Elmabrah.sln
dotnet build Elmabrah.sln -c Release
dotnet test tests\Elmabrah.Core.Tests -c Release
dotnet publish src\Elmabrah.App -c Release -o dist\portable
```

Double-click `dist\portable\Elmabrah.App.exe`. There is no installer.
[.NET Framework 4.8](https://dotnet.microsoft.com/download/dotnet-framework/net48) is required.

On Linux you can build `Elmabrah.Core` and run its tests, but the WPF shell does not run there.
The screenshot tool `tools/Elmabrah.Shots` is also a WPF application and therefore runs only on
Windows.

### Folder layout

```
src/Elmabrah.Core/       operators, analyser, pipeline and export (netstandard2.0)
src/Elmabrah.App/        WPF shell, pages, services and Arabic copy (net48)
tests/Elmabrah.Core.Tests/  xunit tests on net8.0
tools/Elmabrah.Shots/    headless screenshot renderer (net48)
docs/                    specification, architecture, non-goals and screenshots
docs/screenshots/        reviewed copies of the rendered PNGs (produced by CI)
packaging/RUNNING.txt    running instructions added to the portable zip
.github/workflows/       build, test, publish and screenshots
```

### Non-goals

No DICOM, no PACS or HL7, no cloud, accounts or licensing, no telemetry, and no runtime
internet dependency. The full list lives in [`docs/NON_GOALS.md`](docs/NON_GOALS.md), so future
work does not drift.

### Screenshots

The `screenshots` job in Actions renders the real views with the real theme. Reviewed copies
are kept in `docs/screenshots/` when the owner chooses to pin them; fresh copies are uploaded
as the `elmabrah-screenshots` artefact on every run.
