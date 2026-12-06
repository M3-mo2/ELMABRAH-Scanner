# Architecture

ELMABRAH Scanner is split into a headless library and a thin WPF shell. The split is a
correctness boundary, not a packaging detail: everything measurable is testable without a
window, and everything drawn is a binding over a view-model.

## Core vs App

**`Elmabrah.Core`** (`netstandard2.0`) has no WPF reference. It owns the three enhancement
operators, the analyser, the pipeline, the export plan and the export writer. It can be
built and tested on Linux, which is what CI does. Magick.NET is the only imaging dependency.

**`Elmabrah.App`** (`net48`, WPF) owns the shell, the first-run story, the workspace, the
services (`INavigationService`, `IDialogService`, `IProcessingService`, `IToastService`,
`IAppSettings`) and the Arabic copy in `Strings/Ar.cs`. The composition root is built by hand
in `App.xaml.cs`; there is no container library. Views are MVVM: XAML binds to view-models,
and code-behind is limited to input translation (zoom, pan, divider, drag-out, keyboard).

## The pipeline

`EnhancementPipeline.ProcessAsync` reports `IProgress<ProcessingStage>` through five stages:

1. **Loading** — the source stream is copied into memory.
2. **Analyzing** — statistics are measured and, when the choice is `auto`, the analyser picks
   an operator.
3. **Enhancing** — a clone is passed to the chosen `IEnhancement`.
4. **Encoding** — the result is encoded as lossless PNG and as JPEG at quality 95.
5. **Writing** — the encoded forms and the `EnhancedImage` are returned for export.

The pipeline honours a `CancellationToken` between stages and inside each operator.

## Where the analyser sits

`MagickStatisticsReader` adapts a Magick image to the Magick-independent `IImageStatistics`
contract (mean, standard deviation, range, histogram, clipped tails). `RadiographAnalyzer`
sits between that reader and `EnhancementCatalog`: it is pure, deterministic, and returns a
`Recommendation` with an operator kind, a confidence and a formal Arabic reason. It reads no
files and touches no pixels. Dark images lean toward `detail`, washed or low-contrast images
toward `normalize`, balanced images toward `clahe`, and degenerate images fall back to
`normalize`. The same pure function is used by the onboarding auto-run, the workspace
recommendation panel, and the tests.

## Why the source bytes are never mutated

The original file is the medical record. The pipeline opens it read-only, reads the bytes into
memory, decodes a `MagickImage`, and enhances a clone. The source `MagickImage` is disposed
without being changed. Operators receive only the clone, and `IEnhancement.Apply` documents
that contract. Export writers resolve a sibling `-enhanced` name and create it with
`FileMode.CreateNew`, so an existing file—including the original—cannot be overwritten.

## Threading rules

- The WPF dispatcher thread owns every `ObservableObject`, collection, command, binding and
  `ImageSource` that the UI reads.
- Image decoding, analysis, enhancement, encoding and file writing run off the dispatcher
  through `async`/`await` and `Task.Run`; continuations return to the dispatcher with
  `ConfigureAwait(true)` where view-model state is touched.
- WPF bitmaps created off the UI thread are frozen before they are handed to bindings.
- `IProgress<ProcessingStage>` is created on the dispatcher, so stage text is marshalled back
  safely.
- Cancellation flows through `CancellationTokenSource`; the workspace and onboarding cancel
  buttons only signal it, and the pipeline observes it at every stage.
- The test project never touches WPF; it runs the core on the .NET 8 test host.
