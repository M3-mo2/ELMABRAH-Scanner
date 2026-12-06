# ELMABRAH Scanner — the contract

A Windows 7 desktop application that enhances radiographs (X-ray images) using ImageMagick
quality operators, chosen either by the user or by a small analyser that reads the image and
recommends the operator that suits it.

Everything in this document is binding. If a task needs something that contradicts it, stop and
write `NEEDED ELSEWHERE:` in your report rather than improvising.

---

## 1. Platform — non-negotiable

- **Windows 7 SP1 must run the shipped binary.** That means `.NET Framework 4.8`, not .NET 6/8.
- **WPF**, C# with `<LangVersion>latest</LangVersion>` (the compiler is modern even though the
  runtime is 4.8). No APIs that only exist on Windows 10/11 (no `Windows.UI.*`, no
  `Microsoft.UI.*`, no `System.Text.Json` — use `Newtonsoft.Json` or `DataContractJsonSerializer`).
- **Magick.NET** for all image work. Pin one version that ships a `netstandard2.0`/`net48`
  build and works on Windows 7 (ImageMagick 7 needs Win7 SP1; that is the floor we accept).
  Magick.NET-Q16-AnyCPU is the package; keep the native binaries next to the exe
  (`Content` + `CopyToOutputDirectory`).
- File dialogs: `Microsoft.Win32.OpenFileDialog` / `SaveFileDialog`. Clipboard: `System.Windows.Clipboard`.
  Share: `System.Windows.Forms` shell after handing off an STA thread — or simply
  `Process.Start("explorer.exe", "/select," + path)`, which is enough on Win7.
- The app must start on a machine with **no internet and no install privileges** (portable exe folder).

## 2. The image work — `Elmabrah.Core`

A separate `netstandard2.0` library with **no WPF reference at all**, so it can be unit-tested
headlessly (it is tested on Linux in CI and locally; Magick.NET runs there too).

Three operators, named after what they do to the picture, each mapping to ImageMagick semantics
the owner already validated by hand:

| id | Arabic name | ImageMagick equivalent | intent |
|---|---|---|---|
| `clahe` | توازن الأنسجة | `-clahe 40x40%+128+2` | local contrast; the default for dense tissue |
| `normalize` | التطبيع التبايني | `-normalize -contrast-stretch 1%x1%` | stretch the histogram, drop a 1 % tail on both ends |
| `detail` | إبراز التفاصيل | `-gamma 1.3 -contrast-stretch 1%x1%` | lift mid-tones, then stretch |

Requirements:

- `IEnhancement` with `Id`, `ArabicName`, `ArabicDescription`, `Apply(MagickImage, CancellationToken)`.
  **Never mutate the source image** — clone first. The original bytes are the medical record.
- `clahe` uses Magick.NET's CLAHE when the version exposes it; otherwise implement CLAHE in the
  library (8×8 tiles, clip limit 2.0, bilinear interpolation) and unit-test it against a synthetic
  gradient. A missing API is not an excuse for a wrong operator.
- `normalize` and `detail`: `Normalize()` then `ContrastStretch(0.01, 0.01, 0, null)` — verify the
  Magick.NET signature and match the percentages exactly.
- Preserve the source bit depth when it is 16-bit; never silently convert 16-bit radiographs to 8-bit
  before enhancement.
- `RadiographAnalyzer`: reads the histogram and returns a `Recommendation`
  (`SuggestedId`, `Confidence`, `Reason` in Arabic) — dark/washed/mid-tone/degenerate cases.
  This is what makes the app "smart"; it must be pure, deterministic and tested.
- `EnhancementPipeline`: takes one image (or many), a chosen operator id or `auto`, reports
  `IProgress<ProcessingStage>` (`Loading`, `Analyzing`, `Enhancing`, `Encoding`, `Writing`),
  honours cancellation, and returns the enhanced image as both `MagickImage` and encoded bytes.
- `ExportPlan`: PNG (lossless, default), JPEG at 95, TIFF for archival; the export writer adds a
  sibling suffix `-enhanced` and never overwrites the original.

## 3. The application — `Elmabrah.App`

**MVVM, no code-behind logic.** `CommunityToolkit.Mvvm` (netstandard2.0) is allowed; nothing else
that drags in a UI framework. Views talk to view-models through bindings and commands only.
One `INavigationService`, one `IDialogService`, one `IProcessingService` — all injected from a
composition root built by hand (no container library needed, but a tiny `ServiceProvider` is fine).

### 3.1 First run — the story the owner asked for

Shown once, when `%APPDATA%\Elmabrah\settings.json` has no `onboardingCompleted`.

1. **Welcome** — the app name, a short paragraph in formal Arabic: it is a specialist tool for
   enhancing radiographs, it carries several enhancement algorithms that can be switched, it works
   offline and never modifies the original file. Beneath the paragraph, centred and quiet:
   **«تم بناء هذا التطبيق بالكامل بواسطة محمد شريف»**. One primary button: **متابعة**.
2. **First scan** — the headline **ابدأ الآن بتحسين أول صورة أشعة**, a large drop zone and a
   button that opens the file dialog. Importing one image starts the processing overlay.
3. **Result** — the original and the enhanced side by side with a comparison slider, then the line
   **هل أعجبتك الصورة؟ اضغط متابعة لاستخدام التطبيق والتحكم في نوع خوارزمية التحسين** and a
   **متابعة** button that opens the workspace and marks onboarding complete.

### 3.2 Workspace

- A slim top bar of **icons with their وظيفة under each one**: استيراد · الخوارزميات · المعالجة ·
  المقارنة · تصدير · مشاركة. RTL order, light-blue active state.
- Left: a thumbnail rail of everything imported with per-image status (جاهزة / تُعالَج / تمت / فشلت).
- Centre: the viewer. A big comparison surface with a draggable divider between **الأصل** and
  **المحسّن**; zoom (wheel + buttons), fit, 1:1, pan by drag, and arrow-key navigation between images.
- **Import** opens a multi-select dialog (png, jpg, jpeg, tif, tiff, bmp, webp — plus DICOM is
  explicitly out of scope, say so in the UI) and accepts drag-and-drop from Explorer anywhere on
  the window.
- **Algorithms** opens a picker: the three operators with a one-line Arabic description each, plus
  **ذكي (توصية تلقائية)**; the picker shows the analyser's recommendation for the selected image
  and why. Switching the operator re-processes on demand.
- **Process** asks first: **كل الصور** or **الصورة المحددة فقط** — a small modal, never a silent
  bulk run. Then the staged overlay: **جارٍ معالجة الصورة…** → **جارٍ تحسين الجودة…** →
  **جارٍ تجهيز النتيجة…**, with a determinate bar when the count is known and a cancel button.
- **Export** writes the enhanced file(s) next to the original by default, or to a folder the user
  picks; a toast names exactly how many files were written and where.
- **Share** copies the enhanced file to the clipboard as a file drop and offers
  «إظهار في المجلد» (Explorer /select). Dragging a thumbnail **out** of the window must start a
  real FileDrop drag so it can be dropped into any other app.

### 3.3 Look

Dark, modern, calm — the kind of thing a hospital would not be embarrassed by, and a light blue
that is unmistakably medical rather than consumer.

```
background   #070B10      surface      #0E1620      surface alt  #121C28
border       #1C2A3A      accent       #7CC4FF      accent deep  #3B82F6
text         #EAF2FB      muted        #8FA6BF      danger       #FF6B6B
radius       12 (control) 16 (card) 24 (panel)      spacing 4/8/12/16/24/32
font         "Segoe UI, Tahoma" — Win7-safe, Arabic-capable fallback chain
```

- No emoji anywhere. Icons are `Path` geometries or text glyphs from a small vector icon set defined
  once; every icon carries its label underneath in the top bar.
- Every state has a visual: hover, pressed, disabled, busy, error. Nothing flashes.
- Motion is minimal and honest — fades of 150–200 ms, no bouncing, no particle effects.
- All copy is formal Arabic (فصحى). No colloquialisms, no Latin words in the UI except the app name
  and file formats.
- Numbers use a fixed-figure font feature so progress and sizes do not jitter.

## 4. Quality gates

- `dotnet build` of the solution succeeds with **zero warnings-as-errors** violations on
  `net48` (the app) and `netstandard2.0` (core) — cross-compilation from Linux is used in CI.
- `Elmabrah.Core.Tests` (xunit, run on `net8.0`) is green, and covers: each operator on a synthetic
  radiograph (checks that contrast/entropy actually improve and that the source is untouched),
  16-bit preservation, cancellation, the analyser's four branches, export naming.
- `Elmabrah.Shots` renders every screen to PNG at 1440×900 for review, headless, on Windows CI.
- `.github/workflows/ci.yml`: build → test → publish (portable, win-x86 + anycpu) → shots → upload
  artifacts. The workflow must be runnable by anyone who forks the repo.
- Arabic README that explains what the app does, the three operators, how to build, and the
  non-goals (no DICOM, no PACS, no cloud, no telemetry).

## 5. Non-goals (write them down, do not build them)

- DICOM parsing, PACS/HL7, hospital integration.
- Cloud sync, accounts, licensing, telemetry.
- Batch folders other than a flat multi-select import.
- Any dependence on internet at runtime.
