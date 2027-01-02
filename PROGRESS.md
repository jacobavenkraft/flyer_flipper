# Flyer Flipper — Progress log

Last updated: 2027-01-02

This is a session-resume checkpoint. Read this first (then `PLAN.md`) to pick up where we left off.

---

## Current status

**Slice 1: DONE — approved** (commit `3f74297`).
**Slice 2: DONE — approved** (commit `5e3192b`).
**.NET 10 migration: DONE — approved** (commit `7207f3d`).
**Slice 3: DONE — approved** (commits `a9dfade`, fixes `f281bc9`).
**Slice 4a (hybrid image store refactor): DONE — approved** (commit `88128bc`).
**Slice 4b (pipeline pass-through): DONE — approved** (commit `24abec8`).
**Slice 5 (processor tabs + grayscale + resize + image scaling): DONE — approved** (commit `086a335`). Design choices: PLAN.md decision 15.
**Slice 6 (settings persistence): DONE — approved** (commit `69d1396`). Design choices: PLAN.md decision 16.
**Slice 7 (polish + Linux verification): DONE — MVP ACCEPTED by the user 2026-09-20.**
**Slices 8–12: DONE — committed and confirmed by the user 2026-09-20.** Custom window chrome
(`ad63d1e`), flip + rotate (`8419bfe`), channel map (`5af91b5`), colour invert (`e002bbd`), folder
browse button (`3a84a42`). All post-MVP work. Suite at **371/371** on both platforms, both AOT
publishes clean.
**Slice 13 (warp processor, percentage-based, uncapped): DONE — committed (`3b248fe`) and approved
by the user 2026-11-27.** Suite at **423/423** on both platforms, both AOT publishes clean.
**Slice 14a (save current image): DONE — committed (`d1fe2a4`) and approved by the user 2026-11-28.** Suite at
**510/510** on both platforms, both AOT publishes clean.
**Slice 14b (export all): DONE — committed (`4e17e98`; review changes `d7d0137`, `d4fa9de`, `8460dae`, `e303519`) and approved by the user 2026-11-29.**
Suite at **573/573** on both platforms after the 2026-11-29 review changes, both AOT publishes clean.
**Slice 15 (source-selection options): DONE — committed (`f9fb65b`; follow-up fixes `24e6fc2`) and approved by the user 2026-12-06.**
All manual checks passed, including the four follow-up fixes (list overlap, click flash, label alignment,
narrow-panel overflow). Suite at **631/631** on both platforms.
**Slice 16 (large-folder thumbnail performance): DONE — committed (`d2e26f3`; follow-ups `9dfa764`, `39a96ed`, `c014db2`, `f84ad59`) and approved by the user 2026-12-06.**
Virtualized grid, thumbnail cap, reduced-size decoding, and the garbage-collection follow-ups for loading,
scrolling and exporting. Suite at **661/661** on both platforms.
**Slice 17 (resizable controls panel): DONE — committed (`f4387a6`) and approved by the user 2026-12-06.**
A splitter between the controls and the images (decision 31). Suite at **670/670** on both platforms; win-x64 AOT
publish clean.
**Slices 18a–18f (fully customizable pipeline): designed 2026-12-06 (PLAN.md decision 32).**
**Slice 18a (step model under the hood): DONE — committed (`1d32ee2`) and approved by the user 2026-12-11.** Suite at **692/692**.
**Slice 18b (the list replaces the tabs): DONE — committed (`e5d68ba`) and approved by the user 2026-12-12.** Suite at **693/693**.
**Slice 18c (reorder): DONE — committed (`c71586c`) and approved by the user 2026-12-12.** Suite at **703/703**.
**Slice 18d (add, remove, duplicate, rename): DONE — committed (`f6ac699`) and approved by the user 2026-12-13.** Suite at **733/733** on Windows and Linux (WSL); win-x64 AOT publish clean. Rename typing bug (found in the user's check) fixed, see the 18d section.
**Slice 18e (named presets): DONE — committed (`95bbb4f`) and approved by the user 2026-12-13.** Suite at **802/802** on Windows and Linux (WSL); win-x64 AOT publish clean. Fixed after the user's checks: the Presets button opened nothing, then the menu did not show presets saved while the app ran (see the 18e section).
**Slice 18f (drag-and-drop reorder): DONE — committed (`33060d9`) and approved by the user 2026-12-13. The Slice 18 series is complete.** Suite at **815/815** on Windows and Linux (WSL); win-x64 AOT publish clean.
**Investigated 2026-12-13 (see the section at the end):** neither is a bug; both are as designed. (1) The store fills thumbnails in the background up to its memory cap and remakes every held one after a pipeline change (decision 30b, c, e). (2) Export writes one image at a time by design (Slice 14b). Change made (user's choice): the thumbnail cap can be set in `settings.json` only (default back at **256 MB** after trying 64 MB) (`"thumbnails": { "cacheMegabytes": N }`, always written by the app with the value in effect, so it can be found). No further limit on thumbnail filling for now (user, 2026-12-13); export parallelism became Slice 19 (done).
**Slice 19 (parallel Export All, decision 33): DONE — committed (`3086c83`) and approved by the user 2026-12-19.** The user found it much faster. Suite at **839/839** on Windows and Linux (WSL); win-x64 AOT publish clean. See the Slice 19 section at the end.
**Linux check of the current build (through Slice 19): approved by the user 2026-12-19.** `linux-x64` AOT publish inside WSL (`dotnet publish src/FlyerFlipper.App -r linux-x64 -c Release --artifacts-path /tmp/ff-linux`), run under WSLg. Publish clean apart from NuGet warning NU1903 (`Microsoft.DotNet.ILCompiler` 10.0.12, advisory GHSA-p3jp-9v83-76w9): WSL still has SDK 10.0.401, while Windows has 10.0.405, whose build shows no such warning; updating the WSL SDK (`dotnet-install.sh --channel 10.0`) is offered, not done.
**Slice 20 (keyboard navigation in the grid, decision 34): DONE — committed (`6bd33c9`, hover change `41a2eac`) and approved by the user 2026-12-26.** Suite at **851/851** on Windows and Linux (WSL). See the Slice 20 section at the end.
**Slice 21 (remember the controls panel size, amends decision 31e): DONE — approved by the user 2026-12-26 (commit `a1b64b0`).** Suite at **866/866** (after the drag-end change for smooth dragging); win-x64 AOT publish clean. See the Slice 21 section at the end.
**Slice 22 (choose the theme from the View menu, amends decision 18): DONE — approved by the user 2026-12-26 (commit `9531fed`).** Suite at **879/879** on Windows and Linux (WSL); win-x64 AOT publish clean. See the Slice 22 section at the end.
**Slice 23a (Grain processor, decision 35): APPROVED by the user 2026-12-27; committed (bdd5412, 2115386, 3b887d8).** Suite at **917/917** on Windows and Linux (WSL); win-x64 AOT publish clean. Next: 23b (glitch bands), 23c (block displacement), then palette remap (its decisions are recorded in PLAN.md's Future enhancements). See the Slice 23a section at the end.
**Slice 23b (Glitch bands processor, decision 35): APPROVED by the user 2026-12-27; committed (67a914f).** Suite at **948/948** on Windows and Linux (WSL); win-x64 AOT publish clean. See the Slice 23b section at the end.
**Slice 23c (Block displacement processor, decision 35): APPROVED by the user 2026-12-27; committed (69ae3ee).** Suite at **978/978** on Windows and Linux (WSL); win-x64 AOT publish clean. See the Slice 23c section at the end.
**Slice 24a (Palette remap with a fixed palette, decision 36): DONE — approved 2026-12-28** (commit `8239058`). See the Slice 24a section at the end.
**Saving edits that change no output (fix before 24b): DONE** (commit `9515d7d`; the user went on to 24b).
**Slice 24b (matching colours in the original image): DONE — approved 2026-12-28** (commit `64ee096`). See the Slice 24b section at the end.
**Slice 24c (detecting colours, adjusting them per image): APPROVED 2026-12-28, checked by the user on Windows and Linux; committed (`a420cc0`, DI refactor `9d8f27b`).** 
**Slice 24d (averaging the palette across all images; last of the palette remap): APPROVED and committed 2026-12-28 (`ff9f7cd`).** Decision 36 is complete.
**Slice 25 (Resize modes, decision 37): DONE — approved by the user 2026-12-28.** Suite at **1127/1127** on Windows and Linux (WSL); win-x64 AOT publish clean. See the Slice 25 section at the end.
**Slice 26 (shared commit behavior for number boxes, a refactor): DONE — approved by the user 2026-12-28 (commit `3a749dc`).** Suite at **1133/1133** on Windows and Linux (WSL); win-x64 AOT publish clean. See the Slice 26 section at the end.
**Slice 27 (the colour pickers' number boxes wait for a commit): DONE — approved by the user 2026-12-29 (commit `cca1718`).** Suite at **1140/1140** on Windows and Linux (WSL); win-x64 AOT publish clean. See the Slice 27 section at the end.
**Slice 28 (one behavior for dragging windows, a refactor): DONE — approved by the user 2026-12-29 (commit `01ad2af`).** Suite at **1147/1147** on Windows and Linux (WSL); win-x64 AOT publish clean. See the Slice 28 section at the end.
**Slice 29 (the Names box commits through a behavior, a refactor): DONE — approved by the user 2026-12-29 (commit `a89013f`).** Suite at **1152/1152** on Windows and Linux (WSL); win-x64 AOT publish clean. See the Slice 29 section at the end.
**Slice 30 (the resize grips' behavior, a refactor): DONE — approved by the user 2026-12-29 (commit `22f3446`).** Suite at **1162/1162** on Windows and Linux (WSL); win-x64 AOT publish clean. See the Slice 30 section at the end.
**Slice 31 (closing the Export dialog from its view model, a refactor): DONE — approved by the user 2026-12-29 (commit `018c49f`).** Suite at **1165/1165** on Windows and Linux (WSL); win-x64 AOT publish clean. See the Slice 31 section at the end.
**Slice 32 (the image keys as a behavior, a refactor): DONE — approved by the user 2026-12-29 (commit `0f04bb7`).** Suite at **1174/1174** on Windows and Linux (WSL); win-x64 AOT publish clean. See the Slice 32 section at the end.
**Slice 33 (keys in the drop-downs, and keys by focus): DONE — approved by the user 2027-01-01 (commits `8269dc0`, `26a79bc`, `7e6b891`).** Suite at **1191/1191** on Windows and Linux (WSL); win-x64 AOT publish clean. See the Slice 33 section at the end.
**Slice 34 (the thumbnail grid's behaviors, a refactor): DONE — approved by the user 2027-01-01 (commit `c9bf74b`).** Suite at **1210/1210** on Windows and Linux (WSL); win-x64 AOT publish clean. See the Slice 34 section at the end.
**Slice 35 (the title bar's buttons as a behavior, a refactor): DONE — approved by the user 2027-01-01 (commit `c94289e`).** Suite at **1216/1216** on Windows and Linux (WSL); win-x64 AOT publish clean. See the Slice 35 section at the end.
**Slice 36 (renaming a step in place as behaviors, a refactor): DONE — approved by the user 2027-01-01 (commit `190aee0`).** Suite at **1232/1232** on Windows and Linux (WSL); win-x64 AOT publish clean. See the Slice 36 section at the end.
**Slice 37 (dragging steps to reorder them as a behavior, a refactor): DONE — approved by the user 2027-01-01 (commit `3c032e2`).** Suite at **1239/1239** on Windows and Linux (WSL); win-x64 AOT publish clean. See the Slice 37 section at the end.
**Slice 38 (the Presets menu without code-behind, a refactor): DONE — approved by the user 2027-01-02 (commit `0afd552`).** Suite at **1244/1244** on Windows and Linux (WSL); win-x64 AOT publish clean. See the Slice 38 section at the end. Nothing is in progress; the next piece of work is the user's choice.
**Old open items closed (user, 2026-12-19)** — every leftover unticked box from Slices 7–13 is ticked, each with its reason. One change came out of it, **approved by the user 2026-12-26**: the main window is no longer hidden while its position is restored **on Windows** (`WindowPlacementTracker`: `hideWhileRestoring` = `!OperatingSystem.IsWindows()`). Windows honours the pre-show position, so the ~150 ms hide only delayed the window; Linux keeps it, and the user confirmed the Linux startup jump is gone. The restore check still runs everywhere. Dialogs were already shown at once on Windows. Suite **841/841** on Windows and WSL. *Manual check:* on Windows the window appears at once in its saved place (and maximized when saved so), with no blank moment.
**Raised once the Slice 18 series was finished (user, 2026-12-12) — both settled:** thumbnails by the 2026-12-13 investigation (as designed; cap settable in `settings.json`), export by Slice 19 (parallel Export All). See PLAN.md "After Slice 18":
1. **Thumbnails processed far beyond what is visible.** At startup, and again every time the processors change, 1800+ thumbnails seem to be processed, though the grid is virtualized. Expected: only the visible page, plus perhaps a page or two above and below.
2. **Export does not look parallel.** In the debugger, image after image is processed on the same thread; expected several images processing on several threads at once.

**Build machine note (2026-12-12):** a Visual Studio update replaced its own SDK 10.0.401 with 11.0.101, which broke the build against `global.json` (10.0.100, `latestFeature`). The user reinstalled SDK 10 standalone (now 10.0.405), which VS updates leave alone. The pin was kept deliberately (`LangVersion latest` would otherwise differ between Windows and WSL).

Old Slice 7 status line, kept for the record:
**Slice 7 (polish + Linux verification): WAS IN PROGRESS** (started 2026-09-18; resumed 2026-09-20). Linux environment: **WSL2** (user's choice), Ubuntu 26.04.1. Automated verification is **green on both platforms** — 275/275 tests on Windows and Linux, clean AOT publish for `win-x64` and `linux-x64`. The user's first Linux smoke test found two real defects (theme, window placement); both are **fixed and verified**, and it is back with the user for re-verification and MVP acceptance.

Design decided before Slice 4 (PLAN.md decision 14): hybrid store — thumbnails for all images, full-size sliding window (current ± 1) loaded only in single view, no byte budget. Original Slice 4 split into 4a (store, no behavior change) and 4b (pipeline pass-through inside the store).

Slice 6 was approved by the user on 2026-09-18. *(Superseded:)* Slice 7 was later committed and the MVP accepted by the user on 2026-09-20 (see the status list above).

---

## Where the work lives

- Plan: `D:\001_source\flyer_flipper\PLAN.md` (source of truth for scope + slices + decisions).
- Code: `D:\001_source\flyer_flipper\` (git repo, branch `main`).
- Memories that constrain how I collaborate on this project: `C:\Users\jacob\.claude\projects\D--001-source\memory\MEMORY.md`. Key ones:
  - `feedback_plan_future_enhancements.md` — non-MVP items go into a "Future enhancements" section of `PLAN.md`.
  - `feedback_honor_user_selections.md` — after `AskUserQuestion` selections, honor them literally; ask a follow-up if ambiguous.
  - `feedback_per_slice_manual_verification.md` — every slice ends with a STOP gate; the user builds/runs/evaluates before I start the next slice.
- Permission allowlist: `D:\001_source\.claude\settings.json` (24 rules for `dotnet` verbs + read-only PowerShell/Bash).

---

## Decisions locked in (see PLAN.md table for full detail)

.NET 10 (was .NET 9 through Slice 2), Avalonia 11.3.22 (was 11.2.4), Fluent theme + Inter font, compiled bindings, `PublishAot=true`, `Microsoft.Extensions.Hosting.Host.CreateApplicationBuilder` for DI, CommunityToolkit.Mvvm source generators, SkiaSharp 2.88.9 for imaging (pinned to Avalonia.Skia's version), xUnit + Moq for tests, JSON settings persistence (Slice 6). Future native-plugin story: unmanaged DLLs loaded via `NativeLibrary` + wrapped via `ComWrappers` — in-process, AOT-safe.

---

## Slice 1 — what shipped (approved)

- Solution + 6 projects per `PLAN.md` layout; `global.json` pinned SDK 9.0.0 with `latestFeature` rollForward (now 10.0.100 — see migration section).
- `Core/Layout`: `LayoutOrientation`, `ILayoutModeService`, `LayoutModeService`. `Core/Application/IApplicationShutdown`.
- `App`: composition root in `Program.cs` (`Host.CreateApplicationBuilder`, static `App.Services`), `App.axaml` Fluent theme, `AvaloniaApplicationShutdown`, `app.manifest`.
- `UI`: `MainWindow` (outer `DockPanel` with menu; inner `DockPanel` where the controls region's `DockPanel.Dock` is bound — `Top` in vertical mode, `Left` in horizontal), `MainWindowViewModel`, `AddFlyerFlipperUi()`.
- Menu: File → Exit; View → Toggle Orientation (Ctrl+Shift+O); Help → About (writes to `Trace`).
- 6 `LayoutModeService` tests.

---

## Slice 2 — what shipped

**Core** (no new dependencies):
- `Source/ImageSourceQuery` — record `(RootPath, Recursive = false, FormatWildcard = "*.jpg;*.jpeg;*.png;*.bmp;*.webp", NameWildcard = "*")`. Wildcards are `;`/`,`-separated, case-insensitive.
- `Source/ImageReference` — record `(FullPath)` + `FileName`.
- `Source/IImageSource` — `IReadOnlyList<ImageReference> Enumerate(query, ct)`; sorted by path; throws `DirectoryNotFoundException` for a missing folder.
- `Source/IImageCatalog` + `ImageCatalog` — **new abstraction not in the original plan.** Holds the current image set (`Query`, `Images`, `ImagesChanged`). `LoadAsync` enumerates on the thread pool, then replaces images and raises the event on the awaiting (UI) context. On failure/cancellation, previous images are kept. Rationale: decouples the folder input VM from the grid VM, and Slice 3 (single view) and Slice 6 (restore last folder) plug into the same seam.
- `Imaging/ImageBuffer` — plain pixel buffer (`ReadOnlyMemory<byte>`, width, height, stride, `ImagePixelFormat.Bgra8888Premultiplied`); validates dimensions, buffer length, and that stride is a whole number of pixels (Skia requires it).
- `Imaging/SourceImage` — record `(ImageReference, ImageBuffer)`. **Deviation from plan text:** the plan sketched `SourceImage` as wrapping an `SKBitmap`, which would pull SkiaSharp into Core. `PLAN.md` updated.
- `Imaging/IImageLoader` (sync, CPU-bound — callers use `Task.Run`), `ImageLoadException`.
- `Imaging/IThumbnailService` — `ImageBuffer CreateThumbnail(ImageBuffer source, int maxEdge)`.
- `Imaging/ThumbnailSizing.Fit` — aspect-preserving fit, never upscales, min 1px.

**Infrastructure:**
- `Source/FileSystemImageSource` — `Directory.EnumerateFiles` + `FileSystemName.MatchesSimpleExpression`; skips hidden/system files and inaccessible folders.
- `DependencyInjection/AddFlyerFlipperInfrastructure()`.

**Imaging** (SkiaSharp 2.88.9, `AllowUnsafeBlocks`):
- `SkiaImageLoader` — `SKCodec` decode to BGRA/premul; tolerates `IncompleteInput` (truncated files show partially); applies EXIF orientation.
- `SkiaOrientation` (internal) — undoes all 7 non-upright EXIF origins via canvas transforms.
- `SkiaThumbnailService` — pins the source buffer, wraps it zero-copy in an `SKBitmap`, `Resize(..., SKFilterQuality.High)`.
- `SkiaImageBuffers` (internal) — the only `ImageBuffer` ↔ `SKBitmap` mapping.
- `DependencyInjection/AddFlyerFlipperImaging()`.

**UI** (`AllowUnsafeBlocks`, `InternalsVisibleTo` tests):
- `ImageSourceViewModel` + `ImageSourceView` — folder `TextBox` (Enter or **Load** button), status line (image count / red error). Strips surrounding quotes from pasted paths (Explorer "Copy as path"). A new load cancels any in-flight one.
- `ThumbnailGridViewModel` + `ThumbnailGridView` — `ScrollViewer` → `ItemsControl` with `WrapPanel`.
  - Vertical app layout → `WrapPanel` rows, vertical scroll. Horizontal app layout → `WrapPanel` columns, horizontal scroll (bound to `ILayoutModeService`).
  - Code-behind maps plain mouse wheel to horizontal scrolling when vertical scrolling is disabled (Avalonia otherwise requires Shift+wheel).
  - Each cell: 180×200, progress bar while loading, filename caption, path tooltip, error text on decode failure.
  - Thumbnails generated at 256px longest edge, `≤ min(4, cores/2)` concurrent decodes; a new folder load cancels outstanding work and disposes old bitmaps.
- `ThumbnailItemViewModel`, `Imaging/ImageBufferBitmap` (copies `ImageBuffer` into an Avalonia `Bitmap`).
- `MainWindowViewModel` now exposes `ImageSource` / `ThumbnailGrid` child VMs and `ControlsWidth` (fixed 300 in horizontal mode so long paths don't widen the side panel).

**App:** `Program.cs` registers `IImageCatalog → ImageCatalog`, `AddFlyerFlipperInfrastructure()`, `AddFlyerFlipperImaging()`.

**Tests:** 70 total (64 new) — `FileSystemImageSourceTests` (13), `ImageCatalogTests` (5), `ImageBufferTests`, `ThumbnailSizingTests`, `SkiaImageLoaderTests` (PNG exact pixels, hand-built BMP, JPEG, WebP, corrupt, missing, cancelled), `SkiaOrientationTests` (all 7 origins, pixel-exact), `SkiaThumbnailServiceTests`, `ImageSourceViewModelTests` (path normalization, errors, cancel-previous).

**Future enhancements added to `PLAN.md`:** large-folder thumbnail performance (virtualized layout, visible-only generation, scaled decode).

---

## Automated verification — Slice 2 (all green)

- `dotnet build -c Release`: 0 warnings, 0 errors.
- `dotnet test -c Release`: 70/70 passed.
- `dotnet publish src/FlyerFlipper.App -c Release -r win-x64 --self-contained` (AOT): clean, no warnings. ~19 MB `FlyerFlipper.App.exe`.
- Smoke test: published AOT exe launches, shows "Flyer Flipper" window, closes with exit code 0. (Thumbnail rendering in the running app not exercised by automation — part of manual verification.)

---

## .NET 10 migration — what changed

- `global.json`: SDK `9.0.0` → `10.0.100` (`latestFeature`; this box has SDK 10.0.401, runtime 10.0.12).
- All 6 projects: `net9.0` → `net10.0`.
- `Microsoft.Extensions.Hosting` / `Microsoft.Extensions.DependencyInjection.Abstractions`: 9.0.0 → 10.0.12.
- Avalonia, Avalonia.Desktop, Avalonia.Diagnostics, Avalonia.Fonts.Inter, Avalonia.Themes.Fluent: 11.2.4 → 11.3.22.
  - Why: the .NET 10 SDK audits transitive packages by default and raised **NU1903** on `Tmds.DBus.Protocol` 0.20.0 (GHSA-xrw6-gwf8-vvr9 / CVE-2026-39959: D-Bus signal spoofing, FD exhaustion, DoS; Linux only). Patched in 0.21.3; Avalonia.FreeDesktop 11.3.22 depends on exactly 0.21.3. User chose the Avalonia upgrade over pinning the package directly or deferring.
  - SkiaSharp stays 2.88.9 (Avalonia.Skia 11.3.22 still depends on it).
- Unchanged: CommunityToolkit.Mvvm 8.4.0, xUnit 2.9.2, Moq 4.20.72, Microsoft.NET.Test.Sdk 17.12.0. No source code changes were needed.

**Automated verification (all green):**
- `dotnet build -c Release` and `-c Debug`: 0 warnings, 0 errors.
- `dotnet test -c Release`: 70/70 passed on `net10.0`.
- `dotnet list package --vulnerable --include-transitive`: no vulnerable packages in any project.
- AOT publish `win-x64`: clean, no warnings; ~19.3 MB exe now at `src/FlyerFlipper.App/bin/Release/net10.0/win-x64/publish/`.
- Smoke test: published exe launches, shows "Flyer Flipper", closes with exit code 0.

**Manual verification:** user re-ran the Slice 2 checklist on the upgraded stack and approved.

---

## Slice 3 — what shipped

**Core** — `Viewport/ViewportMode` (`Grid`, `Single`), `Viewport/IViewportModeService` + `ViewportModeService`:
- State: `Mode`, `CurrentIndex` (-1 when empty), `CurrentImage`, `ImageCount`, `CanMovePrevious/Next`.
- Events: `ModeChanged`, `CurrentImageChanged` (also raised when the catalog is replaced even if the index is unchanged).
- Operations: `ShowGrid`, `ShowSingle(int? index)` (false when no images), `ToggleMode`, `MovePrevious/MoveNext` — **no wrap-around** at the ends.
- Catalog replaced → current index resets to 0; single mode is kept (shows the new folder's first image); an empty folder forces grid mode.

**UI:**
- `SingleImageViewModel` + `SingleImageView`:
  - Image fills the viewport (`Stretch=Uniform`); circular chevron overlays left/right (hidden at the ends); "‹ Grid" button top-left; bottom caption with file name and "n / N"; progress bar while decoding; red error text for undecodable files.
  - Keeps **current + previous + next** decoded (`Task<Bitmap>` cache keyed by `ImageReference`), so stepping is instant after the first image; other bitmaps are evicted and disposed. All full-size bitmaps are released when returning to the grid or when the folder changes.
- `ThumbnailGridViewModel`: `OpenImageCommand` (double-click a thumbnail → single view at that image); tracks `IsCurrent` (accent border on the current thumbnail); raises `ScrollIntoViewRequested` when returning to the grid so the view scrolls to the image you were on. Hover border on thumbnails.
- `MainWindowViewModel`: `IsGridMode` / `IsSingleMode`, `ToggleViewportModeCommand` (disabled with no images), exposes `SingleImage`.
- `MainWindow`:
  - Menu **View → Toggle Viewport Mode (Grid / Single Image)**, Ctrl+Shift+V.
  - `Window.KeyBindings` now back **Ctrl+Shift+O** and **Ctrl+Shift+V** — `MenuItem.InputGesture` only displays a shortcut in Avalonia (the binding is now covered by a headless test).
  - Left / Right / Escape are handled by a tunnelling `KeyDown` handler in code-behind, not `KeyBindings`: a headless test showed window `KeyBindings` fire even while the folder `TextBox` has focus (Right would navigate images instead of moving the caret). Arrows are ignored when focus is in a `TextBox`; Escape always returns to the grid; all three are no-ops in grid mode.
- **Fix to Slice 2:** error text used `SystemFillColorCriticalBrush`, which Avalonia's Fluent theme doesn't define (rendered black). Now `SystemControlErrorTextForegroundBrush` (red) in all three views. Found by rendering screenshots headlessly.

**App:** `Program.cs` registers `IViewportModeService → ViewportModeService`; UI DI adds `SingleImageViewModel`.

**Tests:** 98 total (28 new).
- `Viewport/ViewportModeServiceTests` (12) — plain unit tests with a Moq catalog.
- New **Avalonia headless** test infrastructure (`Avalonia.Headless.XUnit` 11.3.22): `Headless/TestAppBuilder` (assembly-level `[AvaloniaTestApplication]`, Fluent theme), `Headless/AppHarness` (composes the real services + VMs + `MainWindow` over a mocked `IImageSource` and a `FakeImageLoader`).
  - `MainWindowKeyboardTests` (7) — real key presses against `MainWindow`: Ctrl+Shift+O, Ctrl+Shift+V (with/without images), arrows + Escape in single mode, arrows ignored in grid mode, arrows keep the TextBox caret, arrows navigate when the Load button has focus.
  - `ViewportViewModelTests` (8) — open from grid, neighbour pre-decoding and reuse, decode error + recovery, bitmaps released on return to grid, command enablement, folder change during single view, current-thumbnail tracking, scroll-into-view request.
- Headless screenshots (Skia renderer, scratch project outside the repo) were used to eyeball single view, error state, first-image chevrons, grid highlight, and horizontal grid.

**Future enhancements added to `PLAN.md`:** keyboard navigation inside the grid (arrows/Enter); display-sized decoding for very large images in single view.

## Automated verification — Slice 3 (all green)

- `dotnet build -c Release`: 0 warnings, 0 errors.
- `dotnet test -c Release`: 98/98 passed (run 4× — stable).
- AOT publish `win-x64`: clean, no warnings.
- Smoke test: published exe launches and closes with exit code 0.

---

## Environment quirk to remember

Native AOT publish on this box needs `vswhere.exe` on `PATH`, otherwise the linker step fails with error MSB3073 ("`vswhere.exe` is not recognized"). Fix: prepend the VS Installer folder before running `dotnet publish`:

```powershell
$env:PATH = "C:\Program Files (x86)\Microsoft Visual Studio\Installer;$env:PATH"
```

Not needed for `dotnet build` / `dotnet test` / `dotnet run` — only Native AOT publish invokes the MSVC linker.

---

## Slice 3 — fixes from manual verification

1. **Chevron glyphs not centered in their circles.** Cause: `Path` sizes itself from the geometry's origin (0,0), not its bounds, so glyphs drawn at `M 14,4 …` carried 6px/4px of empty space and rendered ~3px right / 2px low. Measured by headless Skia render (glyph bbox vs circle center): offset (3.0, 2.0) → (0.0, 0.0) after redrawing all three glyphs (both chevrons and the "‹ Grid" arrow) to start at the origin. Regression test: `Headless/SingleImageViewLayoutTests` (glyph geometry center vs button center).
2. **Selecting a thumbnail then toggling to single view showed a different image.** Cause: single-click did nothing — only double-click changed the current image. Fix: `IViewportModeService.Select(index)` (changes current image, not mode); grid view's `Tapped` → `ThumbnailGridViewModel.SelectImageCommand`. The accent border now marks the selection, and View → Toggle Viewport Mode / Ctrl+Shift+V opens it. Tests: 3 `ViewportModeServiceTests` (`Select`), `Headless/ThumbnailGridMouseTests` (real mouse: single click selects without leaving grid; click + Ctrl+Shift+V opens selected; double-click opens).

Both regression tests were confirmed to fail with the fix temporarily reverted (3 failures: chevron off by 3.0px, both selection tests), then pass with it restored. Totals: 106/106 tests; build 0 warnings; AOT publish clean.

## Manual verification checklist — Slice 3 (approved; re-used for 4a "nothing changed" check)

**What to check:**
- Load a folder. **Double-click** a thumbnail → it opens full-size in the viewport.
- **Right / Left arrows** and the **chevrons** step through images; chevrons hide at the first/last image (no wrap-around). Caption shows file name and "n / N".
- Stepping to the next/previous image is instant after the first open (neighbours are pre-decoded).
- **Escape** or the **‹ Grid** button returns to the grid, scrolled to the image you were on, which has an accent border.
- **View → Toggle Viewport Mode** / **Ctrl+Shift+V** switches grid ↔ single (opens the current image); disabled until a folder with images is loaded.
- **Ctrl+Shift+O** toggles orientation from the keyboard; single view works in both layouts.
- Click into the folder box while in single view: Left/Right move the caret, not the image.
- Load a different folder while in single view → shows that folder's first image.
- Undecodable files show red error text (grid, single view, and the folder status line).
- Review: `Core/Viewport`, `SingleImageViewModel` (neighbour cache), `MainWindow.axaml.cs` key handling, and the new headless test harness.

---

## Task snapshot (Slice 3)

| # | Status | Task |
|---|--------|------|
| 1 | completed | `ViewportMode` + `IViewportModeService` / `ViewportModeService` (Core) |
| 2 | completed | `SingleImageViewModel` + `SingleImageView` (chevrons, caption, neighbour cache) |
| 3 | completed | Grid: double-click to open, current highlight, scroll-into-view on return |
| 4 | completed | MainWindow: viewport switching, menu item, Ctrl+Shift+V/O bindings, arrow/Escape handling |
| 5 | completed | Unit tests + Avalonia headless keyboard/view-model tests (98 passing) |
| 6 | completed | Fix error brush resource key (found via headless screenshots) |
| 7 | completed | Verify: build, test, AOT publish, launch smoke test |
| 8 | completed | Hand off Slice 3 for manual verification (user committed `a9dfade`, reported 2 issues) |
| 9 | completed | Fix chevron centering + click-to-select in grid; regression tests (106 passing) |
| 10 | completed | Hand off fixes for re-verification (approved; committed `f281bc9`) |

---

## Slice 4a — what shipped

**Core — `Store/`** (no new dependencies):
- `IImageStore<TImage>` / `ImageStore<TImage>` — the single source of display images for both views.
  - `Images`, `GetThumbnail(i)`, `GetFullImage(i)` → `ImageSlot<TImage>` (`State` = `NotLoaded | Loading | Ready | Failed`, `Image`, `Error`).
  - Events: `ImagesReset`, `ThumbnailChanged(index)`, `FullImageChanged(index)`.
  - **Thumbnails:** on every catalog change a new *session* starts; `MaxConcurrentThumbnailLoads` worker loops walk the images in order (decode → `IThumbnailService` → display image). Previous session is cancelled and its images disposed. Thumbnails are kept for the session's lifetime.
  - **Full-size window:** `UpdateWindow()` reconciles with the viewport — current ± 1 in single mode, nothing in grid mode. Loads the current image first; releases indices leaving the window (cancel in-flight load, slot → `NotLoaded`, raise, then dispose). A load that finishes after release is discarded and disposed.
  - **Priority:** thumbnail workers wait (between items) while any full-size load is active.
  - **Thumbnail reuse:** a full-size load whose thumbnail isn't ready also creates the thumbnail from the same decode; thumbnail workers skip entries already ready.
  - **Event ordering:** robust to catalog/viewport/store handler order — `UpdateWindow` does nothing until the store has reset for the catalog the viewport points at.
  - **Threading:** UI-thread-affine; decoding on the thread pool; continuations return via the owning `SynchronizationContext`. Change events are raised *before* a replaced image is disposed.
- `IDisplayImageFactory<TImage>` — buffer → display image (UI implements for Avalonia `Bitmap`); the store disposes `IDisposable` images it releases.
- `ImageStoreOptions` (`ThumbnailMaxEdge` = 256, `MaxConcurrentThumbnailLoads` = clamp(cores/2, 1, 4)).
- `Imaging/ImageLoadErrors.Describe` — shared "log + user-facing message" for decode failures (moved out of both view models).

**UI:**
- `Imaging/AvaloniaBitmapFactory : IDisplayImageFactory<Bitmap>`. DI registers `ImageStoreOptions`, the factory, and `IImageStore<Bitmap> → ImageStore<Bitmap>` in `AddFlyerFlipperUi()` (the store is Core code closed over the UI's image type).
- `ThumbnailGridViewModel` — now depends on `IImageStore<Bitmap>`, `ILayoutModeService`, `IViewportModeService` only. Rebuilds items on `ImagesReset`, applies slots on `ThumbnailChanged`. Its own loading loop, cancellation, and bitmap disposal are gone.
- `ThumbnailItemViewModel` — `Apply(ImageSlot<Bitmap>)`; no longer disposes bitmaps (store owns them).
- `SingleImageViewModel` — now depends on `IViewportModeService` + `IImageStore<Bitmap>`; mirrors the current index's full-size slot. Its private neighbour cache, cancellation, and disposal logic are gone. Refreshes for both the current and the previously displayed index, so a released bitmap is never left bound.

**Tests:** 119 total (13 new).
- `Store/ImageStoreTests` — plain unit tests (no Avalonia) over the real `ImageCatalog` + `ViewportModeService`, a `GatedImageLoader` (hold/fail individual decodes, count starts), fake thumbnail service and display images: thumbnails for all + no full images in grid; window of 3 / 2 at ends; slide reuses retained images and disposes released; grid releases full images but keeps thumbnails; image alive during its release event; late load discarded; priority over thumbnails; thumbnail produced by full load (no second decode); decode failure; folder change resets/cancels/disposes; dispose releases everything.
- `TestSupport/SingleThreadedContext` — UI-thread-like pump for those tests (drops continuations posted after a test ends).
- All pre-existing headless tests pass unchanged against the store (`AppHarness` now composes it).
- Mutation checks: disabling priority, disabling thumbnail reuse, and disposing before raising the release event each fail exactly their targeted test.

## Automated verification — Slice 4a (all green)

- `dotnet build -c Release`: 0 warnings, 0 errors.
- `dotnet test -c Release`: 119/119 passed (repeated runs stable).
- AOT publish `win-x64`: clean, no warnings. Smoke test: launches, exit code 0.
- Headless screenshots (scratch project) identical in layout to Slice 3; chevron glyphs still measure (0.0, 0.0) offset.

---

## Manual verification checklist — Slice 4a (approved)

**Goal: nothing should look or behave differently from Slice 3.** Re-run the Slice 3 checklist above, paying attention to:
- Thumbnails fill in progressively; loading a second folder mid-generation switches cleanly.
- Opening a thumbnail and stepping left/right is instant after the first image; holding an arrow key through many images.
- Opening single view while a large folder is still generating thumbnails — single view should stay responsive (full-size loads now take priority).
- Returning to the grid, loading a new folder while in single view.
- Review: `Core/Store/ImageStore.cs` and the two slimmed-down view models.

---

## Task snapshot (Slice 4a)

| # | Status | Task |
|---|--------|------|
| 1 | completed | Update PLAN.md: decision 14 (hybrid store), Slice 4a/4b split, future enhancements |
| 2 | completed | Core store: `IImageStore<TImage>`, `ImageStore<TImage>`, `ImageSlot`, `IDisplayImageFactory`, `ImageStoreOptions` |
| 3 | completed | UI: `AvaloniaBitmapFactory`, DI, grid + single view models as store observers |
| 4 | completed | Store unit tests + single-threaded test context; mutation checks |
| 5 | completed | Verify: build, tests, AOT publish, smoke test, headless screenshots |
| 6 | completed | Hand off Slice 4a for manual verification (approved; committed `88128bc`) |

---

## Slice 4b — what shipped

**Core — `Pipeline/`** (no new dependencies):
- `ProcessedImage` — record: `ImageBuffer Buffer` + `IReadOnlyDictionary<string, string> Metadata`. `FromSource(SourceImage)` records `ImageMetadataKeys.SourcePath` / `SourceFileName`; `WithMetadata(key, value)` returns a copy. String-only metadata keeps it ABI-friendly for the future plugin boundary.
- `IImageProcessor` — `int Order`, `ProcessedImage Process(ProcessedImage input, CancellationToken)`. Contract: don't mutate the input buffer; must be thread-safe (called concurrently by thumbnail workers and full-size loads).
- `IImageProcessingPipeline` / `ImageProcessingPipeline` — snapshots and stable-sorts the injected processors at construction (ties keep DI registration order); checks cancellation before each step and after the last; a processor returning null → `InvalidOperationException`. No processors → returns the input instance.
- `ImageStore` now takes `IImageProcessingPipeline`; a single private `LoadAndProcess` (decode → `ProcessedImage.FromSource` → pipeline) feeds **both** the thumbnail worker and full-size loads. Pipeline exceptions surface as `Failed` slots ("Could not load image."); cancellation (folder change / window release) reaches running processors through their token.

**Imaging — `Processors/DiagnosticLoggingProcessor`:** pass-through, `Order = int.MaxValue` (logs final output), `[LoggerMessage]` source-generated `ILogger` call: `Pipeline run #N: <file> (<W>x<H>) on thread <id>`. Added `Microsoft.Extensions.Logging.Abstractions` 10.0.12 to Imaging.

**App — `Program.cs`:** registers `IImageProcessingPipeline → ImageProcessingPipeline`; `#if DEBUG` registers `DiagnosticLoggingProcessor` as an `IImageProcessor`. Release/AOT builds have zero processors (pure pass-through).

**Tests:** 139 total (20 new).
- `Pipeline/ImageProcessingPipelineTests` (10): pass-through returns same instance; runs by `Order`; ties keep registration order; output feeds next; pre-cancelled; cancelled mid-pipeline stops before next; cancelled during last still throws; token passed through; null result throws; processor list snapshot.
- `Pipeline/ProcessedImageTests` (3), `Pipeline/DiagnosticLoggingProcessorTests` (2).
- `Store/ImageStoreTests` (+5): pipeline runs exactly once per decode (= loader decodes) across thumbnails and the full-size window; once when a full-size load also produces the thumbnail; pipeline output is what both thumbnails and full images show (dimension-changing processor); processor failure → failed slots; folder change cancels the token a running processor sees.
- Mutation checks: skipping the pipeline in the thumbnail path, skipping it in the full-size path, and ignoring `Order` each fail the targeted tests; restored → all pass.

## Automated verification — Slice 4b (all green)

- `dotnet build -c Release` and `-c Debug`: 0 warnings, 0 errors.
- `dotnet test -c Release`: 139/139 passed.
- AOT publish `win-x64` (Release, no logging processor): clean, no warnings. Smoke test: launches, exit code 0.
- **End-to-end on the real Debug app** (scratch UI Automation script, 5 generated 1200×1600 PNG/JPG flyers, stdout redirected to a file): loading the folder logged runs #1–#5 (one per image, on 4 background threads); Ctrl+Shift+V into single view on image 0 logged #6 (`flyer0.png`) and #7 (`flyer1.jpg`) — the current image and its only neighbour. Exactly the expected once-per-decode behaviour.

---

## Manual verification checklist — Slice 4b (approved)

**How to build & run (Debug, so the logging processor is registered):**
```powershell
cd D:\001_source\flyer_flipper
dotnet run --project src/FlyerFlipper.App | Out-Host
```
Log lines go to standard output via the console logger (and to the IDE's Debug Output window when run under a debugger). Because the app is a GUI-subsystem exe, pipe (`| Out-Host`) or redirect (`> pipeline.log`) its output; redirecting `dotnet run`'s stdout to a file was verified to capture the lines.

**What to check:**
- UX unchanged from Slice 4a (grid, single view, navigation, orientation).
- Loading a folder of N images logs N `Pipeline run #…` lines — one per thumbnail decode.
- Entering single view logs the current image and its neighbours (up to 3 lines); stepping right logs only the newly entered neighbour; returning to the grid logs nothing.
- Loading a new folder mid-generation: remaining lines are for the new folder only.
- Review: `Core/Pipeline/*`, `ImageStore.LoadAndProcess`, `Imaging/Processors/DiagnosticLoggingProcessor.cs`, and the `#if DEBUG` registration in `Program.cs`.

---

## Task snapshot (Slice 4b)

| # | Status | Task |
|---|--------|------|
| 1 | completed | Core pipeline: `ProcessedImage`, `ImageMetadataKeys`, `IImageProcessor`, `IImageProcessingPipeline`, `ImageProcessingPipeline` |
| 2 | completed | Wire pipeline into `ImageStore` (`LoadAndProcess` for thumbnails + full-size) |
| 3 | completed | `DiagnosticLoggingProcessor` (Imaging) + Debug-only registration; pipeline DI registration |
| 4 | completed | Tests: pipeline, processed image, logging processor, store+pipeline; mutation checks |
| 5 | completed | Verify: build (Release+Debug), tests, AOT publish, smoke test, end-to-end log check via UI Automation |
| 6 | completed | Hand off Slice 4b for manual verification (approved; committed `24abec8`) |

---

## Slice 5 — what shipped

Design decisions made with the user before coding (PLAN.md decision 15): folder input above the tabs; settings apply on commit; `IProcessorControlProvider` in UI; View → Image Scaling (display only); Resize = fit inside, never enlarge; no cached originals yet. Resize *output* modes deferred to Future enhancements (possibly as a separate "Resizing" processor/plugin).

**Core:**
- `Pipeline/ProcessorSettings<TOptions>` — holder for an immutable options record: `Current` (volatile read, any thread), `Update` (no-op + no event when equal), `Changed`.
- `Pipeline/IConfigurableImageProcessor : IImageProcessor` — adds `SettingsChanged`. `ImageProcessingPipeline` forwards any configurable processor's event as `IImageProcessingPipeline.SettingsChanged` (and unsubscribes on `Dispose`).
- `Processors/GrayscaleOptions(Enabled)`, `Processors/ResizeOptions(Enabled, MaxWidth = 800, MaxHeight = 800)` (validated 1–20 000), `Processors/ProcessorOrder` (Grayscale = 100, Resize = 200).
- `Imaging/ThumbnailSizing.FitWithin(w, h, maxW, maxH)`; `Fit` now delegates to it.
- `Viewport/ViewportScaleMode` (`FitToWindow` default, `FitWithoutEnlarging`, `StretchToFill`, `ActualSize`) + `IViewportModeService.ScaleMode` / `ScaleModeChanged` / `SetScaleMode`.
- `Store/ImageStore` — **re-processing:** a processing *generation* counter bumps on `pipeline.SettingsChanged`. The full-size window reloads first (each load supersedes the previous one), then a new thumbnail pass (its own cancellation, replacing the old pass) regenerates every thumbnail not yet produced for the current generation. `ImageSlot.Refreshing(stale)` keeps the previous image visible (state `Loading`) until the replacement is ready; the stale image is disposed after the change event. Full-size loads still supply missing/stale thumbnails.

**Imaging — `Processors/`:**
- `GrayscaleProcessor` — `SKColorFilter` color matrix with Rec. 709 luma (0.2126 / 0.7152 / 0.0722), alpha preserved; shared static filter; pass-through (same instance) when disabled.
- `ResizeProcessor` — `SKBitmap.Resize(..., High)` to `FitWithin` the max box; pass-through when disabled or already inside. Only raises `SettingsChanged` when output can change (editing dimensions while disabled doesn't reprocess the folder).

**UI:**
- `Processors/IProcessorControlProvider` (`Header`, `Order`, `CreateControl()`), `GrayscaleControlProvider`, `ResizeControlProvider`.
- `ViewModels/ProcessorTabHostViewModel` (tabs sorted by `Order`, created lazily on the UI thread) + `Views/ProcessorTabHost` (`TabControl`).
- `ViewModels/Processors/GrayscaleSettingsViewModel`, `ResizeSettingsViewModel` — write options on commit; **follow external settings changes** (found via screenshots: tabs showed stale values after settings changed in code — matters for Slice 6 restore). Resize clamps/rounds values and keeps the last valid value when a field is cleared; syncing from settings doesn't write back partial combinations.
- `Views/Processors/GrayscaleSettingsView` (checkbox), `ResizeSettingsView` (checkbox + two `NumericUpDown`s). **Commit semantics:** a headless test showed `NumericUpDown` pushes its value on every keystroke, so bindings use `UpdateSourceTrigger=LostFocus` and code-behind pushes explicitly on Enter and after spins (buttons or arrow keys).
- `MainWindow` — controls region is now folder input (top) + `ProcessorTabHost`; **View → Image Scaling** submenu with four radio items (`SetScaleModeCommand`, `IsScale*` checked states).
- `SingleImageView` — image inside a `ScrollViewer`: `Stretch`/`StretchDirection` from the scale mode; scroll bars only in Actual Size. `SingleImageViewModel` exposes `ImageStretch`, `ImageStretchDirection`, `ScrollBarVisibility`.

**App — `Program.cs`:** registers `ProcessorSettings<GrayscaleOptions>` + `GrayscaleProcessor` + `GrayscaleControlProvider`, and the same trio for Resize; `DiagnosticLoggingProcessor` still Debug-only. UI DI adds `ProcessorTabHostViewModel`.

**Tests:** 196 total (57 new).
- `Pipeline/ProcessorSettingsTests` — settings holder, `ResizeOptions` validation/defaults, pipeline change forwarding + dispose, `FitWithin` cases.
- `Imaging/ProcessorImplementationTests` — grayscale: pass-through, Rec. 709 values for R/G/B/white, premultiplied alpha, input not mutated, change event; resize: pass-through, shrink keeps aspect + color, never enlarges, change event only when output can change; pipeline order grayscale → resize.
- `Store/ImageStoreTests` (+5) — settings change regenerates every thumbnail and disposes old ones; stale thumbnail stays visible until replaced; single mode reloads the window keeping the current image visible; rapid changes end on the latest settings with no leaked images; no work without images.
- `ViewModels/ProcessorSettingsViewModelTests` — apply, reflect, follow external changes without clobbering, dispose, clamping, cleared field.
- `Viewport/ViewportModeServiceTests` (+3) — scale mode default/change/independence/validation.
- Headless: `ProcessorTabsUiTests` (tab order + placement below folder input, checkbox applies immediately, typing doesn't apply until Enter, focus loss applies, spinner applies) and `ImageScalingUiTests` (each mode drives the real `Image`/`ScrollViewer`; menu radio items checked exactly for the active mode). `AppHarness` now composes the real processors, settings, and providers; its fake loader produces colored banded images.
- Mutation checks on store re-processing: dropping the stale full image, dropping the stale thumbnail, not reloading the window, and ignoring settings changes each fail targeted tests. Removing the outdated-generation check in `OfferThumbnail` is **not** caught — that guard is currently unreachable (superseded loads/passes are discarded by their cancellation checks first) and is kept as a defensive safeguard.

## Automated verification — Slice 5 (all green)

- `dotnet build -c Release` and `-c Debug`: 0 warnings, 0 errors.
- `dotnet test -c Release`: 196/196 passed.
- AOT publish `win-x64`: clean, no warnings. Smoke test (the launched process only): Release exe — now containing the real processors — launches, closes with exit code 0. Processing itself was not exercised under AOT (no further GUI automation on the user's machine).
- Headless Skia screenshots (scratch project): color grid → grayscale grid after enabling; Resize tab reflecting enabled 30×30; single view Actual Size (tiny 23×30 result) vs Fit to Window; horizontal layout with folder input + tabs in the side panel.

---

## Manual verification checklist — Slice 5 (approved)

**How to build & run:**
```powershell
cd D:\001_source\flyer_flipper
dotnet run --project src/FlyerFlipper.App
```

**What to check:**
- Controls region: folder input on top, **Grayscale** and **Resize** tabs below (both orientations).
- **Grayscale:** ticking the checkbox re-processes immediately — thumbnails update progressively (old thumbnail stays visible with a progress bar until replaced); single view shows the grayscale result; unticking restores color.
- **Resize:** tick *Shrink to fit*, set max width/height. Typing a number does nothing until Enter or leaving the field; spinner arrows apply each step. Effect is easiest to see with **View → Image Scaling → Actual Size** (image shrinks to the box) — in Fit to Window it just looks softer.
- **View → Image Scaling:** Fit to Window / Fit without Enlarging / Stretch to Fill / Actual Size change only how single view displays the image (Actual Size scrolls when larger than the viewport); the checked item follows the active mode; thumbnails are unaffected.
- Changing settings while in single view: current image stays on screen until its reprocessed version replaces it; stepping left/right shows reprocessed neighbours.
- Rapidly toggling settings on a large folder: ends on the latest settings, app stays responsive.
- Review: the provider seam (`UI/Processors/*`, `ProcessorTabHost`), `ProcessorSettings<T>` + `IConfigurableImageProcessor`, the store's generation-based re-processing, and the two processors.

---

## Task snapshot (Slice 5)

| # | Status | Task |
|---|--------|------|
| 1 | completed | Design questions with user; PLAN.md decision 15, Slice 5 text, future enhancement (resize output modes) |
| 2 | completed | Core: settings holder, configurable processor + pipeline change signal, options, `FitWithin`, scale mode |
| 3 | completed | Store: generation-based re-processing keeping stale images visible |
| 4 | completed | Imaging: `GrayscaleProcessor`, `ResizeProcessor` |
| 5 | completed | UI: provider seam, tab host, settings tabs with commit semantics, Image Scaling menu, single view scaling |
| 6 | completed | Composition root registrations |
| 7 | completed | Tests (unit, store, headless UI); fixes found by tests/screenshots (NumericUpDown commit, tab VM sync); mutation checks |
| 8 | completed | Verify: builds, tests, AOT publish, smoke test, screenshots |
| 9 | completed | Hand off Slice 5 for manual verification (approved; committed `086a335`) |

---

## Slice 6 — what shipped

Design decisions made with the user before coding (PLAN.md decision 16): processor settings persisted **generically** as id-keyed JSON snippets handed to/from each processor; window size/position/maximized persisted; debounced save after each change + flush on exit; viewed image by file name (fallback: first image); missing folder shows its error and is kept; corrupt file → defaults + `settings.json.bad`; active tab by name. Image scaling mode is also persisted (recommended earlier; not explicitly discussed in the user's answers — flagged at handoff).

**Core — `Settings/`:**
- `AppSettings` record: `Version` (=1), `LastFolder`, `Orientation`, `ViewportMode`, `ViewedImageFileName`, `ScaleMode`, `ActiveProcessorTab`, `Window`, `Processors` (`IReadOnlyDictionary<string, JsonElement>` — opaque per-processor JSON).
- `ISettingsStore` (`Load` → defaults on missing/bad file; `Save`).
- `WindowPlacement(X, Y, Width, Height, IsMaximized)` (position in screen pixels, size in DIPs = normal/restore-down bounds), `ScreenArea`, `WindowPlacementRules.IsReachable` (≥120×24 px of title bar must land on a screen's working area; handles negative multi-monitor coordinates and DPI scaling) + `MinWidth/MinHeight` 600×400.
- `IWindowPlacementSource` (`Current`, `Changed`).
- `Pipeline/IConfigurableImageProcessor` gained `SettingsId`, `GetSettingsJson()`, `TryApplySettingsJson(json)`. `ProcessorSettings<T>` gained `ToJson(JsonTypeInfo<T>)` / `TryUpdateFromJson(json, JsonTypeInfo<T>)` (false and unchanged on malformed JSON or validation failure).

**Imaging:** `Processors/ProcessorOptionsJsonContext` (source-generated, camelCase) for `GrayscaleOptions`/`ResizeOptions`. `GrayscaleProcessor` id `flyerflipper.grayscale`, `ResizeProcessor` id `flyerflipper.resize` — **these ids must never change**.

**Infrastructure — `Settings/`:** `AppSettingsJsonContext` (source-generated; indented, camelCase, enum names as strings, tolerates comments/trailing commas) and `JsonSettingsStore` (default `Environment.SpecialFolder.ApplicationData/FlyerFlipper/settings.json` → `%APPDATA%` on Windows, `$XDG_CONFIG_HOME` or `~/.config` on Linux). Atomic save via `settings.json.tmp` + move. On JSON/IO/validation errors: trace, move the file to `settings.json.bad` (replacing an older one), return defaults. `AddFlyerFlipperInfrastructure(settingsFilePath)` registers it.

**UI — `Settings/`:**
- `WindowPlacementTracker : IWindowPlacementSource` — `Attach(window, saved)` before show: raises size to the minimum, positions manually if reachable else centers, applies maximized; then tracks `PositionChanged`/`ClientSize`/`WindowState`, remembering normal bounds while maximized and never saving minimized.
- `SettingsCoordinator` — phase 1 `LoadAndApplyStartupState()` (orientation, scale mode, each configurable processor's snippet by id, tab by header; starts watching), phase 2 `RestoreImagesAsync()` (folder via the normal Load command, select by file name or first, return to single view). Watches catalog, layout, viewport (mode/current image/scale), processors' `SettingsChanged`, tab selection, and window placement; saves 500 ms after the last change (`TimeProvider`-based debounce), `Flush()` on exit. Nothing is saved while restoring (saved once afterwards if anything changed). `Capture()` preserves snippets for processors not currently registered and, until a folder has loaded this session, keeps the saved folder/image/mode.
- `ProcessorTabHostViewModel` gained `SelectedHeader` and `SelectTab(header)`.

**App:** `App.axaml.cs` runs phase 1, attaches the tracker with the saved placement, runs phase 2 when the window opens, flushes on `desktop.Exit`. `Program.cs` accepts **`--settings-path <file>`** (via host configuration) to use another settings file — used for verification so the real per-user file isn't touched.

**Tests:** 250 total (54 new).
- `Settings/JsonSettingsStoreTests` — defaults when missing; full round trip; readable JSON (named enums, embedded processor objects, no temp file left); replace; 5 kinds of corrupt file → defaults + `.bad`; older `.bad` replaced; locked file doesn't throw; unknown/missing properties & comments tolerated; default path.
- `Settings/WindowPlacementRulesTests` — reachable/unreachable edges, negative-coordinate second monitor (and after unplugging it), nonsense sizes, no screens.
- `Settings/ProcessorSettingsJsonTests` — stable ids, round trips, apply raises `SettingsChanged`, missing properties use defaults, 6 invalid snippets rejected leaving settings unchanged.
- `Settings/SettingsCoordinatorTests` (fake store, `FakeTimeProvider`, single-threaded context) — startup applies layout/scale/tab/snippets; invalid snippet/unknown tab keep defaults; restore reopens folder + selects by file name + single view; missing file → first image; missing folder → error shown, folder/image/mode kept on save; debounce (one save, countdown restarts); captures folder/image/mode/window; flush only when dirty and no double save; unregistered processor entries preserved; changes during restore saved once afterwards.
- `Headless/SettingsPersistenceUiTests` — tracker applies saved size/position/maximized; off-screen → centered; tiny size raised to minimum; tracks moves/resizes/maximize, not minimized; tab selected by name shows selected; **two-session relaunch through a real settings file** restores layout, scaling, both processors (and their tab controls), tab, folder, single view on the same image, window position and width.
- Mutation checks (all caught): no debounce, image not found by name, unknown processor entries dropped, missing folder overwritten, saving during restore, bad file not set aside, placement applied without reachability check.

## Automated verification — Slice 6 (all green)

- `dotnet build -c Release`: 0 warnings, 0 errors.
- `dotnet test -c Release`: 250/250 passed.
- AOT publish `win-x64`: clean, no warnings.
- **Real AOT exe relaunch check** (scratch script, `--settings-path` to a scratch file, only the launched process driven): run 1 with no file → wrote `settings.json` with defaults, window placement, and both processor snippets; run 2 with pre-written settings → window opened at exactly (210, 160) with 900×640 client area (916×679 outer), and horizontal layout / Actual Size / Resize tab / both processor snippets survived the save on exit; run 3 with a corrupt file → started, kept `settings.json.bad` with the original text, wrote a fresh file. All exits code 0. Display scaling on this machine was 100%; >100% DPI and multi-monitor restore not exercised on real hardware.

---

## Manual verification — Slice 6 (STOP gate — approved by the user 2026-09-18)

**How to build & run:**
```powershell
cd D:\001_source\flyer_flipper
dotnet run --project src/FlyerFlipper.App
# Settings file: %APPDATA%\FlyerFlipper\settings.json
# Optional: dotnet run --project src/FlyerFlipper.App -- --settings-path D:\temp\ff-settings.json
```

**What to check (close and relaunch after each group):**
- Load a folder, open an image in single view, toggle orientation, pick a scaling mode, enable grayscale, set resize values, select the Resize tab, move/resize the window → relaunch: all of it comes back, including the same image in single view.
- Maximize, close, relaunch → opens maximized; restore-down returns to the previous normal size/position.
- Delete or rename the viewed image file (or its folder) between runs → first image selected (or folder error shown with an empty grid; the path stays in the box).
- Put garbage in `settings.json` → app starts with defaults and `settings.json.bad` holds the garbage.
- Settings are written about half a second after a change (watch the file's timestamp), and on exit.
- If you have multiple monitors: place the window on a secondary monitor, close, disconnect it (or change arrangement), relaunch → window appears centered on an available screen.
- Review: `Core/Settings/*`, `IConfigurableImageProcessor` JSON members, `JsonSettingsStore`, `SettingsCoordinator`, `WindowPlacementTracker`, and the startup wiring in `App.axaml.cs`.

---

## Task snapshot (Slice 6)

| # | Status | Task |
|---|--------|------|
| 1 | completed | Design questions with user; PLAN.md decision 16 and Slice 6 text |
| 2 | completed | Core settings model, store interface, window placement rules; processor JSON members |
| 3 | completed | Imaging processor JSON contexts + ids; Infrastructure `JsonSettingsStore` |
| 4 | completed | UI `WindowPlacementTracker`, `SettingsCoordinator`, tab selection by name; App startup/exit wiring; `--settings-path` |
| 5 | completed | Tests (store, rules, processor JSON, coordinator with fake clock, headless tracker + relaunch); mutation checks |
| 6 | completed | Verify: build, tests, AOT publish, real AOT exe relaunch check with scratch settings |
| 7 | in_progress | Hand off Slice 6 for manual verification |

---

## Slice 7 — in progress (started 2026-09-18)

Scope per `PLAN.md § Slice 7`: polish + Linux verification + MVP acceptance.

### Commit state (as of 2026-09-20)

**Everything is committed and pushed. The working tree is clean and `main` matches `origin/main`.**
`HEAD` is `3a84a42`. Slices 1–12 are all committed and confirmed good by the user (2026-09-20).

| Commit | What |
|---|---|
| `cd505b0` | Force dark theme on Linux when the OS reports none |
| `53b848d` | Window placement fixes |
| `0b87c0c` | Final cleanup — end of Slice 7 (**MVP accepted here**) |
| `ad63d1e` | Custom window chrome — Slice 8 |
| `8419bfe` | Flip and rotate processors — Slice 9 |
| `5af91b5` | Channel map processor — Slice 10 |
| `e002bbd` | Colour invert processor — Slice 11 |
| `3a84a42` | Folder browse button — Slice 12 |

> Check state with **Windows** `git status`, not with git inside WSL. The repo lives on `/mnt/d` and is
> checked out CRLF, but WSL's git has its own `core.autocrlf` setting, so from the distro it reports
> `.gitignore`, `LICENSE`, `README.md` and `flyer_flipper.sln` as modified. They are not.

### Linux environment

User chose **WSL2**. **Confirmed up and running on 2026-09-20**: default distro `Ubuntu` (26.04.1
LTS), WSL version 2, kernel 6.18.33.2-microsoft-standard-WSL2, state `Running`. WSLg is present
(`DISPLAY=:0`, `WAYLAND_DISPLAY=wayland-0`) — so the smoke test can drive a real window, and note the
**Wayland** path is the live one, which is exactly the window-placement risk flagged below.

The table below records the box's *pre-install* state on 2026-09-18, kept for history:

| Component | State on 2026-09-18 |
|---|---|
| WSL (`wsl --status`) | Not installed (only the inbox `wsl.exe` stub) |
| `Microsoft-Windows-Subsystem-Linux` feature | Present, **disabled** |
| `VirtualMachinePlatform` feature | Present, **disabled** |
| `Microsoft-Hyper-V-All` | **Enabled** |
| Docker / Podman / VirtualBox / VMware | None installed |

**The user began installing WSL2 on 2026-09-18** (`wsl --install` from an elevated prompt, then a
reboot) and the session ended there. **First thing on resume: check whether it finished.**

```powershell
wsl --status        # "not installed" means the install didn't take
wsl --list --verbose
```

The repo is reachable from the distro at `/mnt/d/001_source/flyer_flipper` — no clone needed.

**Native AOT cannot cross-compile:** `dotnet publish -r linux-x64` with `PublishAot=true` invokes the
platform linker, so the `linux-x64` publish and the Linux smoke test must both run *inside* WSL, not
from Windows.

#### Distro setup — status as of 2026-09-20

**DONE (no sudo needed).** .NET SDK **10.0.401** installed to `/home/jacob/.dotnet` via
`dotnet-install.sh --channel 10.0 --install-dir $HOME/.dotnet`. Microsoft's apt feed was skipped
deliberately — it has no Ubuntu 26.04 entry. `dotnet --list-sdks` succeeds. `global.json` pins
10.0.100 with `latestFeature`, which accepts the 10.0.4xx feature band, so `global.json` needs no
change.

`~/.dotnet` is **not** on the distro's default `PATH`, so every WSL build command needs a prefix:

```bash
export DOTNET_ROOT=$HOME/.dotnet; export PATH=$HOME/.dotnet:$PATH
```

**DONE (2026-09-20, run by the user).** `sudo` in this distro requires an interactive password, which a
non-interactive tool call cannot supply, so the user ran this themselves. Keep it that way — never try
to `sudo` from a tool call; it just fails. The command was:

```bash
sudo apt update
sudo apt install -y libicu78 clang zlib1g-dev libice6 libsm6
```

| Package | Why | State before the install |
|---|---|---|
| `libicu78` | **.NET itself will not start without ICU.** `dotnet build` dies with `Couldn't find a valid ICU package installed on the system` before any project work begins. Ubuntu 26.04's ICU soname is 78 — `libicu74`/`libicu76` do not exist here. | was missing — **hard blocker** |
| `clang`, `zlib1g-dev` | Native AOT link step. Only `/usr/bin/ld` is present; there is no `gcc` and no `cc`. | was missing |
| `libice6`, `libsm6` | Skia / Avalonia at runtime. | was missing |
| `libfontconfig1` | Skia font enumeration. | **already installed** |
| `libssl3` | TLS. | **already installed** (`libssl.so.3`) |

Do **not** work around the ICU blocker with `DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1`. It would let
the build run, but invariant globalization changes string casing and comparison — including the
case-insensitive wildcard and path-sort logic in `FileSystemImageSource` that this Linux pass exists
to verify. A green run under invariant mode would not be evidence of anything.

**Build artifacts.** Linux builds use `--artifacts-path /tmp/ff-linux` so the Linux `obj/bin` never
clobbers the Windows ones in the shared tree (the repo lives on `/mnt/d`, visible to both). Keep
using that flag; without it the two platforms invalidate each other's restore on every switch.

### Done so far (Windows side)

- Full suite green on Windows: **252/252** (`dotnet test -c Release`), 0 build warnings.
- `win-x64` Native AOT publish clean, exit code 0, no warnings. (Remember the `vswhere.exe` PATH
  workaround under "Environment quirk" above.)
- **Cross-platform fix — Linux Skia natives in tests.** The `SkiaSharp` metapackage ships Win32 and
  macOS natives only; `FlyerFlipper.Tests` had no Linux native asset, so every test touching the
  Imaging project would have failed on Linux with `DllNotFoundException` for `libSkiaSharp`. Added
  `SkiaSharp.NativeAssets.Linux` 2.88.9 to the test project (the app already gets it transitively via
  `Avalonia.Desktop`). Verified `runtimes/linux-x64/native/` now lands in the test output.
- **Cross-platform fix — nondeterministic enumeration order.** `FileSystemImageSource` sorted with
  `StringComparer.OrdinalIgnoreCase` alone. On a case-sensitive file system `A.jpg` and `a.jpg` can
  coexist and compare equal, and `List.Sort` is unstable, so their grid order would vary between
  runs. Extracted `FileSystemImageSource.ComparePaths` (case-insensitive, ordinal tiebreak) with
  `InternalsVisibleTo` on Infrastructure; 2 new tests.

### Audited and confirmed fine for Linux

- `JsonSettingsStore.DefaultFilePath` — `SpecialFolder.ApplicationData` resolves to `$XDG_CONFIG_HOME`
  or `~/.config` on Linux, matching the documented behaviour. Atomic save uses `File.Move(overwrite)`.
- `FileSystemImageSource` wildcard matching is explicitly case-insensitive
  (`MatchCasing.CaseInsensitive` + `MatchesSimpleExpression(ignoreCase: true)`), so `*.jpg` still
  matches `PHOTO.JPG` on Linux. `AttributesToSkip = Hidden | System` also skips dot-files there,
  since .NET maps them to `FileAttributes.Hidden` on Unix.
- No hard-coded drive letters or `\` separators anywhere in `src/`. The three Windows-looking path
  literals in tests are inert strings, not file-system operations.
- `OutputType=WinExe` is correct for a cross-platform Avalonia app (treated as `Exe` off Windows).

### Session 2026-09-20 — what was done

- Confirmed the tree still matched the uncommitted list above; `HEAD` still `69d1396`.
- Re-established the Windows baseline: `dotnet test -c Release` → **252/252 passed, 0 failed**.
- Confirmed WSL2 installed and running (Ubuntu 26.04.1, WSLg present).
- Installed .NET SDK 10.0.401 into `~/.dotnet` in the distro (no sudo required).
- User ran the `sudo apt install`; all 5 packages confirmed installed (clang 21.1.8).
- **First real Linux test run: 10 failures / 252.** All ten traced to **one** root cause — below.
- Fixed it; **Linux now 252/252**, and Windows re-verified **252/252** with the same changes.
- **`linux-x64` Native AOT publish: clean, zero warnings.** Produces a 20 MB stripped ELF PIE
  executable alongside `libSkiaSharp.so` and `libHarfBuzzSharp.so`.
- **Launch check:** the published binary ran 20 s under WSLg with empty stderr and had to be killed
  by `timeout` (exit 124) — i.e. it started and stayed up rather than crashing. This is a *liveness*
  check only; it is **not** the smoke test, which is still the user's to do.

#### Linux failure (fixed) — Windows path literals in test fixtures

10 tests failed on Linux: 5 in `ProcessorImplementationTests`, 3 in `Pipeline`, 1 in
`DiagnosticLoggingProcessorTests`, and `ImageStoreTests.ProcessorFailure_MarksSlotsFailed`.

Root cause, shared by all ten: fixtures hard-coded Windows literals such as `@"C:\flyers\gig.png"`
and handed them to `ImageReference`. `ImageReference.FileName` is `Path.GetFileName`, which on Linux
correctly treats a backslash as an ordinary file-name character — so `FileName` returned the whole
string `C:\flyers\gig.png` rather than `gig.png`, and the `SourceFileName` metadata built from it
followed. Most of the failures were a blunt string mismatch. The `ImageStoreTests` one was sneakier:
its failure-injection processor keys on `Metadata[SourceFileName] == "image01.png"`, which never
matched, so the processor never threw, the slot never reached `Failed`, and the test died on a 5 s
timeout.

**This was a test-fixture bug, not a product bug.** The 2026-09-18 audit note claiming "the three
Windows-looking path literals in tests are inert strings, not file-system operations" was **wrong** —
they are not inert, because `FileName` derives from them. `ImageReference` itself was left alone
deliberately: teaching it to split on a backslash under Linux would be incorrect, since a backslash
is a legal character in a Linux file name.

Fix: new `tests/FlyerFlipper.Tests/TestSupport/TestPaths.cs` — `TestPaths.Folder("flyers")` and
`TestPaths.File("flyers", "gig.png")`, rooted at `C:\` on Windows and `/` elsewhere via
`Path.Combine`. Converted every fixture literal that feeds `ImageReference`, `ImageSourceQuery`, or
path metadata, across 8 test files.

Deliberately **not** converted: the literals in `ImageSourceViewModelTests`. Those tests are about
trimming whitespace and stripping quotes from a path the *user typed* (Explorer "Copy as path"), so a
Windows-shaped string is the realistic input and it never reaches a path API. They pass on both
platforms as they are.

#### Linux smoke test round 1 (user, 2026-09-20) — two defects, both fixed

The user ran the published `linux-x64` binary: the app runs and functions, and window **sizing**
restores correctly. Two things were wrong.

**Defect A — the theme was light on Linux, dark on Windows.** `App.axaml` asks for
`RequestedThemeVariant="Default"`, i.e. "follow the OS". Windows answers; Linux answers through the
XDG desktop portal, and WSLg has **no portal at all** — verified directly:

```
$ dbus-send --session --dest=org.freedesktop.portal.Desktop ... Settings.Read color-scheme
Error org.freedesktop.DBus.Error.ServiceUnknown: The name org.freedesktop.portal.Desktop
was not provided by any .service files
```

Avalonia then falls back to *light*. Fixed per decision 18: new `FlyerFlipper.UI/Theming/StartupTheme.cs`
forces Dark only when nothing can be asked, detected by looking for the portal's D-Bus service file in
the XDG data directories (no D-Bus call, so startup stays synchronous and AOT-friendly). Note a session
bus **does** exist under WSLg, so `DBUS_SESSION_BUS_ADDRESS` is useless as a discriminator — the
service file is the signal that works.

**Defect B — window placement never restored.** This took real digging; throwaway Avalonia probes
under `/tmp/ffprobe` (outside the repo) established the facts, none of which reproduce on Windows:

| Probe finding | Windows | WSLg / XWayland |
|---|---|---|
| Position set *before* the window is mapped | honoured | **silently discarded** — accepted, then the WM places the window where it likes |
| `Window.Position` read back after setting it | exact, `delta=(0,0)` | **32 px short on both axes**, every time |
| Position set *after* the window is on screen | honoured | honoured |
| User drags raise `PositionChanged` | yes | yes (confirmed by the user driving a probe) |

Those two combined into the observed symptom. The pre-show position was dropped, so the window sat at
the WM's default spot, reported through the −32 offset as `-22,-22`. That got saved; on the next launch
`IsReachable` did this:

```
overlapX = min(-22+1062, 3840) - max(-22, 0) = 1040  >= 120  ✓
overlapY = min(-22+  24, 2160) - max(-22, 0) =    2  >=  24  ✗
```

— only 2 px of title bar on screen — so the placement was discarded and the window centred, which WSLg
again turned into its default spot, which re-saved `-22,-22`. Self-reinforcing, and `-22,-22` never
changed across runs. Had the reachability test not caught it, the read-back offset alone would have
walked the window −32,−32 per launch.

Fixed per decision 19, in `WindowPlacementTracker.CompleteRestore`: after the window opens, re-apply the
saved position and then re-ask until the window reports the target back (max 5 attempts, 400 ms apart),
with `_restoreTarget` pinning the tracked position so the half-settled values are never saved back.
`WindowPlacementRules.OriginCorrection` computes each next assignment.

**One trap worth recording:** the correction must measure the offset against *what was last assigned*,
not against the target. Measuring against the target oscillates — observed live, with target `56,132`:

```
tick 0  reported=-22,-22  -> assign 134,286
tick 1  reported=102,254  -> assign  10, 10
tick 2  reported=-22,-22  -> assign 134,286   (repeats until attempts run out)
```

`OriginCorrection` therefore takes both the target and the last assignment, and
`OriginCorrection_DrivenAsTheTrackerDoes_ConvergesOnTheTarget` pins the loop's convergence, `56,132`
included.

`IsReachable` was deliberately **not** changed. With the drift fixed it only fires for the case it was
written for — a saved position on a monitor that is no longer attached.

**Verified after the fix** (AOT binary, unattended, two launches per seed):

| Seed | Run 1 saved | Run 2 saved |
|---|---|---|
| `56,132` (the value that used to oscillate) | `56,132` | `56,132` |
| `500,300` | `500,300` | `500,300` |
| `1200,640` | `1200,640` | `1200,640` |

Exact round trip, no drift. A trace also confirmed the intended shape on every launch:
`reported=-22,-22 → assign target → reported=target−32 → assign target+32 → reported=target → done`,
i.e. two corrections and stop. On Windows the first tick already reports the target, so the loop makes
no assignments at all.

Suite: **275/275** on Windows and Linux (23 new tests since the fixture fix).

#### Startup position jump — fixed (user report, round 2)

With placement restored, the window was visible at the window manager's default spot for a moment
before jumping to the saved position — unavoidable given that WSLg only accepts the position *after*
the window is mapped. `WindowPlacementTracker` now sets `Opacity = 0` before the window is shown and
restores it from every exit of the restore, so the jump happens while invisible.

Probe measurements drove the timing: WSLg reveals its own position about **140 ms** after `Opened`
(not the 400 ms first guessed), so `RestoreSettleDelay` dropped to **150 ms**. The window is hidden
~450 ms on Linux (settle + two assignments) and ~150 ms on Windows, where the first check already
matches and no assignment is made.

**Testability note.** `DispatcherTimer` does not tick under `Avalonia.Headless` — neither
`Dispatcher.UIThread.RunJobs()` nor `AvaloniaHeadlessPlatform.ForceRenderTimerTick()` drives it — so a
hidden window with a timer-driven reveal was untestable, and "app never becomes visible" is too bad a
failure to leave uncovered. The tracker now takes an injectable `Action<TimeSpan, Action>` scheduler
(public parameterless constructor still uses `DispatcherTimer`, so DI is unchanged). Tests run the
steps immediately, including `Tracker_RevealsTheWindowEvenWhenThePositionNeverSticks`, which drives a
window manager that refuses every position and asserts the window is still revealed.

#### `<ApplicationManifest>` — resolved, no change needed

`src/FlyerFlipper.App/FlyerFlipper.App.csproj` sets
`<ApplicationManifest>app.manifest</ApplicationManifest>` unconditionally. The open question was
whether that needs a Windows-only condition. It does **not**: the `linux-x64` Native AOT publish
completed with zero warnings and a working binary — the SDK ignores the manifest for non-Windows
targets. Leaving it unconditioned.

### Still to do

- [x] WSL2 installed; .NET 10 SDK installed in the distro; apt dependencies installed.
- [x] `dotnet test -c Release --artifacts-path /tmp/ff-linux` inside WSL — **252/252**.
- [x] Windows suite still green with the fixture fix — **252/252**.
- [x] `dotnet publish -r linux-x64 -c Release --self-contained` (AOT) inside WSL — clean, no warnings.
- [x] `<ApplicationManifest>` question resolved — no condition needed.
- [x] Linux smoke test, first pass (user, 2026-09-20): app runs and functions; window **sizing**
      restores correctly. Found two defects — window **placement** never restored, and the theme was
      light on Linux while dark on Windows. Both fixed below.
- [x] Window placement on Linux — fixed and verified (decision 19).
- [x] Theme — fixed per the user's choice (decision 18).
- [x] Startup position jump — fixed (user report, 2026-09-20): the window was briefly visible at the
      window manager's default spot before being moved to the restored position. The window is now
      held transparent until the restore converges. Measured: WSLg settles ~140 ms after `Opened`, so
      the settle delay dropped 400 ms → 150 ms; hidden for ~450 ms on Linux, ~150 ms on Windows.
- [x] **Linux smoke test, second pass (user, 2026-09-20):** dark theme confirmed, position restores.
      **Residual, accepted:** the window *frame* still visibly jumps at startup, though the contents
      do not. `Opacity = 0` hides the client area, which Avalonia renders; under WSLg the frame is
      drawn **server-side by the compositor**, so it is not ours to hide. Ruled out: positioning
      off-screen before showing (the window manager discards any pre-map position — the same reason
      the restore has to run post-map), and mapping minimized then restoring (trades the jump for
      taskbar flicker and a restore animation). Expected to disappear in **Slice 8**: with
      `SystemDecorations="None"` there is no server-side frame, so the whole window is client area
      and `Opacity = 0` hides all of it. Re-check this after Slice 8.
- [x] **Windows re-check (user, 2026-09-20):** placement and theme both good. Binary: `/tmp/ff-linux/publish/FlyerFlipper.App/release_linux-x64/FlyerFlipper.App`
      (`/tmp` does not survive a WSL shutdown — re-publish if it has gone).
- [x] *()* Known cost, accepted for now: the pre-show hide buys nothing on Windows, which honours the
      pre-show position anyway, yet still costs one settle delay (~150 ms) of blank before the window
      appears. It is kept because pre-hiding is the only thing that hides the *content* jump on
      Linux — hiding after the window is already mapped would have flashed regardless. Worth
      revisiting after Slice 8: if custom chrome removes the frame jump, the hide may be shortened
      or dropped.
- [x] **Display scaling — verified by the user on Windows (2026-09-20)** at 100% and 150%, in both
      directions, including a fresh launch after each change:
      - **Position restores correctly** across a scale change. Expected: `WindowPlacement.X`/`Y` are
        stored in *screen pixels*, which do not move when the scale changes.
      - **Physical window size changes with the scale — correct, not a bug.** `Width`/`Height` are
        stored in *device-independent* pixels, so 1062×789 logical is 1062×789 physical at 100% and
        1593×1183 at 150%, and the content scales with it. Preserving *physical* size instead would
        leave a 150% window only ~708 logical pixels wide while its menu bar, folder input and
        processor tabs are laid out for 1062 — controls would clip. The mixed units in
        `WindowPlacement` are deliberate and right.
      - **View → Image Scaling → Actual Size** looks correct at both 100% and 150%.
      - Not drift-prone: earlier runs held `1062×789` byte-identical across a dozen launches.
      - Gap found and deferred, not a regression: nothing clamps a restored window *down* to the
        screen it lands on. See PLAN.md Future enhancements. Unreachable on this hardware.
      - Linux scaling not exercised. `AVALONIA_GLOBAL_SCALE_FACTOR=1.5 ./FlyerFlipper.App` forces it
        (verified to drive `RenderScaling`, `DesktopScaling` and `Screen.Scaling`);
        `AVALONIA_SCREEN_SCALE_FACTORS` and `GDK_SCALE` have no effect in Avalonia 11.3.22.
- [x] MVP acceptance (STOP gate): user exercises the whole flow end-to-end on Windows and Linux — accepted 2026-09-20; Linux re-checked on the current build 2026-12-19.

---

## How to resume a fresh session

**Session ended 2026-09-20 at the Slice 7 manual-verification STOP gate.** Every automated check
in Slice 7 is green on both platforms; what is left is the user's hands-on smoke test and their
formal MVP acceptance. Do not start new work until they report back.

1. Read this file, then `PLAN.md`.
2. Read the memory index at `C:\Users\jacob\.claude\projects\D--001-source\memory\MEMORY.md`.
   The per-slice manual verification gate (`feedback_per_slice_manual_verification.md`) governs how
   Slice 7 ends: hand off, then STOP for the user's MVP acceptance.
3. Slices 1–12 are committed and pushed (`HEAD` = `3a84a42`) and all confirmed good by the user. The
   MVP was accepted on 2026-09-20 at the end of Slice 7; slices 8–12 are post-MVP. The tree is clean.
4. Re-establish the baseline on Windows: `dotnet test -c Release` should report **371/371**.
5. The Linux toolchain is fully set up. To confirm it survived a WSL restart:

   ```bash
   wsl -e bash -lc 'dpkg -s libicu78 clang zlib1g-dev libice6 libsm6 2>&1 | grep -c "^Status: install ok"'
   ```

   Expect `5`. If it is lower, ask the user to re-run the apt line — never try to `sudo` from a tool
   call, as this distro's `sudo` demands an interactive password and the call simply fails.
   - Every WSL dotnet call needs the `PATH` prefix:
     `export DOTNET_ROOT=$HOME/.dotnet; export PATH=$HOME/.dotnet:$PATH`
   - Every WSL build needs `--artifacts-path /tmp/ff-linux`, so Linux output does not clobber the
     Windows `obj/bin` in the shared `/mnt/d` tree.
6. The only open Slice 7 items are manual and belong to the user. If they have not yet reported
   smoke-test results, ask — do not start Slice 8 or any new work.
7. Slice 7 is committed; Slice 8 is not. Do not commit without the user asking.

### Open question for the user, carried over

None. MVP is accepted, slices 8–11 are committed and confirmed, and the tree is clean. Ask the user
what to pick up next; the Future enhancements list in `PLAN.md` is the menu.


---

## Slice 8 — custom window chrome (implemented 2026-09-20; confirmed by the user 2026-09-20)

Per PLAN.md decision 20. Started only after the user accepted the MVP and approved the Slice 7 work.

### What shipped

- `MainWindow` sets `SystemDecorations="None"` and an explicit `Background`, so the app owns the whole
  window. Root is now a `Panel` so the resize grips can overlay the content.
- `UI/Views/CaptionBar.axaml[.cs]` — app-drawn title bar: vector app mark, window title, and
  minimize / maximize-restore / close buttons, plus drag-to-move and double-click-to-maximize.
  The maximize glyph swaps to a restore glyph, and its tooltip follows.
- `UI/Chrome/WindowChromeRules.cs` — the two decisions worth testing on their own: `ToggleMaximized`
  (full-screen counts as enlarged, so it restores down) and `ShowsResizeGrips`.
- `MainWindow` resize grips: a 3×3 `Grid` of eight transparent 5px edge/corner cells, each tagged with
  its `WindowEdge` and calling `BeginResizeDrag`. The `Grid` and its centre cell have no background, so
  clicks in the middle fall through to the content. Hidden while maximized.
- The menu bar keeps its own row below the title bar — merging it into the title bar was offered
  during planning and **not** chosen.

**Glyphs are vector `Path` geometry, not icon-font characters.** Segoe MDL2 does not exist on Linux,
so a font-based caption would have looked different on each platform, defeating the point of the slice.

### Verified

| | Windows | Linux |
|---|---|---|
| Tests | **295/295** | **295/295** |
| AOT publish | clean, no warnings | clean, no warnings |

16 new tests: `WindowChromeRulesTests` (pure) and `Headless/CaptionBarTests` (title tracking, maximize
toggle + glyph swap, minimize, close, grips hidden when maximized, all eight edges present).

**Placement round trip re-verified on Linux** — this was the regression risk, since dropping system
decorations changes the window's frame extents and the restore corrects for a frame-vs-client offset.
Seeds `640,380` and `56,132` both round-tripped exactly over two launches each, size included.

### Deliberate limitations, to raise at the gate

- **Dragging a maximized window does not tear it off and restore it down.** The OS title bar does this;
  re-implementing it well (restore under the cursor, proportional grab point) is its own piece of work.
  Today a drag on a maximized window does nothing; double-click or the button restores it.
- **No drop shadow or rounded corners on Windows.** Those came from the OS frame. Avalonia can be asked
  for them, but it is a separate styling decision.
- **Aero Snap should still work on Windows** — `BeginMoveDrag` hands off to the OS move loop — but it
  has not been verified by hand.
- The app mark is a **vector placeholder**, not artwork. Swapping in a real icon is a later task, and
  would also give the window a taskbar icon.

### Residual startup flash on Linux — investigated, accepted

After the chrome landed, the user reported the startup jump was *nearly* gone on Linux: a brief
border still flashed at the window manager's default spot before the window appeared in place.

**Root cause, identified by the user on close inspection: it is the compositor's drop shadow.** The
window itself stays invisible; what flashes is the shadow WSLg would draw around the frame, at the
surface's first position. That shadow follows the **surface geometry**, not its contents, so nothing
the app renders — or declines to render — affects it.

Two fixes were tried against it and neither worked:

| Attempt | Result |
|---|---|
| `Opacity = 0` (kept) | Hides the app's own contents. Fixed the *content* jump; the shadow remains. |
| `Background = Transparent` + `TransparencyLevelHint = [Transparent]` | **No change. Reverted.** Asking for a transparent surface does not stop the compositor drawing a shadow for it. |

The transparency attempt was reverted rather than left in: it changed nothing, and carrying two extra
properties through save/restore is real complexity for no benefit. `Opacity = 0` stays, because it
still does the job it was added for — without it the app's contents render at the wrong position first.

**Accepted as a WSLg artifact.** One further idea exists and was not pursued: map the window at a
near-zero size so its shadow is negligible, position it, then set the real size. That needs
`MinWidth`/`MinHeight` temporarily cleared and would trade the shadow flash for a window visibly
growing into place — plausibly worse, and squarely a workaround for one compositor. Worth re-checking
on a real Linux desktop before spending anything more on it; a different compositor may not draw the
shadow at all, and Windows does not.

### Resize-grip cursors on Linux — environmental, not fixable in the app

The user confirmed the grips **resize correctly on both platforms**, but on Linux no resize cursor
appears on hover. Because there is no OS frame any more, nothing else hints that an edge is grabbable.

First hypothesis (**wrong**): a missing cursor theme. It fitted the edges neatly — Avalonia.X11 holds no
cursor-name strings, so it calls `XCreateFontCursor` with numeric ids that Xcursor remaps through the
active theme, and Adwaita ships no `left_side` / `right_side` / `top_side` / `bottom_side`, which is
exactly what the edge grips asked for. But it never explained the **corners**, whose names
(`top_left_corner` and friends) Adwaita does ship, and which showed no cursor either.

**Actual cause, established by one check:** hovering the folder-path `TextBox` does not produce an
I-beam either. That is a stock Avalonia control with a built-in cursor, nothing to do with this slice.
**No cursor change of any kind reaches the display under WSLg.** It composites each Linux window into a
Windows window and does not propagate X cursor changes. Nothing in the app can affect this, and no apt
package helps — `adwaita-icon-theme` and `libxcursor1` were already installed and the theme resolves.
Had theme lookup been the problem, X would fall back to its built-in cursor font and show *different*
shapes, not no change at all.

While chasing the wrong hypothesis the edge grips were switched to `SizeWestEast` / `SizeNorthSouth`,
with a test pinning all eight cursors. **Both were reverted at the user's request** once the real cause
was known: the change fixed nothing observable — Windows renders the two shapes identically and Linux
shows neither — so it was a diff with no demonstrated effect. The grips keep the `TopSide` / `LeftSide`
/ `RightSide` / `BottomSide` shapes they shipped with in `ad63d1e`.

Worth knowing if this is ever revisited: `Cursor` has no value equality, so two cursors built from the
same `StandardCursorType` compare unequal — a test has to compare `ToString()`.

### What WSLg cannot verify

Two Slice 8 defects on Linux both turned out to be WSLg compositor behaviour rather than app bugs:
the **startup shadow flash** and **absent cursor feedback**. Neither reproduces on Windows, and both
are plausibly absent on a real Linux desktop.

The conclusion worth carrying forward: **WSLg is good enough to verify the app's logic on Linux —
rendering, file system, settings, placement round trips — but not its window-manager or compositor
behaviour.** If chrome fidelity on Linux matters before shipping, it needs a real desktop session: a
Hyper-V Linux VM, which decision 17 already names as the fallback and which is available on this box.

### Still to do

- [x] Resize grips: confirmed working from all edges and corners on both platforms (user, 2026-09-20).
- [x] Resize cursors on Linux: **not fixable in the app** — WSLg propagates no cursor changes at all
      (a stock `TextBox` shows no I-beam either). Recorded as an environment limitation.
- [x] *()* **Manual verification (STOP — user; committed but never reported back):** drag by the title bar; maximize and restore by both the button and a double-click; minimize; close; confirm
      the frame looks the same on Windows and Linux.
- [x] *()* Confirm the residual Linux **startup frame jump is gone** — with no server-side frame the whole
      window is client area, which `Opacity = 0` hides. This was the main reason the slice was wanted.
- [x] *()* Confirm the menu bar, keyboard shortcuts, and the viewport still behave under the new root layout.
- [x] *()* If the frame jump is gone, revisit whether the pre-show hide still needs a full settle delay on
      Windows (it costs ~150 ms there and buys nothing).


---

## Slice 9 — flip and rotate processors (implemented 2026-09-20; confirmed by the user 2026-09-20)

Per PLAN.md decision 21. First work after MVP acceptance.

The user asked for "another image processing plugin". Built as **in-process processors**, like grayscale
and resize — the native plugin host (decisions 10–12) is still a future enhancement, and that reading
was flagged to the user rather than assumed silently.

### What shipped

| Layer | Flip | Rotate |
|---|---|---|
| Options | `FlipOptions(Enabled, MirrorHorizontally, MirrorVertically)` | `RotateOptions(enabled, angle)` + `RotationAngle` |
| Processor | `FlipProcessor` | `RotateProcessor` |
| UI | `FlipSettingsView` + view model + control provider | same shape, radio buttons |
| Settings id | `flyerflipper.flip` | `flyerflipper.rotate` |

Nothing had to change in the settings plumbing: `SettingsCoordinator` takes `IEnumerable<IImageProcessor>`
and filters to the configurable ones, so both persist automatically (decision 16 paying off).

### Decisions worth remembering

- **Default pipeline order is grayscale → flip → rotate → resize** — a *default*, not a guarantee.
  Geometry before resize means the resize box applies to the final orientation rather than being undone
  by a later quarter turn swapping the sides; flip before rotate because the two do not commute and a
  default has to pick one. `DefaultOrder_PutsGeometryBeforeResize` pins the shipped values.
  **Correction (user, 2026-09-20):** the first version of the rotate tab said "Rotation is applied
  before shrink-to-fit, so the size limits apply to the final orientation", which presents a default as
  a property of the app. Reordering the pipeline is a planned enhancement, and a different order
  produces real, sometimes desirable, visual results — resize-then-rotate is a legitimate thing to want.
  That sentence was removed, and the doc comments on `ProcessorOrder` and `RotateOptions` now say
  "default" explicitly. **No UI text should imply the order is fixed.**
- **UI wording avoids "flip horizontal"**, which is read both ways — as the mirror line or as the
  direction pixels move. The checkboxes say "Mirror left ↔ right" and "Mirror top ↕ bottom".
- **The rotation angle is validated, not merely typed.** `System.Text.Json` deserializes *any* number
  into an enum, so a settings file reading `"angle": 42` would otherwise have produced a real 42°
  rotation with clipped corners — the `switch` in `Process` has no arm for it, and `RotateDegrees(42)`
  would still have run. `RotateOptions` now rejects undefined values in its constructor, which
  `TryUpdateFromJson` already turns into a clean "rejected, settings unchanged". Found by a test written
  to assert the rejection; it failed, which is how the hole surfaced.
- Angles serialize as **names** (`"Clockwise270"`), via `UseStringEnumConverter` to match
  `AppSettingsJsonContext`. A hand-edited settings file stays readable and reordering the enum cannot
  silently change what a saved file means.
- Both processors suppress `SettingsChanged` when a change cannot alter output — toggling an axis while
  flipping is off, or changing the angle while rotation is off — so the folder is not reprocessed for
  nothing. Same pattern as `ResizeProcessor`.

### Test harness drift, fixed

`AppHarness` claims to compose "the real services and view models (as `Program.cs` does)", but it had its
own processor list, so the new tabs would have had **no UI coverage at all** while the headless tests
still looked green. Added flip and rotate to the harness's pipeline and tab host, deliberately
registering the providers out of order so the host's `Order` sort is exercised.

Six existing tests then failed because they hard-coded `["Grayscale", "Resize"]` and tab **index 1**.
They now select tabs **by name**, so the next processor does not break them again.

### Verified

| | Windows | Linux |
|---|---|---|
| Tests | **329/329** | **329/329** |
| AOT publish | clean, no warnings | clean, no warnings |

25 new tests. `GeometryProcessorTests` builds an image whose every pixel encodes its own coordinates, so
the assertions pin exactly where each pixel lands — not merely that the output is the right size. They
cover both mirror axes, all three angles, that a quarter turn swaps width and height, that flipping both
axes equals a 180° turn, and that four 90° turns return the original.

### Still to do

- [x] *()* **Manual verification (STOP — user):** exercise both tabs on a real folder. Confirm the rotation
      direction matches expectations, the flip axes are the right way round, a quarter turn visibly swaps
      the image's dimensions, and both settings survive a restart.
- [x] *()* Sanity-check the interaction with resize: rotate 90° with shrink-to-fit on and a non-square box
      (e.g. 800×400) and confirm the result respects the box in its final orientation — i.e. that the
      default order behaves as intended.
- [x] *()* Confirm no remaining UI text implies the pipeline order is fixed.


---

## Slice 10 — channel map processor (implemented 2026-09-20; confirmed by the user 2026-09-20)

Per PLAN.md decision 22. A "Channels" tab where each output colour channel reads from any source channel.

### Shape of the options

The request was phrased source → destination(s) ("red can be assigned to blue"; "each channel should be
able to be assigned to one or more other channels"). Modelled the other way round — **destination ←
source, exactly one source per destination**. Identical expressive power (blue into all three is
`Red = Blue, Green = Blue, Blue = Blue`), but a destination with *two* sources, which has no meaning,
cannot be represented at all. Flagged to the user when built rather than silently reinterpreted.

No combination is rejected. Collapsing every channel onto one is a legitimate request and the result is
supposed to look like that.

### Why bytes, not a colour matrix

`GrayscaleProcessor` uses an `SKColorFilter` colour matrix, so that was the obvious route. It would have
been wrong here: **Skia applies colour matrices to unpremultiplied colours.** The buffers are BGRA
*premultiplied*, so a matrix divides by alpha and multiplies back — rounding every partially transparent
pixel, and destroying colour entirely where alpha is 0. Moving whole channels needs no arithmetic at all:
every channel in a premultiplied pixel carries the same alpha factor, so copying one over another stays
premultiplied and stays exact. `LeavesAlphaAlone_AndDoesNotRoundPartiallyTransparentPixels` pins that
with an alpha of 17.

Two details the byte loop has to get right, both covered: all three source channels are read *before* any
is written (a rotate like `R←G, G←B, B←R` reads channels it also overwrites), and rows are walked by
**stride**, not by width × 4, so padded buffers are not shifted.

### Default order

`ChannelMap` is 50, i.e. **before** grayscale, so the two compose: rearranging channels changes which
colours dominate the resulting luma. After grayscale every channel is already equal and a remap would do
nothing at all. A default, not a rule — same framing as decision 21.

Consequence worth noting: **"Channels" is now the first tab**, where "Grayscale" used to be.

### Test fragility found and fixed

Two existing tests located the folder path box with `OfType<TextBox>().Single()` and a
`FindAncestorOfType<NumericUpDown>() is null` filter — both of which quietly depended on there being
exactly one or two text boxes in the whole window. The new tab's combo boxes broke that. Rather than
patch the filters, the folder box is now **named** (`x:Name="FolderPathInput"`) and both tests look it up
by name. `GrayscaleCheckbox_AppliesImmediately` also had to stop assuming grayscale is the selected tab.

### Verified

| | Windows | Linux |
|---|---|---|
| Tests | **353/353** | **353/353** |
| AOT publish | clean, no warnings | clean, no warnings |

24 new tests, including a red/blue swap, a three-way rotate, one source feeding all three outputs, the
partially-transparent exactness check, a padded-stride image, JSON round trip with channels written as
names, and rejection of out-of-range channel numbers.

### Still to do

- [x] *()* **Manual verification (STOP — user):** exercise the Channels tab on a real folder — swaps look
      right, one source can feed all three, settings survive a restart.
- [x] *()* Confirm the tab order change (Channels first) is acceptable.


---

## Slice 11 — invert processor (implemented 2026-09-20; confirmed by the user 2026-09-20)

Per PLAN.md decision 23. An "Invert" tab with one checkbox. Default order **75**, after the channel map
and before grayscale, exactly as the user specified — so it inverts the channels the user chose, and
grayscale weighs the inverted result.

### The one thing that is not obvious: alpha − value, not 255 − value

The buffers are BGRA **premultiplied**, so a stored channel holds <c>colour × alpha</c>. Inverting the
colour to <c>1 − colour</c> therefore stores <c>(1 − colour) × alpha</c> = <c>alpha − stored</c>.

`255 − stored` is right only when alpha is 255. Anywhere else it produces a colour channel **larger than
its own alpha**, which is not a valid premultiplied pixel and renders as a bright halo around anything
partially transparent. For a pixel with alpha 17 and channels (3, 7, 11) the correct result is
(14, 10, 6); the naive form gives (252, 248, 244).

Three tests pin this: the alpha-17 case by value, a sweep asserting no channel ever exceeds its own alpha
across the whole 0–255 alpha range, and invert-twice returning the original. A fully transparent pixel is
left alone, since alpha and stored value are both zero.

Same reasoning as the channel map for avoiding an `SKColorFilter` matrix: Skia would unpremultiply and
re-premultiply around the operation, rounding every partially transparent pixel.

### Verified

| | Windows | Linux |
|---|---|---|
| Tests | **366/366** | **366/366** |
| AOT publish | clean, no warnings | clean, no warnings |

13 new tests. Tabs are now **Channels · Invert · Grayscale · Flip · Rotate · Resize**.

### Still to do

- [x] *()* **Manual verification (STOP — user):** inverted images look right, inverting twice returns the
      original, the setting survives a restart. Worth a PNG with transparency if one is handy — that is
      where the premultiplied arithmetic shows.


---

## Slices 9–11 — verified and committed (2026-09-20)

The user confirmed all three processor slices and committed them:

| Commit | Slice |
|---|---|
| `8419bfe` | Flip and rotate |
| `5af91b5` | Channel map |
| `e002bbd` | Colour invert |

Slice 8 (custom chrome, `ad63d1e`) is also confirmed. The per-slice "still to do" verification lists
above are all satisfied; they are kept as a record of what was checked, not as open work.

Processor tabs now ship as **Channels · Invert · Grayscale · Flip · Rotate · Resize**
(`ProcessorOrder` 50 / 75 / 100 / 120 / 150 / 200 — defaults, not constraints; see decision 21).

### Worth knowing before adding the next processor

The shape is now well established, and each of the last three slices needed the same six touch points:

1. `Core/Processors/<Name>Options.cs` — validate any enum in the constructor;
   `System.Text.Json` will happily deserialize an out-of-range number otherwise.
2. `Core/Processors/ProcessorOrder.cs` — a new default order value.
3. `Imaging/Processors/<Name>Processor.cs` + register the options type in `ProcessorOptionsJsonContext`.
4. `UI`: settings view, view model, control provider.
5. `App/Program.cs`: three `AddSingleton` lines.
6. **`tests/.../Headless/AppHarness.cs`** — easy to forget, and forgetting it means the new tab has no UI
   coverage while everything still looks green. Adding it there also breaks any test that hard-codes the
   tab list or a tab index, which is the intended alarm.

Two pixel-level rules learned the hard way, both worth re-reading before writing a colour processor:
**the buffers are BGRA premultiplied.** Channel moves are exact and need no arithmetic; inversion is
`alpha - value`, never `255 - value`; and an `SKColorFilter` colour matrix unpremultiplies and
re-premultiplies around the operation, rounding every partially transparent pixel.


---

## Slice 12 — folder browse button (implemented 2026-09-20; confirmed by the user 2026-09-20)

Per PLAN.md decision 24. A "…" button between the folder box and **Load**.

### No custom browser was needed

The request allowed a hand-written folder browser as a last resort. It is not needed: Avalonia's
`StorageProvider.OpenFolderPickerAsync` covers every platform here, confirmed by probe rather than
assumed — which mattered, because the theme work had already shown WSLg has **no XDG desktop portal**,
and the portal is what Avalonia's Linux picker normally uses.

| Platform | Provider | `CanPickFolder` |
|---|---|---|
| Windows | `Avalonia.Win32.Win32StorageProvider` (native dialog) | true |
| Linux, real desktop | XDG desktop portal | true (expected; not exercised here) |
| Linux, WSLg (no portal) | `Avalonia.Platform.Storage.FallbackStorageProvider` | **true** |

So: one code path, no platform branching, no `UseManagedSystemDialogs` opt-in. Avalonia already falls
back to its own managed dialog where no portal exists.

### Shape

`IFolderPicker` keeps the view model testable without a window; `StorageProviderFolderPicker` finds the
window at call time via the application lifetime, the same approach `AvaloniaApplicationShutdown` uses,
because the picker is registered in DI before any window exists. The dialog opens at the current folder
when there is one (normalized first, so a pasted quoted path still works), and a folder that has since
been deleted just means "no preference" rather than an error.

Picking sets the path **and loads it** — what a browse button implies. Cancelling changes nothing; a test
pins specifically that it does not clear a path already typed.

`TryGetLocalPath()` can return null for a location with no file-system path (a portal handing back a
document-provider URI), which is treated as a cancel, since nothing downstream could open one.

### A control character got into a source file

While generating the new tests through a Python patch script, `\a` in a C# verbatim path literal was
interpreted by **Python** as a bell character, which landed in the `.cs` file as a literal `0x07`. The
tests still passed — it was only a fake path in a mock — and it is invisible in normal output; it showed
up only under `cat -A`. Removed, and a repo-wide scan for control characters in `src` and `tests` came
back clean. Worth remembering when writing C# escapes through a Python heredoc: use raw strings.

### Verified

| | Windows | Linux |
|---|---|---|
| Tests | **371/371** | **371/371** |
| AOT publish | clean, no warnings | clean, no warnings |

5 new tests. The UI one drives a **real mouse click** through headless input rather than
`RaiseEvent(ClickEvent)` — which does not invoke a `Command` binding, only a `Click` handler, and so
passed vacuously at first.

### Still to do

- [x] **Verified and committed by the user (`3a84a42`, 2026-09-20).**


---

## Slice 13 — warp processor (implemented 2026-09-21; approved with its revision 2026-11-27)

Per PLAN.md decision 25. A "Warp" tab: twist a circular region around a point, like water down a drain.

### Parameters, and the one that was not specified

Three settings as asked — horizontal offset, vertical offset, intensity. **A swirl also needs a radius,
and that was not among them.** Rather than invent a fourth control, the radius is derived: half the
shorter side of the image, i.e. the largest circle that fits, with the twist falling linearly from full
strength at the centre to nothing at that edge so there is no hard circular seam. Raised with the user
rather than buried; a user-set radius is the obvious next addition if the derived one is wrong.

**The vertical offset convention is the mathematical one, not the screen one** — positive is *upwards*,
the opposite of pixel row order — so the processor negates it when converting to pixel coordinates.
That is the single easiest thing here to get backwards, so
`OffsetsFollowTheStatedConvention` pins all four directions by asserting where the *unmoved* pixel
(the centre of the swirl) ends up.

Intensity is **whole degrees**, ±1080. Originally a `double`; made an `int` because a swirl gains
nothing from fractional degrees and an integer cannot be NaN — NaN would have turned every sample
coordinate into NaN and blanked the image, which had needed a validation rule to prevent.

### How it works

Reverse-mapped: for each *destination* pixel, rotate its offset from the centre by the twist angle for
that radius and read the source there. Pushing pixels forwards instead would leave gaps wherever the
spiral stretches them apart. Because the angle depends only on distance, no `Atan2` is needed — one
square root and one `SinCos` per pixel.

Sampling is **bilinear**, which is exactly correct on these buffers: they are premultiplied, and linear
interpolation of premultiplied colour is the form that does not bleed colour out of transparent pixels.
Two tests guard that — a fully transparent image stays fully transparent, and no colour channel ever
exceeds its own alpha.

### A real bug the UI test caught

The first version of the tab committed its values **only on focus loss** — not on Enter or the spinner
arrows, contrary to decision 15b and inconsistent with the Resize tab. It very nearly passed unnoticed:
the two offset fields appeared to work in the test because typing into the *next* field moved focus off
the previous one. Only the last field, intensity, exposed it.

The cause: `ResizeSettingsView` has code-behind that explicitly pushes the binding on `Enter` and on
`Spinned`, because `NumericUpDown` updates its `Value` while typing and the bindings therefore use
`UpdateSourceTrigger=LostFocus`. `WarpSettingsView` had the same bindings but not that code-behind.
Copied across, with the comment explaining why it exists. **Any future tab with a `NumericUpDown` needs
it too** — it is not optional polish.

### Verified

| | Windows | Linux |
|---|---|---|
| Tests | **406/406** | **406/406** |
| AOT publish | clean, no warnings | clean, no warnings |

35 new tests. Tabs are now **Channels · Invert · Grayscale · Flip · Rotate · Warp · Resize**.

### Still to do

- [x] *()* **Manual verification (STOP — user):** does it look like a drain? Do the offsets move the centre
      the way the convention says (positive vertical = up)? Does a negative intensity twist the other
      way? Do the values survive a restart?
- [x] *()* Decide whether the derived radius is right, or whether it should become a fourth setting.
- [x] *()* Worth a glance at performance on a large folder: the warp is a per-pixel `Sqrt` + `SinCos` over
      the full-size image, which is heavier than anything else in the pipeline so far.


---

## Slice 13, revision — warp settings became percentages (2026-09-21)

### What the user found

Testing the first cut: *"It looks like the warp has a hard-coded limit on the radius — at 1080° the
spiral is VERY tight, but the outer border looks the same as at 360°."*

Correct, and by construction. The radius was derived as `min(width, height) / 2`, computed independently
of intensity; the angle is `twist * (1 - distance / radius)`. Intensity scales how much rotation happens
*inside* the circle, never the circle. This was the derived-radius gap flagged when the slice was built —
the user's testing confirmed the derived value was not what they wanted.

### What changed, and why it is more than "add a radius"

Adding a radius raised the units question, and the answer changed the other settings too. **This is a
batch processor**: a folder can hold images of different sizes, and a radius in *pixels* covers most of a
small flyer and a corner of a large one. The same argument applies to the offsets, which were also pixels.

So offsets and radius are now **percentages of the source image**. Each is a percentage of a
**half-extent, so 100% reaches the edge**:

| Setting | 100% means |
|---|---|
| `Right+` | centre at the right-hand edge |
| `Up+` | centre at the top edge |
| `Radius` | the largest circle that fits (the old derived behaviour) |

Intensity stays whole degrees — it is an angle, not a distance, so it was never size-dependent.

Percentages are **decimals**: 1% of a large image is a coarse step for placing a drain.

The properties were renamed (`HorizontalOffsetPercent` and friends), which also means a settings file
written by the pixel version cannot be silently reinterpreted — the old keys no longer match and the
defaults are used instead. That is the wanted outcome: `-30` meant 30 pixels and now means 30 percent.

### Tests that encode the finding

- `RadiusControlsHowFarTheSwirlReaches` — a smaller radius touches strictly fewer pixels.
- `IntensityDoesNotChangeHowFarTheSwirlReaches` — 360° and 1080° leave exactly the same region untouched,
  but differ inside it. The reported behaviour, now the specified one.
- `TheSameSettingsCoverTheSameProportionOfDifferentlySizedImages` — the point of the whole change: one
  setting covers the same share of a 21px and a 41px image.
- `OffsetsFollowTheStatedConvention` gained 100% cases, pinning that 100% lands exactly on the edge.

One of those failed first time and the **test** was wrong, not the processor: it computed the boundary as
`20 * 0.7` for a 41px image where the processor uses `min(w, h) / 2 = 20.5`. Pixels between the two radii
are legitimately inside the swirl.

### Verified

| | Windows | Linux |
|---|---|---|
| Tests | **417/417** | **417/417** |
| AOT publish | clean, no warnings | clean, no warnings |

### Still to do

- [x] *()* **Manual verification (STOP — user):** the radius now changes the reach; 100% offsets put the centre
      on the edges; negative intensity reverses the twist; values survive a restart.
- [x] *()* Sanity-check across a folder of **differently sized images** — that is what the percentage change is
      for, and the only way to see it working.
- [x] *()* Still open from the first cut: performance on a large folder (per-pixel `Sqrt` + `SinCos`).


---

## Slice 13, second revision — the caps came off (2026-09-21)

The user asked whether intensity should allow unlimited rotation: *"I know that above a certain level it
is effectively not relevant, but there is no need to limit it, is there?"* — and then gave the reason
behind it: *"The goal is to have fun, playful effects."*

They were right, and the ±1080° cap was my aesthetic judgement rather than a technical constraint. The
maths is `twist × (1 − distance / radius)` for any twist, and `SinCos` is happy with large angles.

**Applied consistently**, not just to the setting asked about: the ±500% caps on the offsets and the
radius were the same mistake. What remains is only what is genuinely incoherent:

| Rejected | Why |
|---|---|
| NaN / infinity in any percentage | Every sample coordinate becomes NaN and the image blanks |
| A radius of zero or less | Not a big swirl or a small one — not a circle |
| An intensity that does not fit an `int` | The type cannot hold it |

Everything else is accepted, however extreme. This is now **PLAN.md decision 27**, written as a project
principle rather than a note on the warp, since it governs every processor: *a setting is rejected only
when it is incoherent, never because the result would look strange.*

The UI spinners still have a span (`SuggestedPercentRange`), but it is named and documented as an
affordance for the arrow buttons, not a validation rule.

New tests: `AnyAmountOfTwistIsAccepted` (up to `int.MaxValue`), `AnyFiniteOffsetIsAccepted`,
`ANonPositiveRadiusIsRejected`, and `AnExtremeTwistStillProducesAValidImage`, which checks that at
10,000, 1,000,000 and `int.MaxValue` degrees the output is still a valid premultiplied image — no NaN
coordinates, no channel exceeding its alpha. Dissolving into noise is fine; producing a corrupt buffer
would not be.

Also recorded in Future enhancements: a **random noise / glitch processor**, which the user raised as
worth having deliberately rather than only as a side effect of an extreme warp.

### Verified

| | Windows | Linux |
|---|---|---|
| Tests | **423/423** | **423/423** |
| AOT publish | clean, no warnings | clean, no warnings |


---

## Slice 13 — verified and committed (2026-11-27)

The user committed the warp processor as `3b248fe` and approved Slice 13 on 2026-11-27. The "still to
do" lists in the three Slice 13 sections above are satisfied; they are kept as a record of what was
checked, not as open work.

Processor tabs now ship as **Channels · Invert · Grayscale · Flip · Rotate · Warp · Resize**
(`ProcessorOrder` 50 / 75 / 100 / 120 / 150 / 170 / 200).

**Next (superseded 2026-11-28 — see Slice 14a below):** candidates offered to the user were: save/export
processed images; random noise / glitch processor; richer source
selection (recursive + wildcards). All are in PLAN.md "Future enhancements". The pipeline item there was
widened on 2026-11-27 to a fully customizable pipeline (multiple instances per processor, reorder, toggle,
per-instance settings); the user wants it tracked, not built yet.


---

## Slice 14a — save current image (verified by the user and committed `d1fe2a4`, 2026-11-28)

Per PLAN.md decision 28. The user chose: two slices (save current, then export all); export to a chosen
folder with original names; **same format as the source, overridable**; ask once about existing files
(14b). Asked why BMP could not be saved: SkiaSharp has no BMP *encoder* (it only decodes BMP), so we
wrote our own — the user accepted that, and "same as source" now covers all four readable formats.

### Shape

| Layer | What |
|---|---|
| `Core/Export` | `ImageFileFormat` + `ImageFileFormats` (extensions, `.jpeg` accepted), `ImageEncodeOptions` (format, quality 0–100, default 90), `IImageEncoder` + `ImageEncodeException`, `IProcessedImageWriter` / `ProcessedImageWriter` |
| `Imaging` | `SkiaImageEncoder` (PNG/JPEG/WebP via Skia) and `BmpEncoder` (ours: 24-bit when opaque, 32-bit `BITMAPV4HEADER` with alpha mask otherwise; un-premultiplies; bottom-up rows) |
| `UI/Dialogs` | `ISaveFilePicker` + `StorageProviderSaveFilePicker`; shared `StorageLocations` helper (folder picker refactored onto it) |
| `UI/ViewModels` | `SaveImageViewModel`: `SaveImageAsCommand`, status message (auto-hides after 4 s on success via `TimeProvider`; errors stay until dismissed) |
| `UI/Views/MainWindow.axaml` | File → *Save Image As…* (Ctrl+S) and a status toast at the top of the viewport |
| `App/Program.cs` | `IProcessedImageWriter` registered; the encoder is registered in `AddFlyerFlipperImaging` |

The writer reloads the source at full resolution and runs the current pipeline (decision 28b), encodes
to a hidden `.<name>.<guid>.tmp` beside the target, then `File.Move(overwrite: true)`. Saving over the
source file itself works because the decode finishes first.

### Worth knowing

- **Headless menu items in a closed menu do not re-read `CanExecute`.** They are not in the visual tree
  until the menu opens. The existing *Toggle Viewport Mode* item shows the same thing. The menu test opens
  the File menu before asserting. Not a bug in the real app.
- **NU1903 on `Microsoft.DotNet.ILCompiler` 10.0.12** now appears on Release build and publish — a NuGet
  security advisory (GHSA-p3jp-9v83-76w9) against the pinned AOT compiler package, not caused by this
  slice. Raised with the user; no version change made.
- **Visual Studio breaks on `OperationCanceledException` as "user-unhandled" — expected, not a bug.**
  (Not specific to this slice; raised by the user 2026-11-28.) Changing a processor setting while images
  are still processing cancels the earlier run. The exception is thrown inside the `Task.Run` lambdas in
  `ImageStore` (by `ThrowIfCancellationRequested` in the pipeline and processors) and caught where they
  are awaited, with `catch (OperationCanceledException) when (token.IsCancellationRequested)`. With
  *Just My Code* on, the debugger sees it leave our lambda into .NET's task code and breaks before the
  `await` catches it; pressing Continue reaches the catch. **Fix is a debugger setting, not code:** untick
  "Break when this exception type is user-unhandled" (or Exception Settings → CLR Exceptions →
  `System.OperationCanceledException`, plus `TaskCanceledException`). Do not "fix" it by catching inside
  the lambdas and returning a sentinel — that only serves the debugger and weakens the standard
  cancellation pattern.

### First WSLg run (user, 2026-11-28) — the file type and the name disagreed

The app runs under WSLg, and the save dialog opens there (so the fallback provider's `CanSave` is true).
The user found that **changing the file type in the managed dialog does not change the extension** in the
name box, so the suggested `.jpg` stayed while PNG was selected. The app then saved by extension, so the
file was a JPEG called `.jpg`: not corrupt, but not what was asked for. Windows' dialog rewrites the
extension itself, so the problem does not occur there.

Fixed per the user's go-ahead (PLAN.md decision 28f amendment):

- `StorageProviderSaveFilePicker` now calls **`SaveFilePickerWithResultAsync`**, available in Avalonia
  11.3.22, which also returns `SelectedFileType`. It maps that back to an `ImageFileFormat` and also sets
  `SuggestedFileType`. `ISaveFilePicker` now returns a `SaveFileResult(Path, SelectedFormat?)`.
- **`Core/Export/SaveFileNameRules.Resolve`** applies the four agreed cases:
  - The suggested extension with another type selected → the type wins and the extension is replaced.
  - Name and type agree → unchanged.
  - An extension the user typed → kept, as on Windows.
  - No extension → the selected type's extension is added (`name.` too).
  - An unwritable extension is still an error.
- **`IChoiceDialog` + `ChoiceDialogWindow`** is a reusable modal with its own chrome. It has one button
  per choice; the first is the default (Enter), and Escape or closing gives the cancel answer. When the
  app renamed the target and the new name exists, `SaveImageViewModel` asks *Replace / Cancel*. Cancel
  writes nothing and shows nothing. It is built for Slice 14b's three-way prompt too.
- Headless gotcha: send only the key *press* to a dialog that the key closes. The release then fails with
  "TopLevel must be a headless window", because the window is gone.

### Second WSLg run (user, 2026-11-28) — the dialog's prompt asked about the wrong file

The type/extension fix worked. But the managed dialog's own overwrite prompt checks the name *it*
returns. So with `name.jpg` suggested and the type switched to PNG:
- If `name.jpg` existed, the dialog asked about overwriting it, and then `name.png` was written.
- If both existed, there were two prompts: the dialog's, then ours.

The user also pointed out that our prompt runs after the dialog has closed, so its Cancel could not
return to the dialog the way the native "No" does.

Agreed and done:
- **`ShowOverwritePrompt = false`.**
- `SaveImageViewModel.PickTargetAsync` loops:
  1. Pick a file and resolve it with `SaveFileNameRules`.
  2. If that file exists, ask *Replace / No*. Escape or closing the prompt counts as No.
  3. "No" **reopens the dialog** on the final name, folder and type.
  4. Cancelling the dialog is the only way out without saving.
- So there is exactly one prompt, about the file really written, on Windows and WSLg.
- `SaveTarget.Renamed` was removed, since nothing uses it now.

Accepted trade-offs, discussed with the user:
- Windows now shows our prompt instead of its native one.
- A Linux **desktop portal** (a real GNOME or KDE desktop) may still prompt on its own, because the
  portal spec has no option to turn that off. A double prompt is still possible there when the app
  renames. Not testable under WSLg.
- Where it can happen at all: practically never on Windows, since the native dialog rewrites the
  extension itself. Yes under WSLg. Probably yes under GNOME, whose GTK dialog does not rewrite it either
  (believed, not verified). Usually not under KDE, which rewrites it by default.

### Third WSLg run (user, 2026-11-28) — the Replace prompt appeared in the monitor's top-left corner

The user asked for the prompt to be centred on the main window, or on the monitor if that is not possible.
The cause is decision 19's again: X11 under WSLg discards a position set before the window is mapped, and
`WindowStartupLocation.CenterOwner` is applied before mapping. The fix uses the same approach as the main
window's placement restore:

- **`WindowPlacementRules.CenterDialog`** (Core, pure) centres on the owner, or on the screen when there is
  no usable owner (for example, it is minimized). It then clamps the dialog wholly onto the screen's
  working area. A dialog bigger than the screen keeps its top-left visible. `WindowArea` was added beside
  `ScreenArea`.
- **`UI/Dialogs/DialogPositioner.CenterOn`** keeps `CenterOwner` as the first guess and holds the dialog
  at `Opacity = 0`. On `Opened`, if the dialog already reports the target (Windows), it is revealed at
  once. Otherwise it assigns the position and re-checks every 150 ms, up to 5 times, applying
  `OriginCorrection` for WSLg's 32 px read-back offset, then reveals it. The target comes from the owner's
  *reported* position and is compared with the dialog's reported position, so both are in the same origin.
- `WindowChoiceDialog` calls it, so Slice 14b's prompt gets it too.
- **Headless cannot reproduce WSLg's discard**: the headless dialog is already at the target on `Opened`
  (the Windows path). The retry path is proven only by the user's WSLg run.

### Verified

| | Windows | Linux |
|---|---|---|
| Tests | **510/510** | **510/510** |
| AOT publish | clean (only NU1903, above) | clean (only NU1903, above) |

### Still to do

- [x] **Each format:** saving as JPG, PNG, BMP and WebP all work, confirmed by the user, 2026-11-28.
- [x] **Basics (user, 2026-11-28):** each saved file matches the screen at full resolution;
      cancelling writes nothing; the menu item is disabled in the grid; Ctrl+S works.
- [x] **Replacing, on both platforms (user, 2026-11-28):** saving over an existing file shows only the app's *Replace file?*
      prompt (Windows' own no longer appears). "No" reopens the save dialog on that name, and cancelling
      that dialog writes nothing.
- [x] **On WSLg (user, 2026-11-28):** switch the file type without touching the name; the file saves under the new type's
      extension. Repeat with only the *old* name existing: no prompt. Repeat with both existing: exactly
      one prompt, naming the new file. Also type a name with no extension.
- [x] **Prompt placement on WSLg:** confirmed working by the user, 2026-11-28. The *Replace file?* prompt
      is centred on the main window, so the post-map retry path works.
- [x] **Prompt placement on Windows (user, 2026-11-28):** the prompt is centred on the main window. With the main window
      partly off-screen, it stays fully on the monitor.
- [x] ~~Try the save dialog on Linux~~ — opens under WSLg (user, 2026-11-28); led to the fixes above.

---

## Slice 14b — export all images (approved 2026-11-29; committed `4e17e98`, review changes `d7d0137`, `d4fa9de`, `8460dae`, `e303519`)

File → *Export All Images…* (Ctrl+Shift+E) opens a modal dialog: folder, format, quality → progress with
Cancel → summary. PLAN.md decision 28g (and its "details settled while building 14b") has the rules;
the Slice 14b entry lists the pieces.

### Choices I made that were not in the plan (the user may revise them)

| Question | What it does now |
|---|---|
| Where do format and quality live? | In the Export dialog. They persist (`settings.json` → `export`), and Save As uses them too: its dialog defaults to that type, and it writes at that quality. *Same as source* leaves Save As as it was. |
| Folder loaded with subfolders? | The subfolder structure is recreated under the output folder. A folder inside the image folder is refused, not only the image folder itself. |
| Two images, one output name (`a.jpg` + `a.png` → PNG)? | The second is not written and is listed in the summary. No renaming. |
| Output folder missing? | *(Changed 2026-11-29, see below.)* Offered for creation. |
| Settings changing mid-export? | Can't: the dialog is modal. |

### Worth knowing

- **The source-generated JSON serializer drops `init` property initializers** for keys missing from the
  file: they come back as `default(T)`. Found when an older `settings.json` (no `export` key) loaded
  `Export` as null, and `{"export":{"format":"Png"}}` loaded quality 0. Fix: `ExportSettings` is a
  positional record (constructor parameter defaults *are* honoured), and `AppSettings.Export` is
  nullable, with the coordinator using the defaults. **The same applies to the older `AppSettings`
  properties** (e.g. `Processors` would load as null from a file without that key). That's harmless
  today, because every file the app writes has every key, but hand-edited files could trip it.
  Not changed in this slice.
- **Dialogs now belong to the top window** (`AppWindows.Topmost()`, the most recently opened
  visible window), so the folder picker and the existing-files prompt open over the Export dialog
  rather than behind it. With no Export dialog open, that is the main window, as before.
- `Progress<T>` posts progress back to the UI thread asynchronously, so the progress text can lag one
  image behind; the summary is set from the export's own result.

### Verified

| Check | Result |
|---|---|
| Windows: `dotnet test` | **562/562** |
| Linux (WSL): `dotnet test` | **562/562** |
| `win-x64` Native AOT publish | clean (only the pre-existing NU1903 advisory) |
| `linux-x64` Native AOT publish (inside WSL) | clean |

### Still to do

- [x] **Manual verification (user, 2026-11-29):** export a real folder in each format, and with
      *Same as source*; open some outputs elsewhere; check they match the processed view at full
      resolution.
- [x] **Existing files (user, 2026-11-29):** export twice to one folder; the prompt appears once, with the count.
      *Skip existing* leaves the files alone, *Overwrite all* replaces them, and *Cancel* returns to the
      options having written nothing.
- [x] **Refusals (user, 2026-11-29):** the image folder itself is refused; so is a folder inside it when subfolders are
      included.
- [x] **Cancel part-way** (user, 2026-11-29) on a large folder: it stops promptly, leaves no `.tmp` files, and the summary
      says how many were written.
- [x] **A failing file** (user, 2026-11-29, with a generated `Corrupted.jpg` in HKFY_Flyers; delete it afterwards) (e.g. a corrupt image in the folder) is listed in the summary, and the rest are
      exported.
- [x] **Placement (user, 2026-11-29):** the Export dialog is centred on the main window (Windows and WSLg), and the folder
      picker and the existing-files prompt open over it.
- [x] **Persistence (user, 2026-11-29):** reopen the dialog, then restart the app: folder, format and quality are kept.
      Save As now defaults to the export format when one is chosen.

### Change during review (user, 2026-11-29): Save As works in the grid

Save As was single-view only by design (decision 28f). At the user's request it now also works in the
grid, saving the selected (highlighted) thumbnail. That is the same current image single view opens,
and the first image is selected whenever a folder loads, so it is disabled only when no image is
loaded. Nothing in the save path depended on single view, since it reloads from disk. Decision 28f is
amended. Tests: availability in both views, and the grid saving the selected thumbnail. Suite at
**563/563** on Windows.

- [x] **Manual check (user, 2026-11-29):** in the grid, select a thumbnail, then use Ctrl+S or the File menu. The dialog
      suggests that image's name, and the saved file is that image, processed.

### Change during review (user, 2026-11-29): Save As remembers its folder across restarts

The user found Save As always opening in the source folder. That was by design: the last save folder
was kept only until the app closed. By the user's choice (*last save, remembered*), the folder is now
stored as `ExportSettings.SaveFolder` (`export.saveFolder` in `settings.json`). The dialog opens there,
or before the first save in the Export All folder, or else in the image's folder. A remembered folder
that has been deleted is skipped. The Export dialog now updates the preferences with `with`, so it no
longer wipes the save folder. Decision 28f is amended. Suite at **568/568** on Windows.

- [x] **Manual check (user, 2026-11-29):** Save As somewhere other than the source folder, then restart the app. Save As
      opens in that folder. With no saved folder but an export folder set, it opens in the export
      folder.

### Change during review (user, 2026-11-29): Export All offers to create a missing folder

The folder box takes typed paths, so a folder that does not exist is no longer an error. The app asks
*Create folder?*: "The folder "X" does not exist. Do you want to create it before exporting?". *Yes*
creates it, with any missing parents, then carries on. Nothing in a new folder exists yet, so the
existing-files prompt never follows. *No* returns to the options, creates nothing, and does not
remember the folder. `ExportPlanner` no longer requires the folder to exist, but now refuses a
relative path (it would resolve against the app's start folder) and a path naming a file. A creation
failure (e.g. access denied) is shown in the dialog. Decision 28g(5) is amended.

Verified after all three review changes: **573/573** on Windows and Linux (WSL); `win-x64` and
`linux-x64` AOT publishes clean (only the pre-existing NU1903 advisory).

- [x] **Manual check (user, 2026-11-29):** type a folder that does not exist, nested two levels deep. *Yes* creates it and
      exports; *No* returns to the dialog with nothing created. A relative path such as `out` is refused.

### Tidy during review (user, 2026-11-29): window lookups moved out of `StorageLocations`

The user noted the window helpers did not belong on a class named `StorageLocations`. After discussing
names they chose **`AppWindows.Topmost()`**. It replaces both `TopWindow()` and `TopLevelForDialogs()`:
a `Window` is a `TopLevel`, so the pickers use its `StorageProvider` directly, and the separate TopLevel
lookup was redundant. `MainWindow()` is now only the fallback inside `Topmost()`. The folder helper
stays, renamed **`StorageFolders.TryGetFolderAsync`** (`git mv`, so history follows). Behaviour is
unchanged.

---

## Slice 15 — source-selection options (DONE; approved 2026-12-06)

A second row under the folder box: **Include subfolders**, a **Formats** drop-down (custom combo box:
closed it lists the checked formats, open it is a checked list) and a **Names** wildcard box. Changes
re-load the loaded folder at once. PLAN.md decision 29 has the rules; the Slice 15 entry lists the
pieces.

### Choices I made that were not in your answers (you may revise them)

| Question | What it does now |
|---|---|
| A blank format wildcard? | Used to mean "every file"; now means **no files**. This is what *None* becomes. A blank *name* wildcard still means `*`. The folder must still exist. |
| What does a reload do to the current image? | **Keeps it** if the new set still has it (by full path), and stays in single view; otherwise goes to the first image. Pressing Load on the same folder behaves the same way. |
| Labels with subfolders | The grid and single view show the **path relative to the image folder** (`2024\flyer.jpg`). Top-level images look as before. |
| Remembering the viewed image | Now by relative path (`viewedImagePath`), since file names stop being unique. An older file's `viewedImageFileName` is still read once, then no longer written. |
| Cleared Names box | Becomes `*` when it is applied, so the box always shows what is in force. |
| Pressing Load with an uncommitted Names edit | The edit counts for that load. |
| Status with no formats | "No images: no formats are selected." (not an error). |
| Settings hardening | A loaded `settings.json` missing `processors` (or with it null) gets an empty one, and a missing `version` becomes the current one. Before this, a hand-edited file without `processors` would have crashed the app at startup. |

### Worth knowing

- The drop-down is a `ToggleButton` styled with the Fluent ComboBox's own resources plus a
  light-dismiss `Popup` (`Views/FormatsDropDown.axaml`), not a new templated control. A test checks every
  resource key it uses exists in both themes, since a misspelt key would just leave it unstyled.
- The Names box commits on focus loss through a small `LostFocus` handler in `ImageSourceView`; I added
  it to the "attached behaviors" item in Future enhancements.
- `ImageReference` gained an optional `RelativePath` (set by `FileSystemImageSource`) and `DisplayName`.
  `ThumbnailItemViewModel.FileName` and `SingleImageViewModel.FileName` are renamed `DisplayName`.
- **Tooling:** the win-x64 AOT publish failed at link time with "'vswhere.exe' is not recognized". It
  worked once `C:\Program Files (x86)\Microsoft Visual Studio\Installer` was on `PATH`. This is the
  shell's environment, not the code. If you see it in your own publishes, that folder is missing from your PATH.

### Verified

| Check | Result |
|---|---|
| Windows: `dotnet test -c Release` | **627/627** (54 new) |
| Linux (WSL): `dotnet test -c Release` | **627/627** |
| `win-x64` Native AOT publish | clean (only the pre-existing NU1903 advisory) |
| `linux-x64` Native AOT publish (inside WSL) | clean |

### Follow-up fixes after the first manual pass (2026-11-29)

The user's checks all passed, with two visual complaints, both fixed:

- **The drop-down list covered the button's bottom border by 1–2 px** after a click opened it, until
  something resized the button. Cause: the Fluent toggle shrinks to `scale(0.98)` while pressed, and
  Avalonia's `Popup` places itself from the target's *rendered* transform when it opens. It re-places only
  when the target's layout bounds change, which is why a width change fixed it. Fix: the `combo` toggle
  keeps `RenderTransform="none"` when pressed, as a real ComboBox does. I confirmed it with screenshots of
  the real app: a click-opened list now sits exactly where an automation-opened, unpressed one does.
- **In horizontal layout the Names box didn't line up with the Formats box.** The labels now share a
  width (`SharedSizeGroup="OptionLabel"` under `Grid.IsSharedSizeScope` on the WrapPanel), so the two
  boxes' left edges align when wrapped. In the wide single-row layout, Names gets a few pixels more gap.
- **A click made the button flash** pressed → hover → pressed. While open, the `:checked` style painted
  the pressed colours. Once the list is up the pointer stops counting as over the button, so the colour fell
  back to pressed. A frame-by-frame screen trace showed a stock ComboBox going pressed → hover → *normal*
  while open. `:checked` now uses the normal ComboBox colours, and the trace matches the stock one.
- **The Formats box overflowed the 300 px side panel** after the user widened it (MinWidth 230; the
  "Formats" label plus 230 is more than the panel's 268 px of content). `MinWidth` can't give way, because
  layout enforces it after measuring. `FormatsDropDown` now has a `PreferredWidth` (230). It takes that when
  there's room and shrinks to the space on offer when there isn't, trimming its text with "…". Its grid column is
  `*` so a real width reaches it. Screenshots: 230 px in the vertical layout, and in the horizontal layout it
  ends exactly at the Load button's right edge. The horizontal-layout overflow test used to compare against
  the options row, which grows along with an over-wide child. It now compares against the panel edge, and
  failed before this fix.
- Four new headless tests (`SourceOptionsUiTests`), plus the stricter overflow test; each failed with its fix
  undone. Suite **631/631** on Windows and Linux (Debug).
- Considered and not done (user undecided): replacing the toggle with a real `ComboBox` subclass plus
  a copied Fluent template. That brings stock keyboard and screen-reader behaviour, but means fighting
  ComboBox's single-selection logic.

### Still to do

- [x] **Re-check (user):** the drop-down list sits under the button's border on the first open; a click
      no longer flashes (pressed → hover → normal, like the stock ComboBoxes on the Channels tab); in
      horizontal layout the Formats and Names boxes line up on their left edges, and the Formats box fits
      inside the panel (230 px wide in the vertical layout).
- [x] **Manual verification (user):** on a folder with subfolders: toggling *Include subfolders*,
      changing formats and typing a name filter each re-load at once (formats when the drop-down closes,
      names on Enter or leaving the box); the drop-down text matches the checks, including *None*;
      subfolder images show their relative path in the grid and single view; the current image survives
      a filter that keeps it; options and the viewed subfolder image survive a restart; the row wraps
      sensibly in horizontal layout (Ctrl+Shift+O).
- [x] **WSLg:** the drop-down opens under its button and closes on a click outside, like other pop-ups.
- [x] **Export with subfolders:** Export All from a folder loaded with subfolders recreates them.

---

## Slice 16 — large-folder thumbnail performance (DONE; approved 2026-12-06)

PLAN.md decision 30 has the rules; the Slice 16 entry lists the pieces. The user's four choices all matched
the recommendations: visible first, then fill up to a cap; a 256 MB cap that drops the farthest thumbnails;
reduced-size decoding for thumbnails; after a processor change, visible first, then the held ones.

### What changed

- **Loader:** `IImageLoader.LoadAtLeast(reference, minimumLongEdge)`. `SkiaImageLoader` decodes at the
  smallest scale the codec offers that's still at least that long on its longer edge: JPEG at eighths,
  WebP at any scale, PNG and BMP only at full size. Thumbnails ask for the thumbnail edge (256).
- **Store:** `IImageStore.SetVisibleRange(first, last)`. Thumbnail workers now pick their next job in this
  order: visible, then nearby (one screen either side, ahead first), then stale held ones nearest first, then
  new ones nearest first. New ones are added only while they fit under `ThumbnailCacheBytes`, or by
  displacing held ones farther away. Over the cap, the farthest held thumbnails are dropped, but never
  visible or nearby ones, and never one nearer than the thumbnail just added, so it always settles.
  Without a reported range, the current image is the centre. Workers exit when idle; anything that
  creates work pumps them again.
- **Grid:** rows (columns in horizontal layout) inside a `VirtualizingStackPanel`. `ThumbnailGridViewModel`
  works out the number per row and the visible range from the scroll viewport and the fixed cell size
  (constants `CellWidth`/`CellHeight`/`GridMargin`, matched to the XAML and checked by a test), and reports
  the range to the store. Regrouping on resize or an orientation change keeps the first visible image first.
  Scroll-into-view goes through the image's row.
- **Loading progress bars:** indeterminate only while shown (grid cells, single view, save status). See below.
- **Settings:** `SourceSettings.SelectedFormats` is `[JsonIgnore]`. It was being written to
  `settings.json` as a copy of `formats`, which was harmless but untidy.

### Measured on the real app (2,500 generated 1200×1600 JPEGs in five subfolders, Release build)

| | Last commit (`24e6fc2`) | This slice |
|---|---|---|
| Memory after loading | 2.65 GB, still climbing at 40 s | ~400–480 MB, flat within seconds |
| CPU while loading | ~5 cores for ~40 s | brief |
| CPU when idle | ~1.4 cores (progress bar animations) | ~0.01 core |
| Thumbnails on screen | after the load finishes | 1.5 s after Load; 1.5 s after jumping to the end |

### Worth knowing

- **Hidden indeterminate progress bars keep animating.** Every grid cell had one, bound only by
  `IsVisible`. That was the idle CPU, and it predates this slice (it was worse with 2,500 realized cells).
  `IsIndeterminate` now follows the same binding as `IsVisible`.
- **The app saves `settings.json` while running, not only on exit.** Automated real-app runs therefore
  change the user's saved folder. During this slice they briefly pointed it at a scratch folder with
  subfolders on. I restored it: folder `C:\Users\jacob\Pictures\HKFY_Flyers`, subfolders off, viewed image
  cleared, other settings untouched. From then on, the run scripts back up and restore the file around
  every run.
- **A worker-start loop hung the first attempt.** A worker with nothing to do finishes synchronously, so
  `while (Workers < max)` never got there. The pump now counts the missing workers first.

### Verified

| Check | Result |
|---|---|
| Windows: `dotnet test` | **650/650** (19 new) |
| Linux (WSL): `dotnet test` | **650/650** |
| `win-x64` Native AOT publish | clean (only the pre-existing NU1903 advisory) |
| `linux-x64` Native AOT publish (inside WSL) | clean |
| Real app, 2,500 images | table above; screenshots show thumbnails at the start, at the end, and back again |

### Still to do

- [x] **Manual verification (user, approved 2026-12-06):** on a big folder (subfolders on), check that:
      - it opens quickly, and thumbnails arrive on screen first when scrolling;
      - memory stays bounded while scrolling end to end, and dropped thumbnails come back when you scroll
        back;
      - resizing the window reflows the rows without losing your place;
      - both orientations work;
      - a processor change updates what's on screen first;
      - clicking, double-clicking and returning from single view behave as before.

      A ready-made test folder of 2,500 images is in the scratchpad
      (`C:\Users\jacob\AppData\Local\Temp\claude\d2badf59290ce17a\97ba0e82-0ea7-457a-96dd-ac450f8d237f\scratchpad\bigfolder`).
- [x] **WSLg:** the virtualized grid scrolls and reflows the same on Linux.

### Follow-ups after the first review (2026-12-06)

- **Horizontal grid "cut off" at the right edge (`9dfa764`, committed by the user).** The scroll bar was
  there. The Fluent scroll bar hides itself down to a thin line, and with 2,500 images its thumb is only a
  few pixels wide. What looked wrong was the dark cell boxes: they read as a margin on three sides, with
  boxes sliced at the fourth. The cells now have no background of their own (decision 30h). A margin
  outside the scrolling area, so cells stop short of the window edge, was discussed and left for later.
- **Constant full garbage collections while loading (decision 30g; not committed).** Every pixel array is
  over 85 KB, so it goes on the large object heap, and filling that heap starts a full (gen 2) collection.
  Each thumbnail allocated a decode copy and a thumbnail copy, plus one per enabled processor that makes a
  new array. Now:
  - `Core/Imaging/PixelMemory`: inside a scope, `Allocate` returns zeroed native memory (a
    `MemoryManager<byte>`), freed when the scope ends. Outside a scope, it returns a managed array as
    before. Scopes are per-thread and nest. Using freed memory throws `ObjectDisposedException` rather
    than reading freed memory.
  - `SkiaImageLoader` decodes straight into the buffer (one copy fewer everywhere). `ToImageBuffer` and
    the Channels, Invert and Warp processors allocate through `PixelMemory`.
  - `ImageStore` runs each full-size and thumbnail job in a scope. Results are already copied into display
    images (the factory contract says so), so nothing outlives the job. The factory and processor docs
    now say they must not keep a buffer.
  - Save As and Export run outside a scope, so they're unchanged.

  Measured:

  | | Before | After |
  |---|---|---|
  | Benchmark, 1,000 thumbnails from the 2,500-image folder | 166 gen 2 collections, 653 MB allocated | 0 gen 2, 7 MB |
  | Benchmark, 219 HKFY flyers | 38 gen 2, 160 MB | 0 gen 2, 1 MB |
  | Real app, first 30 s loading 2,500 images (`dotnet-counters`) | 108 gen 2 (all in the first 3 s), 2,159 MB allocated | 1 gen 2, 29 MB |

  Release builds switch EventSource off (the app publishes as Native AOT), so `dotnet-counters` reads
  nothing. Measuring needs `System.Diagnostics.Tracing.EventSource.IsSupported` set to `true` in a scratch
  build's `runtimeconfig.json`.

| Check | Result |
|---|---|
| Windows and Linux (WSL): `dotnet test` | **657/657** (7 new: 6 `PixelMemoryTests`, 1 store test) |
| `win-x64` and `linux-x64` Native AOT publishes | clean (only the pre-existing NU1903 advisory) |
| Real app, HKFY flyers with processors on | thumbnails correct (screenshot) |

- **Collection spikes while scrolling (decision 30i; committed as `c014db2`).** (The loading fix above is committed as
  `39a96ed`.) Traced with `dotnet-trace` (allocation ticks with stacks, parsed with TraceEvent in a scratch
  tool) while scrolling the 2,500-image grid steadily for about 20 s. The image pipeline was only about 4%
  of what was allocated. The rest was Avalonia building cells: the virtualizing panel reused row
  containers, but Avalonia clears a reused container's content and builds the row template again. So each
  row's inner `ItemsControl`, and all its cells, were new every time a row scrolled in. The new cells also
  ran their bindings against the row before getting their own item, creating (not throwing)
  `BindingChainException`s. Now:
  - `ThumbnailRowsControl` (an `ItemsControl`) makes each row's container a `ThumbnailRowPanel` (a
    `StackPanel`). A reused container keeps its cells and gives them the new row's items. Cells are added
    or removed only when the count changes. The cell look stays in XAML, as the control's `CellTemplate`.
  - `LoadingIndicator` creates the cell's `ProgressBar` only while its thumbnail loads and removes it
    afterwards.
  - Scroll-into-view takes the row container as the panel directly.

  Measured (same scroll, Release build, GC events only):

  | | Before | After |
  |---|---|---|
  | Collections | 17 (one gen 0/1 a second, mostly gen 1) | 7 (6 gen 0, 1 gen 1) |
  | Pause total / longest | 170 ms / 18 ms | 54 ms / 13 ms |
  | Allocated (sampled, verbose run) | 96 MB | 40 MB |

  What's left is mostly Avalonia's own rendering and property-change traffic, plus progress bars being created
  for thumbnails that load as you scroll into new territory. Keeping each cell's progress bar once made (cells
  are now long-lived) would remove that last part.

| Check | Result |
|---|---|
| Windows and Linux (WSL): `dotnet test` | **660/660** (3 new, 1 rewritten in `LargeFolderGridTests`) |
| `win-x64` and `linux-x64` Native AOT publishes | clean (only the pre-existing NU1903 advisory) |
| Real app, HKFY flyers | grid looks and scrolls as before (screenshot) |

- **Collection churn while exporting (decision 30j; committed as `f84ad59`).** `ProcessedImageWriter`, used by
  Export All and by single-image Save, decoded, processed and encoded each image outside any
  `PixelMemory` scope. So every full-size buffer (the decode and each processor's output) was a managed
  array of several MB on the large object heap. It now opens a scope for each image; the buffers are freed
  once the file is written.

  Measured with a scratch benchmark: the real loader, writer and exporter, Invert and Grayscale on, 200 of
  the 1200×1600 test JPEGs, Release build:

  | | Before | After |
  |---|---|---|
  | Allocated | 4.4 GB (JPEG, PNG and BMP alike) | 2–3 MB |
  | Collections | ~175 (each one gen 2) | 0 |
  | Time | JPEG 10.6 s, PNG 21.3 s, BMP 9.6 s | JPEG 11.5 s, PNG 21.2 s, BMP 10.0 s (run-to-run noise) |

  Also fixed a test that failed now and then on Linux: `PixelMemoryTests.AScope_DoesNotReachOtherThreads`
  (from `39a96ed`) blocked on a `Task.Run` from inside a scope. A pool thread that waits on a task that has
  not started can run it inline, inside the scope, so the "other thread" was sometimes the same thread. It
  now uses a dedicated `Thread`. Production code never waits on a task inside a scope.

| Check | Result |
|---|---|
| Windows: `dotnet test` | **661/661** (1 new in `ProcessedImageWriterTests`, 1 fixed in `PixelMemoryTests`) |
| Linux (WSL): `dotnet test`, 15 runs in a row | **661/661** every run |

- **Tried and reverted: keeping each cell's progress bar (2026-12-06).** Each `LoadingIndicator` was
  made to create its bar once and keep it, hidden and stopped while idle. On the same 20 s scroll it was
  clearly worse: 16 collections (mostly gen 1, one gen 2) and 86 MB sampled, against 5 gen 0 and 33 MB
  for the committed version. The builds were identical apart from `LoadingIndicator.cs`, and the result
  held when repeated. The cause is in Avalonia 11.3.22: `VirtualizingStackPanel` removes a recycled row
  container from the tree (`RemoveInternalChild`) and adds it back when it reuses it, confirmed in its
  source and with a probe test. Every re-attach re-applies styles, resources and bindings and rebuilds
  rendering objects for everything in the row. A `ProgressBar` in every cell made each recycle dearer, and
  rows recycle far more often than thumbnails load. That re-attaching is also most of what is left in the
  committed version. The user chose to leave it there; a custom panel that keeps rows attached is under
  Future enhancements in PLAN.md.

---

## Slice 17 — resizable controls panel (DONE; approved 2026-12-06)

Requested by the user before the next planned slice. Design: PLAN.md decision 31.

### What shipped

- `UI/Views/SplitLayout.cs` (new): a control with a `Pane`, a `Content` and a `Thumb` splitter between them.
  `Orientation` (vertical stacks the pane on top), `PaneMinimum` (NaN = the pane's natural size along the
  split), `PaneExtent` (two-way; NaN = the minimum) and `ContentMinimum` (150). The splitter is 6 px,
  transparent, with a north-south or west-east cursor. Dragging back to the minimum sets `PaneExtent` to NaN.
- With a natural-size minimum the pane is only ever measured with unlimited height. Measuring it again at its
  final height broke growth: layout re-measures a control with its last constraint, so a taller tab could not
  make the pane taller (caught by `AtItsMinimum_ThePaneFollowsItsContent`).
- `MainWindow.axaml`: the controls `Border` (now `ControlsPanel`) and the image `Panel` sit in a `SplitLayout`
  named `Workspace`, in place of the inner `DockPanel`.
- `MainWindowViewModel`: `ControlsDock` and `ControlsWidth` are gone; `ControlsOrientation`,
  `ControlsMinimum` (NaN vertical, `HorizontalControlsMinimumWidth` = 300 horizontal) and `ControlsExtent`
  (remembered per orientation for the session) take their place.
- No processor view changed: the folder box already fills a star column, option rows wrap, and the number
  boxes and drop-downs keep their fixed widths (decision 31c).

### Automated verification (all green)

- `Headless/SplitLayoutTests.cs` (9 tests): layout in both orientations; drag limits and back to NaN; following
  content that grows; a shrinking window; cursor per orientation; main-window folder box widening and inputs
  keeping their height; extent kept per orientation.
- Suite **670/670** on Windows and on Linux (WSL). win-x64 AOT publish clean (only the known NU1903 on
  `Microsoft.DotNet.ILCompiler`).

### Still to do

- [x] User's manual verification (PLAN.md, Slice 17) — approved 2026-12-06.

---

## Slice 18a — pipeline step model under the hood (DONE — approved 2026-12-11, commit `1d32ee2`)

First of the customizable-pipeline slices (PLAN.md decision 32). Nothing should look or behave differently;
only the settings file format changes.

### What shipped

- `Core/Pipeline`: `IProcessorType` / `ProcessorType<TOptions>` (type id, display name, default order, makes a
  `ProcessorInstance`: a processor and its own `ProcessorSettings<T>`; rejects a processor whose `SettingsId`
  differs from the type id). The instance's settings are typed as the `IProcessorSettings` marker (implemented by
  `ProcessorSettings<T>`), not `object`; control providers take the same type and cast to their own `T`.
  `PipelineStep` (id, type id, instance; or *unavailable* with its saved options
  kept). `PipelineSteps`: the ordered list, default one step per type; `Load` (version 2), `LoadLegacy`
  (version 1 dictionary), `Capture`; `StepsChanged` for list changes, `Changed` for list or step settings.
- `ImageProcessingPipeline` gains a steps constructor: available steps in list order, then fixed stages (the
  debug-only diagnostic logger). Each `Process` call reads one snapshot. The fixed-processor constructor stays
  for tests.
- `Core/Processors/ProcessorTypeIds`: the seven ids; processors' `SettingsId` uses them.
- `Core/Settings`: `AppSettings` version 2: `Pipeline` (list of `PipelineStepSettings(Id, Type, Options)`) and
  `ActiveStepId`. `Processors` and `ActiveProcessorTab` are read only for migration and no longer written.
  Which path loads is decided by whether `pipeline` is present, not by `version`.
- `Imaging/Processors/BuiltInProcessorTypes` and `UI/Processors/BuiltInProcessorControls`: the seven types and
  their control providers, shared by `Program.cs` and the test harness. `IProcessorControlProvider` is now
  `TypeId` + `CreateControl(object settings)`, with a `ProcessorControlProvider<TOptions>` base; headers come
  from the type's display name.
- `ProcessorTabHostViewModel`: one tab per available step, rebuilt on `StepsChanged`, keeping the selected
  step; `SelectedStepId` / `SelectStep(Guid)`; `SelectTab(header)` kept for version 1 files.
- `SettingsCoordinator`: loads the step list (or migrates), restores the selection by id (or header), saves
  `Pipeline` and `ActiveStepId`, listens to `PipelineSteps.Changed`.

### Automated verification (all green)

- New: `Pipeline/PipelineStepsTests` (14), `ViewModels/ProcessorTabHostViewModelTests` (3), five step tests in
  `SettingsCoordinatorTests`, a version 1 load test in `JsonSettingsStoreTests`, and
  `SettingsPersistenceUiTests.AVersion1SettingsFile_ComesThroughTheUpgrade_AndIsRewrittenAsVersion2`.
- Suite **692/692** on Windows and Linux (WSL). win-x64 AOT publish clean (only the known NU1903).
- Real app (Debug and AOT) run on a **copy** of the user's settings file via `--settings-path`: the version 1
  file was rewritten as version 2 with all seven steps and their options, the Flip tab still selected, flip
  and channel map visibly applied; the AOT build read the version 2 file back. The real settings file was not
  touched (checksum unchanged).

### Still to do

- [x] User's manual verification (PLAN.md, Slice 18a) — approved 2026-12-11.

### Cleanups discussed 2026-12-11, to fold into 18b — done in 18b (see below)

- `ImageProcessingPipeline`: retire the fixed-processor constructor (move its tests to `PipelineSteps`) so
  `_fixed` only ever means the fixed tail, or at least rename it to say so.
- `ImageProcessingPipeline`: one private `IImageProcessor[]` accessor for the snapshot read, used by both
  `Processors` and `Process` (keeps the allocation-free array loop).

---

## Slice 18b — the list replaces the tabs (DONE — approved 2026-12-12, commit `e5d68ba`)

Second customizable-pipeline slice (PLAN.md decision 32c, 32d). Also folds in the two 18a cleanups.

### What shipped

- **On/off is the step's.** `PipelineStep.IsEnabled` (+ `EnabledChanged`, and `Runs` = on and available).
  `Enabled` is gone from all seven option records and from every settings view and view model. Grayscale
  and Invert have no options left (empty records kept so every type has settings); their view models are
  deleted and their views only describe what they do.
- **Events split** in `PipelineSteps`: `StepsChanged` (list replaced), `OutputChanged` (list, on/off, or
  settings of a step that is on), `Changed` (anything saved, including edits to a step that is off). The
  pipeline listens to `OutputChanged` and rebuilds its snapshot of the steps that run; the coordinator
  listens to `Changed`. So editing a step that is off is saved but does not reprocess the folder.
- **Processors:** the on/off checks are gone. The "don't reprocess" filters in Flip, Rotate, Channel map and
  Resize could no longer skip anything, so they were removed; Warp keeps its filter (moving the centre while
  intensity is 0). New `FlipOptions.HasEffect` is `[JsonIgnore]`.
- **Settings file:** `PipelineStepSettings` gains `bool? Enabled`. Missing (version 1, or 18a's version 2)
  means "read the options' `enabled`"; anything but `true` is off. Still version 2 (which path loads is by
  field presence, as in 18a).
- **UI:** `ProcessorTabHostViewModel` / `ProcessorTabHost` became `PipelineListViewModel` /
  `PipelineListView` (`git mv`). `PipelineStepItem` rows: checkbox (the step's on/off) + name; settings made
  on first selection. `ListDock` / `ListMargin` follow the layout: list left of the settings in the vertical
  layout, above them in the horizontal. Space toggles the selected row. `SelectTab` → `SelectByName`,
  `SelectedHeader` → `SelectedName`; the coordinator saves on `SelectedStepId` changes.
- **18a cleanups:** `_fixed` → `_fixedStages` (the fixed-stages-only constructor stays for tests, now
  documented as such); one private `CurrentProcessors` array accessor shared by `Processors` and `Process`.
- **Panel headings (user request during verification):** the controls panel is two headed sections, "IMAGES"
  (replacing the folder's "Image folder" label) and "PROCESSING STEPS", with a 1 px line between them; the
  steps' heading and line hide with the list. Chosen by the user: divider line + headings, "Processing Steps",
  folder heading "Images". That pushed the vertical layout's grid below one thumbnail row at the default
  1000×700 window (two grid tests failed), so, by the user's choice, the rows are compacted from 36 to 28 px
  (Fluent fixes the checkbox at 32 px; `MinHeight="0"` plus a -6 px vertical margin trims the empty space).
  The grid now gets 255 px at 700 px. New headless test for the headings' order and hiding.

### Automated verification (all green)

- Tests rewritten for the move (option records, processors, settings JSON, view models, coordinator,
  headless UI); new: on/off loading/migration theory, on/off and off-step event tests, pipeline skips off
  steps and ignores edits to them, row checkbox both ways, Space, settings position in both layouts,
  pre-18b step loads with `Enabled` null.
- Suite **693/693** on Windows and Linux (WSL) after the panel headings (692 before them). win-x64 AOT publish clean (only the known NU1903; this shell
  needed the VS Installer folder on `PATH` for `vswhere.exe`).
- Real app (Debug, then AOT) on a **copy** of the user's 18a-format settings file via `--settings-path`:
  every step's on/off moved out of its options onto the step with values intact (Grayscale off, the rest on),
  ids and the selected step kept, `options` no longer contain `enabled`; the AOT build read it back and wrote
  the pipeline unchanged. The real settings file was not touched (checksum unchanged).

### Still to do

- [x] User's manual verification (PLAN.md, Slice 18b) — approved 2026-12-12 (including the panel headings and
  compact rows).

## Slice 18c — reorder (DONE — approved 2026-12-12, commit `c71586c`)

Third customizable-pipeline slice (PLAN.md decision 32e). Also retires `IImageProcessor.Order` (left over from 18a).

### What shipped

- **Model:** `PipelineSteps.Move(stepId, index)` moves a step to its new position, keeping every step object
  (and its processor and settings) as it is. Unknown step or same place: returns false, raises nothing. Raises
  `StepsChanged` and `Changed` always, `OutputChanged` only when the order of the steps that run changes, so
  moving a step that is off (or past only steps that are off) does not reprocess the folder.
- **View model:** `MoveUpCommand` / `MoveDownCommand` on `PipelineListViewModel`, off at the ends. A move puts
  the selected step where the neighbouring row's step is, so steps without a row (unavailable types) are
  skipped over and one press always passes one row. Rows are now reused across rebuilds for steps still
  there, so a moved step keeps its row and its settings control; only rows for steps that are gone are disposed.
- **View:** a column of up/down chevron buttons beside the list (tooltips "Move up (Ctrl+Up)" / "Move down
  (Ctrl+Down)"), in both layouts, so it adds width, not height, in the vertical layout. Ctrl+Up/Down key bindings
  on the list. Rebuilding the rows took keyboard focus away with the moved row, so `PipelineListView` puts focus
  back on the selected row when the list loses focus to nothing (not when the user goes elsewhere).
- **`IImageProcessor.Order` removed** from the interface, all seven processors, the diagnostic logger and the
  test doubles. Steps run in list order; fixed stages run after them in DI registration order. `ProcessorOrder`
  is documented as the default list order only.

### Automated verification (all green)

- New: `Move` (position, same objects, saved order, no-op cases, out of range), output events only when the
  running order changes, the pipeline follows a move and Rotate/Resize order changes the result (400x200 with
  a 100-wide box: 100x200 one way, 50x100 the other); view model up/down, ends, skipping rowless steps, reload
  still makes new rows; headless Ctrl+Up/Down (repeatable, focus stays on the row), buttons off at the ends, a
  moved step's settings control kept; the relaunch test now moves Resize to the top and checks the order and
  selection come back. Order-based tests rewritten for list/registration order.
- Suite **703/703** on Windows and Linux (WSL). win-x64 AOT publish clean.
- AOT build started on a **copy** of the user's settings (`--settings-path`), wrote it back unchanged in shape,
  and closed cleanly. The real settings file was not touched (checksum unchanged).

### Still to do

- [x] User's manual verification (PLAN.md, Slice 18c) — approved 2026-12-12.

## Slice 18d — add, remove, duplicate, rename (DONE, approved 2026-12-13, commit `f6ac699`)

Fourth customizable-pipeline slice (PLAN.md decision 32f). The user chose, before implementation: Add puts the
step after the selected one and turns it on; Duplicate is an exact copy just below; Remove acts at once; Rename
is inline in the list.

### What shipped

- **Model:** `PipelineStep.Label` (+ `LabelChanged`; trimmed, blank or the type's own name becomes null) and
  `TypeName`; `DisplayName` is the label or the type's name. `PipelineSteps.Add(typeId, index)` (default options,
  on), `Duplicate(stepId)` (same type, options and on/off, just after; null for unknown or unavailable steps),
  `Remove(stepId)` (disposes the step after the events). New steps of a type already shown get the lowest free
  number ("Warp 2", "Warp 3"; a freed number is reused). One private `Commit` puts in a changed list that keeps
  the existing steps (move, add, remove) and raises `OutputChanged` only when the steps that run, or their order,
  change. A rename raises `Changed` only (saved, no reprocessing).
- **Settings file:** `PipelineStepSettings` gains an optional `Label`, written only when not null
  (`JsonIgnore(WhenWritingNull)`), so existing files are unchanged until a step gets a name of its own.
- **View model:** `AddOptions` (every type with a settings view, default order, each with its own command),
  `AddStep(typeId)`, `DuplicateSelectedCommand`, `RemoveSelectedCommand`, `RenameSelectedCommand`, all off with
  nothing selected. The rebuild selects an added row, or after a removal the row that took its place (or the new
  last row). `PipelineStepItem` gains `IsEditing`, `EditName`, `BeginRename` / `CommitRename` / `CancelRename`,
  and follows the step's label.
- **View:** the button column beside the list is now + (Add, a `MenuFlyout` of types), Duplicate, Remove, then
  (after a gap) Move up / Move down. Keys on the list: Ctrl+D, Delete, F2 (plus Space, Ctrl+Up/Down). A row's
  name becomes a `TextBox` while renaming: it takes the focus with the text selected; Enter or Tab keeps the
  name, Escape drops it, clicking away keeps it; Space, Delete, the arrows and Ctrl+D/Up/Down edit the name
  instead of acting on the list (see the fix below). A double-click on a row's name renames it (not on its checkbox).
  Focus goes back to the selected row after a rename, a removal or a move. The steps section no longer hides
  when the list is empty (it is needed to add a step); an empty list says "No steps. Use + to add one."

### Automated verification (all green)

- New model tests: add (position, on, defaults, events, unknown type and range), numbering (lowest free number,
  reuse, a renamed step frees its name), duplicate (copy just after, own settings, off copy does not reprocess,
  unavailable/unknown does nothing), remove (unsubscribed, reprocesses only if it ran, pipeline drops it), label
  rules (trim, blank, type name), rename saved without reprocessing, labels saved and loaded.
- New view-model tests: Add menu contents and order, add after selected, add to an empty list, duplicate, remove
  selection rules, removing everything, rename commit and cancel.
- New headless tests: Delete and Ctrl+D (repeatable, focus kept), F2 rename with typed text (a typed space does
  not toggle the step) and Enter, Escape, clicking away, double-click on the name vs the checkbox (real mouse
  input), the Add menu lists every type and adds after the selected step; the empty-list hint. New relaunch test:
  removed, duplicated, renamed and added steps, their options and on/off, and the selection all come back; no
  `"label": null` in the file.
- **Fix after the user's first check: typing did nothing in the rename box (only deleting worked).** The box
  marked every key-down handled, and on Windows a handled key-down drops the character that follows it (the
  headless tests typed with `KeyTextInput`, which skips the key-down, so they could not see it). Also found:
  Avalonia's list key bindings act even on keys the box has handled, so Delete during a rename removed the
  step. Now the box handles only keys that never type (plus Space, whose space it inserts itself, and Ctrl
  shortcuts without Alt, so AltGr still types), and the list's commands are off while a row is being renamed
  (`PipelineListViewModel.IsRenaming`; the side buttons grey out meanwhile). A new headless test types the way
  Windows does (key-down, then the character only if the key-down was not handled) and checks that Backspace,
  Delete, Ctrl+D and Ctrl+Up edit the name and leave the list alone. Suite **733/733** on Windows and WSL;
  AOT publish clean.
- Suite **732/732** on Windows and Linux (WSL). win-x64 AOT publish clean. The AOT build started on a **copy** of
  the user's settings and wrote it back (seven steps, no labels); the real settings file was not touched.

### Still to do

- [x] User's manual verification (PLAN.md, Slice 18d), approved 2026-12-13 after the rename typing fix: two or three Warps stacked in one image; add from the +
  menu (lands after the selected step, on); duplicate (button and Ctrl+D); remove (button and Delete) and add
  back; rename (F2 and double-click; Enter, Escape, clicking away); everything survives a restart; both
  orientations; remove every step and add one back.

## Slice 18e — named presets (DONE, approved 2026-12-13, commit `95bbb4f`)

Design choices (the user's, 2026-12-13): a **Presets** button on the PROCESSING STEPS heading line (not a row
above the list, which would cost height, nor a menu-bar menu); Save as… asks for the name in a **small dialog**;
a name already used **asks to replace** (Cancel goes back to the name dialog); **loading happens at once**;
**deleting asks first**; the button shows the **current preset's name with a `*`** once the steps differ from it,
remembered across restarts; a menu item **Save "name"** updates the current preset in one click; a **damaged
preset is reported when loaded** (status bubble), not marked in the menu.

### What changed

- **Core:** `Presets/IPresetStore` (list, load, save, delete; names matched ignoring case) and
  `PresetLoadException`; `PresetNames` (Windows file-name rules everywhere, trimmed, at most 100 characters);
  `PresetFile` (`version`, `steps`); `PipelinePresets` (save, load, delete, `Find`, `Restore` at startup, and the
  current preset with `IsModified`, kept up to date from `PipelineSteps.Changed`; steps compared by type, on/off,
  label and options, ids ignored). `PipelineSteps.Normalize` gives saved steps as they would be captured once
  loaded (options through their processors), so a preset file that leaves options out is not an "edit".
  `AppSettings.Preset` (left out when null).
- **Infrastructure:** `JsonPresetStore`: `presets/<name>.json` beside the settings file (beside a
  `--settings-path` copy too), written atomically; replacing "Mono" with "mono" leaves one file on a
  case-sensitive file system; damaged, empty or unreadable files give a `PresetLoadException` naming the file.
  `PresetFile` added to the source-generated JSON context (AOT).
- **UI:** `PresetsViewModel` (button text, quick save, save as with the replace loop, load, delete with
  confirmation, errors to the status bubble through the new `IStatusMessages`, which `SaveImageViewModel`
  implements); `PresetNameDialogWindow` (built in code like the choice dialog; Save off while the name can't be
  used, saying why); `PresetsButton` (menu built each time it opens, from the folder as it is then; names shown as
  plain text so an underscore is not an access key). The heading line is now a `Panel`: 4 px of the gap above
  the heading and 5 px below moved inside it as the heading's margin, and the button stretches to that height, so
  the controls panel is exactly as tall as before, whatever the font. `SettingsCoordinator` restores the current
  preset after the steps and saves when it changes.

### Automated verification (all green)

- Model: save (trimmed, current, unedited), refused names, every kind of edit marks it edited and undoing clears
  it, duplicate-then-remove is not an edit, load (any case, at once), damaged preset leaves steps and current
  preset alone, delete (current or not), `Find`, `Restore` (same, edited, sparse file, gone, damaged),
  `Normalize`.
- Store (real files): folder beside the settings, file name and JSON shape, round trip, sorted list ignoring other
  files, case-only rename leaves one file, delete, damaged files (four kinds) listed but not loadable, bad names.
  Name rules (allowed and refused, with reasons).
- View model: button text and `*`, save as (starting name, replace question, Cancel back to the name, Replace),
  cancelled dialog, quick save, load at once, damaged preset to the status bubble, delete asks, failures
  reported, refresh.
- Headless: the button sits on the heading line, the gaps from the divider to the list are unchanged, it fills the
  line centred on the heading, and a real click near its top edge opens the menu; menu with no presets; menu with
  presets (quick save when edited, underscore shown as is, Delete submenu, click loads); damaged preset in the
  status bubble; the name dialog (focus and selection, Enter trims, Save off with the reason, Escape cancels).
  Relaunch: preset file and `preset` written, `name*` after a restart with the steps as left, load, and a preset
  deleted outside the app is no longer current. Coordinator: restore, save on change, cleared on delete.
- **Fix after the user's first check: the Presets button did nothing.** The menu was only filled as it opened, and
  on a real window a menu flyout with no items does not open at all (the headless platform opens it anyway, so the
  tests passed). The menu is now kept filled from the view model at all times (rebuilt when the names, or the
  quick save, change), and the folder is still re-read on opening. `PresetsViewModel.Refresh` only replaces the
  names when they differ. Reproduced and confirmed fixed in the real app through Windows UI Automation (on a
  settings copy): before, pressing the button opened nothing; after, the menu shows Save as…, "No saved presets"
  and Delete. The button also gets an accessible name ("Presets"). New headless tests: the menu has items before
  it is ever opened; a preset added outside the app is listed when the menu opens. Suite **801/801** on Windows
  and WSL; AOT publish clean.
- **Fix after the user's second check: presets saved while the app ran did not show in the menu** (only after a
  restart). Each rebuild handed the flyout a new list, but the open menu keeps showing the list it was first given.
  Now the button owns one `ObservableCollection` as the menu's items and refills it in place. The headless tests
  had checked the flyout's own items, not what the open menu shows; they now read the open menu's presenter (new
  test: save, reopen, save again, reopen, as the user did). Menu items showing a name also get it as their
  accessible name. Confirmed in the real app through UI Automation on a settings copy: presets added while it
  ran appeared at the next opening each time, with Delete enabled. Suite **802/802** on Windows and WSL; AOT
  publish clean.
- Suite **799/799** on Windows and Linux (WSL). win-x64 AOT publish clean. The AOT build started on a **copy** of
  the user's settings, seeded with a preset file and `"preset"` naming it: it read the preset at startup and wrote
  the settings back still naming it. The real settings file was not touched, and no real presets folder was made.

### Still to do

- [x] User's manual verification (PLAN.md, Slice 18e), approved 2026-12-13 after the two menu fixes: save a preset, change the steps (the button gains a `*`),
  load it back (at once); Save "name" after an edit; Save as with an existing name (replace and cancel); delete
  (asks); presets and the current one survive a restart; a damaged preset file (edit one in the `presets` folder
  beside `settings.json` to break it) is reported when loaded, not fatal; the heading line looks right in both
  orientations and the grid keeps its full thumbnail row.

## Slice 18f — drag-and-drop reorder (DONE, approved 2026-12-13, commit `33060d9`)

Design choices (the user's, 2026-12-13): grab **anywhere on the row**; an **insertion line** shows where the row
will land (rows stay put, the dragged one dimmed, the list changes only on the drop); **Escape or letting go
outside the list** cancels.

### What changed

- **View model:** `PipelineListViewModel.MoveRow(from, to)`: moves a row to another row's place (skipping
  rowless steps, like up/down) and selects it; does nothing for its own place, out of range, or while renaming.
- **View:** `PipelineListView` code-behind handles the drag with pointer capture on the list (handlers that see
  events the rows already handled): a press on a row's name (not the checkbox or the rename box) arms it; moving
  4 px or more starts the drag (captures the pointer, dims the row); the gap under the pointer (rows whose middle
  is above it) places a 2 px accent line on a canvas laid over the list (hidden over the row's own place or
  outside the list); release drops through `MoveRow`; Escape (tunnelling key handler), release outside, or losing
  the capture cancel.

### Automated verification (all green)

- View model: down and up with selection, own place and out of range change nothing, no move while renaming,
  rowless step skipped over.
- Headless, with real mouse input: drag down (line between the right rows, row dimmed, nothing reprocessed until
  the drop, then exactly once; order, selection, dimming and line restored); drag to the top; a 2 px movement is
  a click; Escape cancels (and moving on with the button held does nothing); letting go outside cancels (no line
  shown outside); dropping on its own place changes nothing and shows no line; a press on the checkbox never drags.
- Suite **815/815** on Windows and Linux (WSL). win-x64 AOT publish clean; the AOT build started and closed on a
  **copy** of the user's settings; the real settings file was not touched.
- **Not checked in the real app:** a real drag cannot be driven through UI Automation without moving the user's own
  mouse, so the drag has been exercised headlessly only. (The two 18e bugs were headless-versus-real differences;
  this one uses only pointer events and capture, which the headless platform routes the same way, but the user's
  check is the first real-window run.)

### Still to do

- [x] User's manual verification (PLAN.md, Slice 18f), approved 2026-12-13: drag a row down and up, including to the very top and
  bottom; the line shows where it lands and the images update once on the drop; a click still selects, a
  double-click still renames, the checkbox still toggles; Escape and letting go outside cancel; both orientations.

## After Slice 18 — the two issues (investigated 2026-12-13)

**1. ~1,800 thumbnails processed at startup and after every pipeline change.** As designed in Slice 16 (decision 30):
the grid only realizes visible rows, but `ImageStore.PickNextThumbnail` makes visible thumbnails, then one screen
either side, then keeps filling nearest-first in the background until the memory cap (256 MB then: about 1,300 of
the user's 300×400 images' 192×256 thumbnails). A pipeline change makes every held thumbnail stale, and all are
remade (visible, nearby, then the rest nearest-first: decision 30e). The debug log's "Pipeline run #N" counts every
run, full-size and cancelled-pass ones included, hence 1,800+. Thumbnail work is already parallel (up to 4 workers).

**2. Export processes one image at a time.** `ImageExporter.ExportAsync` awaits each image before the next ("Writes
items one after another", Slice 14b); each write runs on a pool thread, but only one at a time.

**Change (user, 2026-12-13; committed `893bd7e`): the cap is configurable in `settings.json` only.** It was lowered to 64 MB to try it, then (user, same day) set back to the original **256 MB** default.
- `ThumbnailSettings` (`CacheMegabytes`) as `AppSettings.Thumbnails`, section `"thumbnails": { "cacheMegabytes": N }`.
  No user-facing option. **The app always writes the section** (user, 2026-12-13: so it is there to find when
  editing the file) with the value in effect: a file without it, or with an unusable value, gets the default; a set
  value is kept. Once written, a later change to the built-in default no longer reaches that file.
- `ImageStoreOptions.ThumbnailCacheBytes` default 256 MB (about 1,365 portrait-flyer thumbnails; 64 MB holds about 340);
  `ImageStoreOptions.From(ThumbnailSettings?)`: missing, zero or negative keeps the default; over 16 GB is capped.
  DI builds the options from `ISettingsStore.Load()` on their own, so it doesn't matter whether the store is created
  before or after the settings coordinator loads the file.
- Tests: options from the section (default, bad values, limit), the coordinator keeps a set value and adds the
  default when missing, the real store reads `cacheMegabytes`. Real app on a settings copy: a file without the
  section came back with `"thumbnails": { "cacheMegabytes": 256 }`; a 0 came back as 256. Suite **825/825** on
  Windows and WSL.
- Real app (debug build, on a **copy** of the user's settings and their folder): startup made **341** thumbnails
  with the 64 MB default and **1,365** with `"cacheMegabytes": 256` in the file, which the app kept when it saved.

**Decided (user, 2026-12-13): no further limit on thumbnail filling for now**; the settable cap is enough. Export
parallelism became Slice 19 (below).

## Slice 19 — parallel Export All (DONE, approved 2026-12-19, commit `3086c83`)

User's choices (decision 33): cores − 1 (1 to 8) at once, settable only in `settings.json`; progress line
unchanged (count + the image most recently started); thumbnail filling keeps running; Cancel abandons every
image in progress.
- **`ExportParallelism`** (Core/Export): `Default` = `Math.Clamp(ProcessorCount − 1, 1, 8)`; `From(int?)` uses
  a value above zero, capped at 64.
- **`ExportSettings.MaxParallelImages`** (`int?`, last positional parameter, JSON `maxParallelImages`);
  `ExportPreferences` drops zero or negative to null. `SettingsCoordinator.Capture` writes the value in effect,
  so the key is always there (real app on a settings copy, 12 cores: `"maxParallelImages": 8`).
- **`ImageExporter`** now takes `ExportPreferences`; reads the count at the start of each export. Workers
  (`Task.Run`) take indices with `Interlocked.Increment`; each outcome is stored in its slot; the summary is
  built from the slots in list order. Progress `Current` is now "the image just started". `Cancelled` =
  any image not done.
- Safe to run together: `ProcessedImageWriter.Write` shares nothing between images (`PixelMemory` scope is
  thread-static, temporary file names carry a GUID); the pipeline already runs concurrently for thumbnails;
  the dialog is modal so the steps cannot change; `ExportPlanner` already refuses two images with one destination.
- Tests: the old exporter tests run one at a time (exact order); new: no more than the set number in flight
  (peak exactly 3 of 7), failures in list order when they finish out of order, Cancel abandons both images in
  progress and starts no more, progress names every image and ends with the total; `ExportParallelismTests`;
  coordinator keeps a set value and writes the default when missing or 0; the JSON store reads and writes
  `maxParallelImages`. New tests passed 15 repeated runs. Suite **839/839** on Windows and WSL; AOT publish clean.
- User's manual check (2026-12-19): "MUCH MUCH faster".
- **Not a bug — a folder locked after a cancelled export (2026-12-19).** The user could not delete the export
  folder (under `Pictures`) afterwards: "open in another program". Windows Restart Manager showed the holder was
  `OneDrive.Sync.Service.exe`, not Flyer Flipper (not running; no `.tmp` files left; 6 of 876 files held). OneDrive
  was not set up to sync that folder and was disabled in Startup Apps, but its *Standalone Update* scheduled task had
  started the sync service. A real-pipeline reproduction (40 large images, 8 at once, cancelled after 10, folder
  deleted at once) passed. No change made. Tool kept for next time: a Restart Manager script listing the processes
  that hold files in a folder (session scratchpad `who-holds.ps1`, not in the repo).

## Slice 20 — keyboard navigation in the grid (DONE, approved 2026-12-26, commits `6bd33c9` and `41a2eac`)

User's request: Page Up/Down "muscle memory", and arrows to move the selection. Choices (decision 34): page keys
move the selection a screenful (like File Explorer); arrows spatial in both layouts; keys work whenever the
grid is shown (except in text boxes, the steps list and other controls that use them); extras: Home/End,
Enter opens.
- `GridMove` (UI/ViewModels): Left, Right, Up, Down, PageBack, PageForward, First, Last.
- `ThumbnailGridViewModel.MoveSelection`: along a row ±1 (Left/Right in the vertical layout, Up/Down in the
  horizontal one), across rows ±`ItemsPerRow`; from a column the short last row lacks, on to its last image;
  pages ±`RowsPerPage` × `ItemsPerRow` clamped to the ends; nothing selected → first image on screen
  (defensive: a loaded folder always has a selection). Raises `ScrollIntoViewRequested` every time.
  `OpenSelected` → `ShowSingle`.
- `MainWindow.OnPreviewKeyDown`: in grid mode, `HandleGridKey`; skipped when the source is in a `TextBox`,
  `ListBox`, `ComboBox`, `Slider`, `Menu` or `MenuItem`; Enter also skipped on a `Button`.
- `ThumbnailGridView`: `Focusable`, and any press in the scroller focuses it (no focus rectangle: that shows
  for Tab only), so after typing a folder path one click hands the keys to the grid.
- Tests: `ThumbnailGridKeyboardTests` (9, real key presses): arrows in both layouts, the short last row,
  pages with scrolling, pages at the ends, Home/End, Enter, the folder box keeping its keys until the grid is
  clicked, no effect in single view. `MainWindowKeyboardTests.Arrows_DoNotNavigate_InGridMode` encoded the
  old behaviour; now `Arrows_MoveTheGridSelection_WithoutLeavingTheGrid`. Suite **850/850** on Windows and WSL.
- **Change after the user's check (2026-12-26; approved, commit `41a2eac`): hover is a tint, not an outline.** The user saw a "ghost
  selection box" on the image they had clicked after moving the selection with the keys (noticed in the
  horizontal layout). Rendering real frames (temporarily: `Avalonia.Skia` + `UseHeadlessDrawing = false` in the
  test app, reverted after) showed it was the `:pointerover` style, a grey 2 px outline (`SystemChromeDisabledLowColor`)
  on the cell under the resting mouse, in both layouts. The user judged it working as designed but confusing:
  the same outline as the selection reads as a second selection whatever its colour. Now hover sets
  `Background` to `SystemControlHighlightListLowBrush` (the steps list's hover tint, follows light/dark) and no
  outline; only the selected cell has one. The cell's local `Background="Transparent"` moved into the base style
  (a local value would beat the hover style); it stays non-null so the whole cell is hit-testable. Checked in
  rendered frames, light and dark. Test: `Hover_TintsTheCell_WithoutAnOutline_SoItNeverLooksSelected`. Suite
  **851/851** on Windows and WSL.
## Slice 21 — remember the controls panel size between runs (DONE — approved 2026-12-26, commit `a1b64b0`)

The user picked it from the Future enhancements list. Built in the shape the plan already gave it (decision
31e's "kept for the session" becomes "saved"), so no design questions were asked.
- **`ControlsPanelSizes`** (Core/Layout, DI singleton): `Vertical`, `Horizontal`, `For(orientation)`,
  `Set(orientation, size)`, `Changed`. NaN = the minimum; anything not above zero, not finite, or past
  `MaxSize` (100,000) becomes NaN. `Changed` only on a real change (compared with `Equals`, so NaN = NaN).
- **`MainWindowViewModel`** takes it (last constructor parameter) in place of its two private extent fields:
  `ApplyOrientation` shows `For(orientation)`; a drag (`OnControlsExtentChanged`) calls `Set`; `Changed` shows the
  current orientation's size, which is how a restored size reaches the window.
- **`ControlsPanelSettings`** (`Vertical`, `Horizontal`, both `double?`, left out when null) as
  `AppSettings.ControlsPanel` (left out when null). **`SettingsCoordinator`** takes the service (before
  `TimeProvider`), sets both sizes in phase 1, captures them rounded to whole pixels (null while both are at the
  minimum) and subscribes to `Changed`.
- Tests: `ControlsPanelSizesTests` (defaults, per-layout, unusable sizes, `Changed`); `SplitLayoutTests` (sizes
  held in the service; a restored size shown for the current orientation only; dragging back to the minimum
  forgets it); `SettingsCoordinatorTests` (restored, saved rounded after a drag, section left out at the minimum,
  damaged sizes → minimum); `JsonSettingsStoreTests` (reads and writes `controlsPanel`, leaving out a missing
  size); `SettingsPersistenceUiTests.Relaunch_RestoresTheControlsPanelSize_ForEachLayout` (real splitter drags
  in both layouts, new session over the same file). Suite **865/865** on Windows and WSL; win-x64 AOT publish
  clean.
- Real AOT app on a **copy** of the user's settings: a hand-added `"controlsPanel": { "vertical": 520,
  "horizontal": 410 }` was read at startup and written back out (in the app's own formatting) on exit.
- **First check (2026-12-26): restore works, but dragging was jerky** (worse while images loaded) where an
  older Linux build was smooth. Each mouse move set `PaneExtent` → the bound `ControlsExtent` → the service's
  `Changed` → a restarted save countdown (a cancelled `Task.Delay` and a new token per move). At the user's
  suggestion, **`SplitLayout` now commits on drag end**: `DragStarted` starts a private drag size that the pane
  follows; `DragCompleted` (mouse up, or capture lost) sets `PaneExtent` once. A delta with no start (none in
  practice) still sets it straight away. Test:
  `WhileDragging_ThePaneFollows_ButThePaneExtentIsOnlySet_WhenTheDragEnds`; test drag helpers now raise start,
  delta and completed. Suite **866/866** on Windows; win-x64 AOT publish clean.

## Slice 22 — choose the theme from the View menu (DONE — approved 2026-12-26, commit `9531fed`)

The user asked for it (2026-12-26), from the Future enhancements item "User-selectable theme". Built in the
shape the plan already gave it, so no design questions were asked.
- **`AppTheme`** (Core/Appearance): `System` (first, so the default), `Light`, `Dark`. **`ThemePreference`**
  (Core/Appearance, DI singleton): `Theme`, `Set`, `Changed` (only on a real change); a value that is not an
  `AppTheme` becomes `System`.
- **`ThemeApplier`** (UI/Theming): `VariantFor(theme, osReportsPreference)`: Light → `Light`, Dark → `Dark`,
  System → `Default`, or `Dark` where the OS has no answer (`StartupTheme.Decide`, decision 18, unchanged).
  It applies once when created and again on every `Changed`. `App` creates it in `OnFrameworkInitializationCompleted`
  right after `LoadAndApplyStartupState` and before the window is made, setting `Application.RequestedThemeVariant`;
  it is disposed on exit. The old startup-only check in `App.Initialize` is gone (the applier covers it).
- **Menu:** View ▸ T**h**eme (`ThemeMenu`, after Image Scaling): Follow **S**ystem, **L**ight, **D**ark, radio items
  bound to `IsThemeSystem` / `IsThemeLight` / `IsThemeDark` and `SetThemeCommand` on `MainWindowViewModel`
  (new last constructor parameter `ThemePreference`).
- **Settings:** `AppSettings.Theme` (`"theme": "Dark"` etc., by name, always written). `SettingsCoordinator`
  takes the preference (before `TimeProvider`), sets it in phase 1, captures it, and saves on `Changed`.
- The hard-coded colours left in the views (the close button's red hover, the dark overlays on images) are the
  same in both themes on purpose; everything else uses theme resources and restyles at once.
- Tests: `ThemePreferenceTests` (2), `ThemeApplierTests` (all six choice × OS cases; applies on creation and on
  change until disposed), `ThemeMenuUiTests` (items, checks follow the choice, choosing restyles a window),
  `SettingsCoordinatorTests` (restored and saved; damaged value → System), `JsonSettingsStoreTests` (written by
  name; missing → System). Suite **879/879** on Windows and WSL; win-x64 AOT publish clean.
- Real AOT app on a **copy** of the user's settings with `"theme": "Light"` added: read at startup, written back
  unchanged on exit.
- Also repaired one old double-encoded `→` in PLAN.md (Future enhancements, keyboard navigation item).

## Small fix after Slice 22 — stop saving derived option values (DONE — approved 2026-12-26, commit `a90bcff`)

From the Future enhancements list; the user asked for it to be fixed so it isn't lingering. `[JsonIgnore]` on
`ChannelMapOptions.HasEffect`, `RotateOptions.HasEffect` / `SwapsDimensions` and `WarpOptions.HasEffect`, as
`FlipOptions.HasEffect` already had. They were computed and never read back, so the only effect was clutter in
`settings.json` and preset files that looked editable.
- **Presets checked first:** the edited mark compares each step's options as raw JSON, so a preset file still
  holding `"hasEffect": true` could have looked edited forever. It does not: `Load` compares with the steps as
  captured, and `Restore` puts the preset file through each processor first (`PipelineSteps.Normalize`), which
  drops the old values. A step whose type is not registered keeps its raw JSON, as designed.
- Tests: `PipelineStepsTests.DerivedOptionValues_AreNotSaved_AndOnesInAnOlderFile_AreDropped` (fails without the
  fix), `PipelinePresetsTests.APresetWrittenWithDerivedValues_IsNotAnEdit_OnLoadOrAfterARestart`. Suite
  **881/881** on Windows; win-x64 AOT publish clean.
- Real AOT app on a **copy** of the user's settings: its 2 `hasEffect` entries were gone after one run. The
  real file and saved presets lose theirs the next time each is saved; nothing needs doing by hand.
- **User check (2026-12-26):** on first start after the fix, the current preset ("Channel Swap And Flip") showed
  as edited; saving it cleared it. Not reproduced: a throwaway test running the startup path (steps loaded with
  the old values, then `Restore`) over copies of both real preset files found no edit. The old preset file was
  overwritten by that save, so the cause can't be confirmed; most likely the steps really differed from it.
  The user then checked "Warp flyers", whose file still holds `hasEffect`: loaded, restarted, not edited.
  Approved.

## Small fix after Slice 22 — a gap at the thumbnail grid's edge (DONE — approved 2026-12-26, commit `1df9b5f`)

From the Future enhancements list ("Breathing room at the thumbnail grid's edge"). Thumbnails that scrolling cuts
off were sliced flush against the window edge and the splitter.
- **`ThumbnailGridView.axaml`:** a style gives the scroller's `ScrollContentPresenter` (`PART_ContentPresenter`)
  an 8 px margin, so the clipped, scrolling area ends 8 px inside the grid on every side. The rows control lost
  its own 8 px margin, so unscrolled the cells sit exactly where they did (first cell's outline at 14, 14).
  Fluent's scrollbars overlay the content, so they stay at the very edge, over the gap.
- **`ThumbnailGridViewModel.GridMargin` removed:** the gap is outside the scrolling content now, so
  `Scroller.Viewport` and the offset already leave it out; the per-row count, the visible range and the
  keep-the-first-item offset use the viewport directly.
- Checked in rendered frames (temporary Skia headless, reverted), both layouts, scrolled so a row/column is
  cut: it now ends 8 px short of the splitter and of the window edge.
- Tests: `LargeFolderGridTests.TheVisibleArea_Ends8pxInsideTheGrid_AndAtRestTheFirstCellIsWhereItWas` (both
  layouts); the other grid tests drop `GridMargin`, and `ReturningToTheGrid_ScrollsAFarImageIntoView` now measures
  from the visible area rather than the scroller's edge. Suite **883/883** on Windows and WSL; win-x64 AOT
  publish clean.
- Lesson: perl multi-line edits silently miss in CRLF files (`ThumbnailGridView.axaml`, `LargeFolderGridTests.cs`);
  check each scripted edit landed (here, a test count that didn't go up gave it away).

## Small fix after Slice 22 — fit a restored window to its screen (DONE — approved 2026-12-26, commit `977d3ad`)

From the Future enhancements list ("Clamp a restored window to the screen it lands on"). A window saved on a bigger
(or less scaled) display could reopen hanging off the bottom or right of a smaller one; only a minimum size and a
"some title bar on some screen" check were applied.
- **`WindowPlacementRules`** (Core): `ScreenUnderTitleBar(placement, screens)`, the screen holding the most of the
  title-bar strip (same thresholds as before; `IsReachable` is now `ScreenUnderTitleBar(...) is not null`), and
  `FitToScreen(placement, screen, minWidth, minHeight)`: shrink to the working area (DIPs = pixels ÷ scaling), never
  below the minimum, then move it wholly onto the screen; a window that still can't fit is aligned top-left so the
  title bar shows. The maximized flag is kept (restore-down bounds are fitted too). The app draws its own chrome
  (decision 20), so the saved size is the whole window: no frame allowance.
- **`WindowPlacementTracker.Apply`:** fits to the screen under the title bar before positioning. Off every screen,
  it still centres, now also fitted to the primary screen's working area.
- Behaviour change to note: a window the user deliberately left partly off-screen comes back wholly on it.
- Tests: `WindowPlacementRulesTests` (6: screen choice when straddling two monitors; fits as is; too big → shrunk
  and moved, maximized kept; hanging off the bottom-right → moved, size kept; 150% scaling; screen smaller than the
  minimum); `SettingsPersistenceUiTests.Tracker_ASavedSizeBiggerThanTheScreen_IsFittedToIt`. Suite **890/890** on
  Windows and WSL; win-x64 AOT publish clean.
- Real AOT app on a **copy** of the user's settings with `"window": {x 300, y 200, 6000 × 4000}`: opened and saved
  back as 0, 0, 3840 × 2112 (the monitor's working area).
- Also corrected the stale "To investigate once the Slice 18 series is finished … not yet looked into" note near
  the top: both items were settled (2026-12-13 investigation; Slice 19).

## Slice 23a — Grain processor (built and APPROVED 2026-12-27)

PLAN.md decision 35 and its Slice 23a section. The user picked all three noise kinds, noise before palette remap.
- **Core:** `GrainOptions`, `ProcessorTypeIds.Grain`. Grain is in the Add menu only: a grid test showed an eighth default
  step making the controls panel taller and pushing the second thumbnail row off screen.
- **Default pipeline as a list (user's design review, 2026-12-27):** `DefaultPipeline.TypeIds` (Core) says which types a
  fresh install starts with, and in what order; `PipelineSteps` takes it as a second argument, also uses it for version 1
  upgrades, and throws if it names an unregistered type. `IProcessorType.DefaultOrder` and `ProcessorOrder` are gone;
  the Add menu follows registration order. To add a processor type: id, options, processor, JSON context,
  `AddBuiltInProcessorTypes`, control provider, `AddBuiltInProcessorControls`; touch `DefaultPipeline` only if it belongs in the starting list.
- **Imaging:** `GrainProcessor`, and `SeededNoise`, the shared repeatable generator for 23b and 23c: random bits from
  (seed, file name, x, y), independent of order and thread. `GrainProcessorTests.ThePatternIsFixedForever` pins its output.
- **UI:** `GrainControlProvider`, `GrainSettingsViewModel`, `GrainSettingsView`.
- **Types and control providers registered in DI (user's design review, 2026-12-27):** the static `BuiltInProcessorTypes`
  and `BuiltInProcessorControls` lists are gone. The user's rule of thumb: only DI calls constructors, and lists and
  implementations are swapped through DI alone, barring a compelling exception. `AddFlyerFlipperImaging` calls
  `AddBuiltInProcessorTypes` (tests get the types through `TestSupport/RegisteredProcessorTypes`). Processors are still
  made by each type's factory, because each step's processor wraps that step's settings.
  `AddFlyerFlipperUi` calls `AddBuiltInProcessorControls`, which registers each provider; `AppHarness` uses the same
  method (the test project now references `Microsoft.Extensions.DependencyInjection`), and
  `ProcessorControlRegistrationTests` checks that every built-in type has a provider.
- About 0.3 s for a 12-megapixel image at one-pixel grain (0.4 s coloured, 0.1 s with larger grains).
- Tests: 30 new, 3 pairwise default-order tests removed (one test pins the whole list). win-x64 AOT publish clean. From Git Bash the publish needs
  `C:\Program Files (x86)\Microsoft Visual Studio\Installer` on `PATH` (for `vswhere.exe`), or the link step fails.

## Slice 23b — Glitch bands processor (built and APPROVED 2026-12-27)

PLAN.md decision 35 and its Slice 23b section (settings, and the user's decisions on wrapping, colour split and orientation).
- `GlitchBandsOptions` + `BandOrientation` (Core), `GlitchBandsProcessor` (Imaging), `GlitchBandsControlProvider`,
  `GlitchBandsSettingsViewModel`, `GlitchBandsSettingsView` (UI). Type id `flyerflipper.glitchbands`; Add menu only.
- Band edges are worked out as shares of the image, so a thumbnail shows the same strips as the full picture (until they
  are thinner than its pixels). Each band draws its size, whether it is glitched, and its shift from one `SeededNoise` value.
- An output pixel's colours can come from pixels of different alpha; it takes the largest of the three alphas, so
  premultiplied values stay valid and the coloured fringes show beside transparent areas.
- 12 megapixels: 40 ms with the defaults, 70 ms fully covered, 0.8 s for one-pixel vertical strips.
- **Check before handing over a slice:** build the whole solution in Debug as well. The tests don't reference
  `FlyerFlipper.App`, and a Release publish skips its `#if DEBUG` code (this broke the user's build during 23a).

## Control providers made by factories (user's design review, 2026-12-27; committed ee2c677)

- The nine `XControlProvider` classes are gone. `ProcessorControlProvider<TOptions>` is now concrete and takes a factory;
  `AddBuiltInProcessorControls` registers one per processor with `AddProcessorControl`, mirroring `AddProcessorType`.
- To add a processor type now: id, options, processor, JSON context, view model and view, and one line each in
  `AddBuiltInProcessorTypes` and `AddBuiltInProcessorControls`.
- User's rule: never pass `IServiceProvider` into a factory class (anti-pattern). Only DI registration methods may use it:
  if a control needs a service, the registration resolves it and passes the service itself.

## Slice 23c — Block displacement processor (built and APPROVED 2026-12-27)

PLAN.md's Slice 23c section has the settings and the user's decisions (copy, scatter, wrap).
- `BlockDisplacementOptions`, `BlockDisplacementProcessor`, `BlockDisplacementSettingsViewModel`,
  `BlockDisplacementSettingsView`. Type id `flyerflipper.blockdisplacement`; Add menu only.
- Each block depends only on the seed, the file name and its own number, so raising the coverage adds blocks and keeps the
  others. Positions and sizes are shares of the image, so thumbnails match the full picture.
- The amount of work stops growing at 2000% coverage, where practically nothing is left uncovered.
- `WrappedOffset` holds the wrap-around arithmetic shared with `GlitchBandsProcessor`.
- 12 megapixels: 22 ms with the defaults, 38 ms at 300%; one-pixel blocks take 0.4 s at 20% and 4.7 s at 300%.

## Slice 24a — Palette remap with a fixed palette (built 2026-12-27, APPROVED 2026-12-28)

PLAN.md decision 36 has the whole design (Slices 24a–24d) and its Slice 24a section the settings.
- **Core:** `RgbColor` (saved as `#RRGGBB`), `PaletteEntry` (its own `Keep` value; no target also means keep), `PaletteRemapOptions` (compares
  its list by value). `[JsonRequired]` needs a settable property: with get-only, the source-generated JSON throws.
- **Imaging:** `PaletteMap` works out each colour's change once per set of options, on a 65×65×65 grid, and blends between
  grid points per pixel. A colour is compared with the straight lines between listed colours (plus black and white, always),
  which is where shading and smoothed edges lie. Lines and moves are in sRGB; nearness is judged in `OkLab`. Doing the moves in
  OKLab too was tried first: brighter reds went muddy and near-blacks came out too light.
- **UI:** package `Avalonia.Controls.ColorPicker` (same version as Avalonia); its styles are included in `App.axaml` and
  `TestAppBuilder`. A picked colour applies after resting 200 ms, because a picker reports every step of a drag. The rows
  scroll after about four, so a long list doesn't push the images down.
- 12 megapixels: about 0.2 s; about 50 ms once per change of settings (0.4 s with 12 colours).
- **Keep remembers the new colour (user's check, 2026-12-28):** ticking **Keep** used to save the row without its new colour,
  so it was gone after selecting another step or restarting. `Keep` is now saved beside it. The map ignores unused colours.

## Saving edits that change no output (built and committed 2026-12-28)

- **Bug:** `PipelineSteps.Changed` (save, preset edited mark) came from the processor's `SettingsChanged`, which Warp, Grain,
  Glitch bands and Block displacement don't raise while they have no effect. Such an edit (a new seed at amount 0) was saved
  only along with the next other change, so it could be lost on exit. A test reproduced it first.
- **Fix:** `IProcessorSettings` has a `Changed` event, raised for every real change; `PipelineSteps.Changed` now comes from it.
  The processor's `SettingsChanged` only decides whether images are made again. A new processor may therefore skip
  `SettingsChanged` freely. Palette remap does again: a kept row's new colour doesn't refresh the images.

## Slice 24b — Matching colours in the original image (built and APPROVED 2026-12-28)

PLAN.md's Slice 24b section has the rules.
- **Core:** `IPixelMovingProcessor` (marker: the pipeline applies it to the original too) and `IOriginalImageProcessor`
  (`NeedsOriginal`). `ProcessedImage.Original` is only set for a processor that asks. `ImageProcessingPipeline.Process` keeps
  the original as the image's own buffer until a step changes colours, so nothing runs twice before that.
- **A new processor type that moves pixels must implement `IPixelMovingProcessor`;** `OriginalImageTests` lists every type
  on one side or the other, so forgetting fails a test. Where it moves pixels may not depend on their colours.
- **Imaging:** the `PaletteMap` grid's fourth value says how far a colour belongs to what is remapped; the processor takes
  the pixel back to the original that far, then moves it. Where nothing changed colours, both settings give equal bytes.
- **Known limits:** with a step that changes black or white above it (Invert), smoothed edges between a remapped colour and
  black or white can show a thin outline, because an edge pixel gets the original's shading.
- 12 megapixels: matching in the original costs up to about 40 ms more. Each pixel-moving step between a colour change and the
  remap runs twice (Warp: about 0.5 s more).
- The radio button rows wrap: in the 300 px side panel their second option was cut off (Brightness since 24a).
- `ImageStoreTests.SettingsChange_InSingleMode_…` failed once: a race in the test, which waited for "ready" thumbnails while
  old ones stay ready until replaced. It now waits for the new ones. `DecodeFailure_…` had a similar race (a neighbour still loading), also fixed.

## Slice 24c — Detecting colours, and adjusting them per image (APPROVED 2026-12-28)

PLAN.md's Slice 24c section has the rules the user agreed to.
- **Core:** `IPaletteDetector` (`Detect`, and `Match`, which pairs listed with detected colours), used by both the button and
  the per-image mode so that they agree. `ICurrentImagePalette` / `CurrentImagePalette` detects in the image being viewed,
  run through the steps above the remap when **Match colours in** is *Image so far*. `PaletteSource` on the options.
- **Imaging:** `PaletteDetector` averages the image down to 128 px, so thumbnails and full images agree (tested: within a
  level or two), then repeatedly takes the most prominent colour and sets aside all it accounts for.
  `PaletteMap.CreateFor` fills only the grid points one image needs, in pooled memory (no gen 2 collections).
- **DI (user's design review, 2026-12-28):** `AddProcessorType<TOptions, TProcessor>` and
  `AddProcessorControl<TOptions, TView, TViewModel>` make processors and view models with `ActivatorUtilities.CreateInstance`:
  the step's settings are passed in, everything else in the constructor comes from the container. A new dependency only needs
  a constructor parameter and its registration. `IServiceProvider` stays inside the registration methods (the user's rule).
  A missing registration shows when a step or panel is made; `ProcessorControlRegistrationTests` makes them all.
- Per-image mode costs roughly 15 ms more per thumbnail and 70 ms more for a 12-megapixel image than *Fixed*.
- **Older bug found while checking, fixed here:** in a folder with no more images than thumbnail workers, the grid could show
  "loading" forever. The grid reports its visible range while the store resets, which starts a thumbnail pass; the store then
  cancelled that pass and started another, which saw every image as already being made and quit. It now keeps the first pass
  (`ImageStore.OnCatalogImagesChanged`). Seen in the real app by starting it with a saved folder of four images.

## Slice 24d — Averaging the palette across all images (APPROVED 2026-12-28)

PLAN.md's Slice 24d section has the rules the user agreed to.
- **Core:** `PaletteSource.AverageOfImages`; `PaletteEntry.Range` (`PaletteRange`: darkest, lightest, and how far found colours
  strayed from the line through them, `spreadPercent`), saved with the step and ignored in the other modes.
  `IFolderPalette` / `FolderPalette` scans the catalog's images, up to four at once. `IImagePaletteReaders` holds what it shares
  with `CurrentImagePalette`: decoding small and running **copies** of the steps above, so edits during a scan can't mix in.
- **Imaging:** `PaletteAverager` groups the images' colours; `ColorKind` is the "same colour" rule it shares with
  `PaletteDetector`. `PaletteMap` gives a range two more anchors, whose new colours are the new colour made darker and lighter.
- A scan carries on while another step is selected. It stops, changing nothing, on Cancel, when the images, **Match colours in** or
  **Source palette** change, or when its step is removed.
- With up to ten images, a colour in just one of them still counts (1 in 10).
- **Older bug fixed here (since 24c for this panel):** a removed step's settings view model was never disposed and kept listening.
  `PipelineStepItem.Dispose` now does it, but only for a panel's **own** view model: Invert and Grayscale inherit the list's.
- Making the colour map takes about 0.2 s for three scanned colours and 0.6 s for six (*Fixed*: about 0.15 s), once per change of settings.
- The settings beside or below the step list now scroll (`SettingsScroller` in `PipelineListView`) when they don't fit: this
  panel became taller than the side panel, which cut off its last options.

## Bug fix — Windows snapping and FancyZones (built and APPROVED 2026-12-28)

Amends decision 20 on Windows only; Linux still uses `SystemDecorations="None"`.
- **Cause:** `SystemDecorations="None"` leaves the window without the caption and sizing-frame styles, which Windows needs before
  it offers snap layouts, and FancyZones before it handles a window.
- **Fix:** `UI/Chrome/NativeWindowFrame.cs`: on Windows the main window has full decorations with the client area extended over
  them (`NoChrome`), so the frame exists but the app's title bar is the only one seen. A `WM_NCHITTEST` hook leaves the whole
  window to the app's own title bar and resize grips. `MainWindow`'s root panel takes `OffScreenMargin` when maximized.
- **Don't** add the styles back with `Win32Properties.AddWindowStylesCallback` instead: Avalonia works out the window size from the
  styles, so the window would open larger than its saved size.
- Dragging a maximized window by its title bar now restores it under the pointer, on Windows only (`WindowChromeRules.CanDrag`).
  The OS move loop does the work, thanks to the native frame. On Linux it still does nothing (Slice 8's limitation).
- The dialogs are unchanged.
- Committed as `2fab16c` and `44d39af` (dragging a maximized window). The user checked both on Windows, and that Linux still works as before.
- `PaletteDetectUiTests.Detect_KeepsMatchingRows_…` failed now and then: it counted the rows' check boxes before they were laid
  out. The class's `ClickAsync` now runs the pending layout first.

## Slice 25 — Resize modes (APPROVED 2026-12-28)

PLAN.md decision 37 has the modes and limits; its Slice 25 section has the manual checks.
- `maxWidth` / `maxHeight` keep their names in saved settings, though they are the exact size in two of the modes. Settings
  without a `mode` mean *Fit, never enlarge*, as before.
- **Why `ProcessedImage.PreviewEdge` exists:** thumbnails run the steps on an image decoded at a reduced size. Without it, a
  5000 x 5000 stretch would make a 100 MB image for every thumbnail, and 50% would halve an already reduced image.
- **Known differences between thumbnail and result:** a percentage that makes an image smaller than a thumbnail doesn't show in
  its thumbnail, and thumbnails of heavily cropped or stretched images can look a little soft.
- Large results take memory: 20,000 x 20,000 is 1.6 GB per image, and Export All works on several at once.
- Suite at **1127/1127** on Windows and Linux (WSL); win-x64 AOT publish clean.

## Slice 26 — Shared commit behavior for number boxes (APPROVED 2026-12-28)

- `NumericInput.CommitOnEnterOrSpin` (`UI/Behaviors`) replaces the handler copied into six settings views. **Any new settings
  view with a `NumericUpDown` sets it in XAML** and keeps `UpdateSourceTrigger=LostFocus`; this replaces Slice 13's advice to
  copy the code-behind. `NumericInputTests.EveryNumberBoxInTheProcessorSettingsViews_UsesIt` fails if one is forgotten.
- `ThumbnailGridMouseTests.DoubleClick_OpensThumbnailInSingleView` failed once in a full run, then passed in every rerun. Not
  investigated further; probably timing, as a double-click depends on the real time between clicks.

## Slice 27 — The colour pickers' number boxes wait for a commit (APPROVED 2026-12-29)

- **Cause:** the picker changes `Color` on every keystroke, and typing is often slower than the 200 ms the view model waits for a
  colour to rest, so nearly every digit made all the images again.
- `ColorPickerInput.CommittedColor` (`UI/Behaviors`) is bound **instead of** `Color`; any new `ColorPicker` should do the same.
- It relies on Avalonia's template: a `DropDownButton` whose `Flyout` content holds the `NumericUpDown`s. Events from the open
  picker don't reach the `ColorPicker` itself, so the handlers sit on the flyout's content. `ColorPickerInputTests` use the real
  picker, so an Avalonia upgrade that changes this fails them.
- `PaletteRemapSettingsViewModel.Dispose` stops listening to its rows, so a picker closing late can't restart its timer.

## Slice 28 — One behavior for dragging windows (APPROVED 2026-12-29)

- `WindowDrag.IsDragArea` (`UI/Behaviors`) replaces four copies of drag-to-move (the Save preset dialog had one the plan didn't
  list) and `CaptionBar`'s double-click-to-maximize. **Any new window that draws its own
  title sets it on a full-width strip with a `Transparent` background** (without a background, only the text takes clicks).
- The headless platform doesn't move windows, so `WindowDragTests` covers double-clicking and where the drag areas are, but not the move itself: that needs a manual check on Windows and Linux.
- **Dialogs (user, 2026-12-29):** they should drag by the whole top strip, like a real window. Each now has a `TitleBar` border
  around its title; the tests check its corners and middle.

## Slice 29 — The Names box commits through a behavior (APPROVED 2026-12-29)

- `TextInput.CommitCommand` (`UI/Behaviors`) runs a command on Enter and on losing focus; for text boxes whose text should take
  effect only then. The command also runs when nothing was typed, so it must do nothing in that case, as `CommitOptionsCommand` does.
- It marks Enter as handled only when the command ran, as the `KeyBinding` it replaces did.

## Slice 30 — The resize grips' behavior (APPROVED 2026-12-29)

- `ResizeGrip.Edge` (`UI/Behaviors`) starts the resize and sets the cursor, so a grip names its edge once. It is nullable because
  `NorthWest` is the enum's zero value: with a plain `WindowEdge`, setting that one would not count as a change.
- `ResizeGripTests` finds the grip under the pointer at each edge and corner of the main window. The resize itself is the OS's
  and does nothing headlessly, so it needs a manual check.
- **Hiding the grips (user, 2026-12-29):** a `MultiBinding` on the window's `WindowState` and `CanResize` replaced the code-behind.
  Rule of thumb: a value that only depends on other values is a binding; attached behaviors are for events.

## Slice 31 — Closing the Export dialog from its view model (APPROVED 2026-12-29)

- `DialogClose.Dialog` (`UI/Behaviors`) joins a window to an `IClosableDialog`: `CloseRequested` closes the window, and `TryClose`
  is asked whenever it is about to close, whoever asked. `ExportViewModel.TryClose` stops a running export and refuses.
- The question and Save preset dialogs don't use it: they have no view model and close with an answer (`Close(result)`).

## Slice 32 — The image keys as a behavior (APPROVED 2026-12-29)

- `ImageKeys.ViewModel` (`UI/Behaviors`) holds what `MainWindow.OnPreviewKeyDown` did. It takes `MainWindowViewModel` itself rather
  than an interface: it is this app's own key map, with one user.
- `ImageKeysTests` covers which focused controls keep the keys (steps list, drop-down, text box, menu, and Enter on a button). They
  were written and passed before the move, and fail without those exclusions. A focused slider is excluded too, but not tested.
- **Bug fixed in this slice (found by the user):** with a drop-down's list open, the keys moved the grid, and Enter opened the image.
  The focus is then on a list item in a popup, which has the `ComboBox` as a logical parent but not a visual one. `IsInside` now looks
  up both trees. The bug predates the slice.
- **Left for Slice 33:** the *Formats* drop-down isn't a `ComboBox` (a toggle button with a popup of check boxes), so the grid still
  takes its keys, and its list has no Up/Down of its own. In single view, Escape with a drop-down's list open goes back to the grid
  and leaves the list open.
- **`DialogPositioner` stays as it is (user, 2026-12-29):** one shared class already, so a behavior would only move the calls.

## Slice 33 — Keys in the drop-downs, and keys by focus (APPROVED 2027-01-01)

- Part of it was committed early (`8269dc0`): `DropDownKeys` for *Formats*, whose open list the keyboard couldn't get into before.
  Opening leaves the focus on the button, so Space still closes the list; the first Down goes to the first format.
- **The image keys now go by the focus (user, 2027-01-01; decision 34d amended).** The window-wide handler had to know every control
  that wanted the keys, and kept missing some: open lists, *Formats*, menus, the title bar buttons. Now each view has its own keys
  and nothing else is affected, so **don't add exceptions to `ImageKeys`; look at what has the focus.**
- **Something must have the focus for this to work.** Before, nothing did after startup, in single view or back from it, so Shift+Tab did
  nothing and Alt+F didn't open the menu. `ViewFocus.When` gives the shown view the focus.
- **`MenuFocus.ReturnsOnClose`:** Avalonia leaves the focus on *File* when the menu bar closes, so the arrows opened it again. The focus
  now goes back to where it was.
- Both wait while a dialog is open (`WindowActivity`).
- **Dialogs take the focus as they open (found by the user, 2027-01-01).** Opened from the menu, *Export All Images* left the focus in the
  main window, so Tab moved it there and Escape did nothing; Slice 32 did this too. As the menu closes, Avalonia gives the focus back to the
  main window, and the dialog never took it. *Export* (folder box) and the question dialog (first button) now use `ViewFocus.When`;
  *Save preset* already focused its own box. Checked in the real app on Windows; `DialogFocusTests` covers all three.
- Consequence: in single view, Escape goes back to the grid only from the view, no longer from e.g. the folder box.
- `ImageKeysTests` tabs through every control in the window and checks that the image keys do nothing from any of them.
- **Tab order (user, 2027-01-01):** Tab goes from *Names* to the steps, their buttons and settings, and reaches *Presets* last, as it is
  secondary. `MainWindow.axaml` declares the steps before their heading line, in a grid that keeps them below it; no `TabIndex` values.
  `ControlsTabOrderTests` covers both layouts.

## Slice 34 — The thumbnail grid's behaviors (APPROVED 2027-01-01)

- `ThumbnailGridView`'s code-behind became `ImageClicks.Grid`, `WheelScroll.Sideways` and `ThumbnailScroll.Grid` (`UI/Behaviors`).
  `ImageClicks` and `ThumbnailScroll` take `ThumbnailGridViewModel` itself, as `ImageKeys` does; `WheelScroll` works on any scroll viewer.
- `ImageClicks` has one pair of handlers on the rows control, not some on each cell, so reused cells cost nothing extra.
- **The click-to-focus handler was dropped, not moved.** Avalonia focuses a focusable view on a left click by itself. The only difference:
  a right-click, which does nothing in the grid, no longer focuses it.
- `ThumbnailGridBehaviorTests` covers the wheel and clicks beside the thumbnails, which had no tests. Written and passed before the move.
- **Known gap, older than this slice:** a click in the 8 px border around the thumbnails doesn't focus the grid, as nothing there
  takes clicks. Left as it is unless the user wants it changed.
- **The click that closes an open list or menu now also goes to what was clicked (found by the user, 2027-01-01; older than this slice).**
  Avalonia uses that click up by default, so after opening *Formats* it took two clicks to select a thumbnail and use the arrows.
  `OverlayDismissEventPassThrough` is now on for *Formats*, *Add*, *Presets*, the combo boxes and the menu bar. *Formats* also sets
  `OverlayInputPassThroughElement` to its own button, as otherwise clicking that closed the list and opened it again. Not changed: the
  color picker's drop-down. `ClosingClickTests` covers it, and it was checked in the real app on Windows.

## Slice 35 — The title bar's buttons as a behavior (APPROVED 2027-01-01)

- `CaptionBar`'s code-behind became `WindowButton.Action` (`UI/Behaviors`), a binding for the title, and styles for the maximize button's
  icon and tooltip. The bar still finds its window by itself, so it can be put in any window.
- `WindowChromeRules.IsEnlarged` now holds "maximized or full-screen", which three places worked out for themselves.
- `WindowButtonTests` covers the tooltip, a window that can't be resized, and moving the bar to another window. Written and passed before the move.
- **Correction:** Slice 34 was called the last of the code-behind candidates, and it wasn't. Left after this one: `PipelineListView`
  (renaming in place, then dragging to reorder; one slice each) and perhaps `PresetsButton`, which builds a menu.

## Slice 36 — Renaming a step in place as behaviors (APPROVED 2027-01-01)

- `PipelineListView`'s renaming became `InPlaceEdit.CommitCommand` and `CancelCommand`, and `ListRows.DoubleClickCommand` and `KeepFocus`
  (`UI/Behaviors`). None of them knows about steps. The view's code-behind went from 312 lines to 199, all of it dragging.
- After Enter, Tab or Escape the box gives the focus to the nearest focusable control around it, which is its row. Before, the view looked up
  the selected row, which is the same one.
- A double-click on any button in a row is now left to that button, not only on a check box. The steps have no other buttons, so nothing changes there.
- `InPlaceEditTests` covers finishing with Tab and Escape, the list's keys while typing, and double-clicking in the box. Written and passed
  before the move. `ListRowsTests` covers the behaviors in a list that isn't the steps list.

## Slice 37 — Dragging steps to reorder them as a behavior (APPROVED 2027-01-01)

- `PipelineListView`'s dragging became `ListReorder.MoveCommand` and `DropMarker` (`UI/Behaviors`), so its code-behind has only the
  constructor. Each list's drag state is in a private `RowDrag`. The view model gets a `RowMove` through `DropRowCommand`.
- **Two bugs fixed, both older than this slice and found by the new tests:**
  - Losing the pointer during a drag left the line and the dimmed row. The handler never ran: it was added for bubbling, and Avalonia
    raises `PointerCaptureLost` only on the control that had the capture.
  - Delete during a drag removed the dragged step, and the drop then moved whichever step had taken its place. Now the drop is cancelled.
- `PipelineDragUiTests` also covers dropping at the bottom, the right button, dragging in the rename box, and both bugs.
  `ListReorderTests` covers a plain list with no line.

## Slice 38 — The Presets menu without code-behind (APPROVED 2027-01-02)

- `PresetsButton`'s code-behind (116 lines) is now only the constructor. `PresetsViewModel.MenuItems` holds `MenuEntry` records, and a
  `ControlTheme` in the XAML makes them menu items, as the *Add* menu does. Names from the user are `PlainText`, so an underscore
  is no access key and a preset called "-" is no line.
- `FlyoutOpening.Command` (`UI/Behaviors`) refills the menu as it opens. It is also filled at startup, as an empty menu doesn't open.
- **Bug fixed, older than this slice, found by the new tests and confirmed in the real app on Windows:** the menu stayed open after choosing a
  preset or Save "name". Loading or saving rebuilt the menu during the click, so the chosen item was no longer in it and couldn't close it.
- `PresetsUiTests` now reads the rows the open menu shows, and adds real clicks, the keyboard, the *Delete* submenu and screen reader names.
  All but closing after a choice passed before the move. The rows are in the same places as before, in the tests and in the real app.
