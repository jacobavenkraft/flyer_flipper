# Flyer Flipper — Cross-Platform Image Processing App (Plan)

## Context

Build a new standalone desktop application at `D:\001_source\flyer_flipper` for cross-platform (Windows + Linux) image processing. Written in C# on Avalonia, architected around SOLID principles, `Microsoft.Extensions.DependencyInjection`, and AOT-compatible from day one. The MVP focuses on: a two-mode main window (vertical/horizontal layout), a tabbed control section, a dual-mode viewport (thumbnail grid vs. Photos-style single view), and a DI-injected image-processing pipeline architected to be extensible and reorderable — even though MVP does not expose reordering UI.

The pre-existing repo `D:\001_source\AvaloniaControls` establishes the user's baseline stack (Avalonia 11.2.4, .NET 9, Fluent theme, Inter font, compiled bindings). This project started from that baseline, then moved to **.NET 10 + Avalonia 11.3.22** after Slice 2 (see decision 13).

---

## Decisions (resolved during planning)

| # | Decision |
|---|----------|
| 1 | **Source path input.** MVP UI: single folder path, non-recursive. Underlying `IImageSource` designed from day one to accept a full query record (`RootPath`, `Recursive`, `FormatWildcard`, `NameWildcard`) so future UI is pure UI work. |
| 2 | **Imaging library.** SkiaSharp — Avalonia's internal renderer, MIT-licensed, AOT-friendly, minimal incremental dependency. |
| 3 | **MVP processors.** Ship two real processors — **grayscale** and **resize/downscale** — to prove the DI + tab-control-provider seam end-to-end. |
| 4 | **Save/Export.** Not in MVP. Deferred to Future enhancements. |
| 5 | **Input formats.** JPG, PNG, BMP, WebP (all natively supported by SkiaSharp). |
| 6 | **MVVM helper.** `CommunityToolkit.Mvvm` — source-generator-based, fully AOT-friendly. |
| 7 | **Menu style.** Traditional menu bar (File / View / Help). Orientation toggle lives under **View**. |
| 8 | **Settings persistence.** `ISettingsStore` backed by JSON at `%APPDATA%/FlyerFlipper/settings.json` (Windows) and `~/.config/FlyerFlipper/settings.json` (Linux). Uses `System.Text.Json` source generators (AOT-safe). Persisted state: last folder, layout mode, active tab, viewport mode. |
| 9 | **Test framework.** xUnit for the test runner + **Moq** for mocking interfaces. |
| 10 | **Plugin ABI (future).** True COM via .NET 8+ `ComWrappers` (`[GeneratedComInterface]`, source-generated, AOT-safe). |
| 11 | **Plugin UI (future).** Native window handles — HWND (Windows), X11 Window (Linux), NSView (macOS). Host embeds via Avalonia `NativeControlHost`. |
| 12 | **Plugin packaging & loading (future).** Plugins are **native unmanaged DLLs** (C / C++ / Rust / any language that can produce a native library and a COM vtable). Each plugin DLL exports a well-known C entry point (e.g. `FlyerFlipperCreatePlugin`) that returns an `IUnknown*` to the plugin's root COM object. AOT host loads them **in-process** via `NativeLibrary.Load` + `NativeLibrary.GetExport`, and marshals COM calls via `ComWrappers`. No IPC, no child process, no `AssemblyLoadContext`. AOT-safe because only *native* code is loaded at runtime — the ban on runtime managed-IL loading doesn't apply. |
| 13 | **Runtime + UI framework versions (after Slice 2).** Target **.NET 10** (`net10.0`, SDK pinned via `global.json` to `10.0.100` + `latestFeature`); Microsoft.Extensions packages 10.0.12. Avalonia upgraded **11.2.4 → 11.3.22** because the .NET 10 SDK's transitive NuGet audit flagged `Tmds.DBus.Protocol` 0.20.0 (CVE-2026-39959, Linux D-Bus); 11.3.22 depends on the patched 0.21.3. Avalonia.Skia 11.3.22 still uses SkiaSharp 2.88.9, so the Imaging project's SkiaSharp pin is unchanged. |
| 14 | **Image data flow (decided before Slice 4).** A **hybrid image store**: one Core service loads (and, from Slice 4b, processes) images for both views. It retains **thumbnails for every image** and **full-size images only for a sliding window of the current image ± 1**, and that window is loaded **only in single-view mode**. Memory is bounded by design (N thumbnails + 3 full-size images) — no byte budget or LRU. Opening an image outside the window re-decodes it. Alternatives considered: separate per-view load paths (initially chosen, then replaced by this), and a byte-budget LRU store (deferred — see Future enhancements). Original Slice 4 split into **4a** (store refactor, no behavior change) and **4b** (pipeline pass-through inside the store). |
| 15 | **Slice 5 design (decided before Slice 5).** (a) The folder input stays **above** the processor tab strip. (b) Processor setting changes apply **on commit** — checkboxes instantly; number fields on Enter, leaving the field, or spinner arrows. (c) `IProcessorControlProvider` lives in **`FlyerFlipper.UI`** and returns a typed Avalonia `Control` (resolves the plan's conflict between "returns an Avalonia control" and "Core stays Avalonia-free"); processor *settings* are plain Core types shared by the processor (Imaging) and its tab (UI). (d) A **viewport display scaling mode** — fit to window, fit without enlarging, stretch to fill, actual size — selected under **View → Image Scaling**; display only, pixels unchanged; applies to single view (thumbnails always fit their cells). (e) The **Resize processor** fits images inside its max width × height, keeping aspect ratio and **never enlarging**. (f) Decoded originals are **not** kept for the full-size window yet: setting changes re-decode (cheap for ~1080 px flyers); see Future enhancements. |
| 16 | **Slice 6 settings design (decided before Slice 6).** (a) **Processor settings are persisted generically:** `ISettingsStore`/`AppSettings` know nothing about specific processors. Each configurable processor exposes a stable settings id, returns its current settings as a JSON snippet, and accepts a JSON snippet to restore; the settings file stores those snippets keyed by id and hands them back to the matching processors on load (entries for processors not currently registered are preserved). (b) Also persisted: **window size, position, and maximized state** (restored only if the window would be reachable on a current screen; otherwise centered), and the **image scaling mode**. (c) Saves happen **shortly after each change** (debounced) plus a final flush on exit. (d) The viewed image is stored by **file name**; if that file is gone, the first image is selected. (e) If the last folder no longer exists, its path is shown with the usual "folder not found" error and an empty grid; the saved folder is kept. (f) An unreadable or corrupt settings file → start with defaults and rename it to `settings.json.bad`. (g) The active processor tab is stored by **tab name**, not position. |
| 17 | **Slice 7 Linux environment (decided 2026-09-18).** Cross-platform verification runs in **WSL2**, not a VM. The box had no Linux environment of any kind at that point (WSL not installed; the WSL and VirtualMachinePlatform optional features present but disabled; Hyper-V enabled; no Docker/VirtualBox/VMware), so the user installed WSL2 fresh. Consequence for the plan: because Native AOT invokes the platform linker and **cannot cross-compile**, the `linux-x64` AOT publish and the Linux smoke test both run *inside* WSL — Windows can only produce the `win-x64` artifact. A Hyper-V VM stays the fallback if WSL2 proves unworkable (e.g. Wayland/WSLg interfering with window-placement restore). |
| 18 | **Theme (decided 2026-09-20).** Follow the OS where it reports a light/dark preference; fall back to **Dark** where it does not. `App.axaml` keeps `RequestedThemeVariant="Default"`, and `StartupTheme` overrides it to Dark only when nothing can be asked. Windows and macOS always answer; on Linux the answer comes from the XDG desktop portal, and where no portal is installed — as under WSLg — Avalonia would silently fall back to *light*, which is why the app was dark on Windows and light on Linux. Portal presence is detected by looking for its D-Bus service file in the XDG data directories, so startup stays synchronous and AOT-friendly. Rejected: forcing Dark everywhere (ignores the Windows OS setting) and a persisted View-menu toggle (real scope beyond MVP; recorded under Future enhancements). *Amended 2026-12-26 (Slice 22): View ▸ Theme now offers Follow System (this behaviour, the default), Light or Dark, saved in `settings.json`.* |
| 19 | **Window placement restore across window managers (decided 2026-09-20).** Restoring the saved position is completed *after* the window is mapped, not only before it is shown, and the tracker re-asks until the window reports the target back (max 5 attempts, 400 ms apart). Forced by two X11/WSLg behaviours that Windows does not exhibit: a position set before the window is mapped is silently discarded, and `Window.Position` is then reported in a different origin than the setter uses (32 px short on both axes). Left alone deliberately: `IsReachable` still centres a genuinely off-screen window, since with the drift fixed that path only triggers for its intended case (a disconnected monitor). |
| 20 | **Custom window chrome (decided 2026-09-20; Slice 8, not yet started).** The app draws its **own** title bar with `SystemDecorations="None"`: icon, window title, and minimize / maximize-restore / close buttons, themed with the rest of the app so Windows and Linux look identical. Prompted by the Linux smoke test — WSLg's compositor draws server-side decorations from its own theme, so the frame stayed light while the app was dark. The **menu bar keeps its own row** below the title bar; merging the menu into the title bar was offered and **not** chosen. Consequence: the app takes over what the OS provided free — drag-to-move, edge and corner resize, double-click-to-maximize, and snap — via `BeginMoveDrag` / `BeginResizeDrag`. Rejected: `ExtendClientAreaToDecorationsHint` (less work, but the caption buttons still look native to each platform, so it would not deliver the identical look asked for). **Amended 2026-12-28, Windows only:** the main window keeps a native frame hidden behind its content (`NativeWindowFrame`), because Windows snapping and FancyZones ignore windows without one; the look is unchanged. |
| 21 | **Flip and rotate processors (decided 2026-09-20; Slice 9).** Two further built-in processors, added after MVP. **Flip** mirrors left↔right and/or top↕bottom (independent checkboxes; both together equal a 180° turn). **Rotate** turns clockwise by a quarter-turn multiple — 90/180/270 only, no arbitrary angles. They are **separate processors with separate tabs**, as asked, not one combined "orientation" processor. Built as in-process `IImageProcessor`s like grayscale and resize; the native plugin architecture (decisions 10–12) remains a future enhancement. **Default pipeline order: grayscale (100) → flip (120) → rotate (150) → resize (200)** — a default, explicitly **not** a fixed property of the pipeline. Geometry before resize means the resize box applies to the final orientation rather than being undone by a later quarter turn swapping the sides; flip before rotate because the two do not commute and a default must pick one. Reordering is legitimate and produces real, sometimes wanted, visual differences — resizing first then rotating is a valid thing to want. User-controlled reordering is already a planned enhancement, so **no UI text presents this sequence as permanent** (decided with the user 2026-09-20). UI labels say "mirror left ↔ right" / "top ↕ bottom" rather than "flip horizontal", which is read both ways. |
| 22 | **Channel map processor (decided 2026-09-20; Slice 10).** A third post-MVP processor: each output colour channel reads its value from any source channel. Modelled as **destination ← source, one source per destination** rather than the user's source → destination(s) phrasing — the two have identical expressive power (sending blue everywhere is just naming blue for each output), but one-source-per-destination makes a destination with two sources unrepresentable. **No combination is rejected**: collapsing every channel onto one is legitimate and the result is meant to look like that. Alpha is not remappable. Implemented by **moving bytes, not via an `SKColorFilter` matrix** — Skia applies colour matrices to *unpremultiplied* colours, so a matrix would divide by alpha and multiply back, rounding every partially transparent pixel and destroying colour where alpha is 0; moving whole channels within a premultiplied pixel needs no arithmetic and stays exact. **Default order 50, before grayscale**, so the two compose: rearranging channels changes the resulting luma, whereas after grayscale every channel is equal and a remap would do nothing. As with decision 21, that is a default only. |
| 23 | **Invert processor (decided 2026-09-20; Slice 11).** A fourth post-MVP processor: replace every colour with its opposite. Single on/off setting, no per-channel options. **Default order 75 — after the channel map, before grayscale**, as the user specified: it inverts the channels the user chose, and grayscale then weighs the inverted result. Like the channel map it works **on the bytes**, and the arithmetic is <c>alpha − value</c>, **not** <c>255 − value</c>: the buffers are premultiplied, so a stored channel is <c>colour × alpha</c> and inverting the colour gives <c>(1 − colour) × alpha</c> = <c>alpha − stored</c>. The naive form is correct only for fully opaque pixels and otherwise yields a colour larger than its own alpha — an invalid premultiplied pixel that renders as a bright halo. Alpha itself is untouched. |
| 24 | **Folder browse button (decided 2026-09-20; Slice 12).** A "…" button beside the folder box opens the platform's own folder picker, via Avalonia's `StorageProvider.OpenFolderPickerAsync`. **No custom browser and no platform branching were needed** — probes confirmed `CanPickFolder` is true everywhere that matters: Windows resolves `Win32StorageProvider` (the native dialog), a real Linux desktop uses the XDG portal, and even WSLg — which has no portal — gets Avalonia's `FallbackStorageProvider`. The view model depends on an `IFolderPicker` interface so it stays testable without a window; the implementation finds the window at call time, as `AvaloniaApplicationShutdown` does. Picking a folder sets the path **and loads it**; cancelling changes nothing, in particular it does not clear a path already typed. |
| 25 | **Warp processor (decided 2026-09-21; Slice 13).** A swirl: a circular region is twisted around a point, as if drawn down a drain. Four settings — horizontal offset, vertical offset, **radius**, intensity. Implemented as a **reverse map** (for each destination pixel, rotate its offset and read the source), since pushing pixels forwards leaves gaps where the spiral stretches them apart, with **bilinear** sampling — correct on premultiplied buffers, which is what makes it safe here. The twist is strongest at the centre and falls linearly to nothing at the radius, so there is no hard seam. Intensity is **whole degrees**, ±1080, negative twisting the other way; whole degrees because a swirl gains nothing from finer steps and an integer cannot be NaN. Default order **170**, after the other geometry and before resize. |
| 26 | **Warp settings are percentages, not pixels (decided 2026-09-21, revising decision 25).** Offsets and radius are **percentages of the source image**, not pixel counts, because this is a batch processor over folders that hold different-sized images and the same settings should mean the same thing to all of them — a pixel radius that covers a small flyer barely dents a large one. Each percentage is of a **half-extent, so 100% reaches the edge**: `Right+ = 100` puts the centre at the right-hand edge, `Up+ = 100` at the top edge, `Radius = 100` is the largest circle that fits. Offsets keep the **mathematical** convention the user gave — positive vertical is *upwards*, the opposite of pixel row order, so the processor negates it. Percentages are decimals, since 1% of a large image is a coarse step for placing a drain. Originally shipped as pixels with a derived radius (decision 25); the user's testing found the reach could not be changed, which is what prompted both the radius control and the switch to percentages. |
| 27 | **Processor settings are not capped for taste (decided 2026-09-21).** The point of these processors is **fun, playful effects**, not tasteful ones. A setting is rejected only when it is *incoherent* — not a number at all (NaN, infinity), outside the range its type can hold, or geometrically meaningless (a radius of zero or less). Nothing is limited because the result would look strange, be unrecognisable, or dissolve into noise: those are legitimate results someone may be after. Stated by the user twice — "we are not trying to baby the user" over the channel map, and again over the warp intensity cap, which was removed along with the offset and radius caps for the same reason. Where a UI spinner needs a span, that span is an affordance for the arrow buttons, **not** a validation rule, and is named so in the code. |
| 28 | **Saving processed images (decided 2026-11-28; Slices 14a and 14b).** Revises decision 4 now that the MVP has shipped. (a) **Two slices:** 14a *Save current* (the image shown in single view), then 14b *Export all* (every image in the loaded folder). 14a builds the encoder and file writer that 14b reuses. (b) **Pixels come from a fresh full-resolution load run through the current pipeline**, off the UI thread, and never from the on-screen bitmap, which may be a stale result kept visible during a refresh. (c) **Formats: JPG, PNG, BMP and WebP**, the same set we read. The default is the **source's own format, which the user can override.** SkiaSharp only writes PNG, JPEG and WebP, so **BMP uses our own small encoder**: 24-bit when every pixel is opaque, 32-bit with an alpha mask (`BITMAPV4HEADER`) otherwise. JPEG has no alpha channel, so transparent areas come out black. JPEG and WebP quality defaults to **90**. In 14a it is fixed; 14b adds a quality setting that both use. (d) **No metadata is copied.** EXIF orientation is already applied to the pixels on load, so the saved file is upright without an orientation tag. (e) **Each write goes to a temporary file in the destination folder, which then replaces the target**, so a failed or cancelled save never leaves a truncated file. (f) **Save current:** File → *Save Image As…* (Ctrl+S), available in single view only. **Amended 2026-11-29 at the user's request:** available in the grid too, saving the selected (highlighted) thumbnail — the same current image single view opens; it is disabled only when no image is loaded. It uses the platform save dialog, with that dialog's own overwrite prompt switched off (see the second amendment below). The suggested name is the source's name in its own format. The dialog starts in the folder last saved to in this session, else the source folder. **Amended 2026-11-29 (user's choice):** the last Save As folder is **remembered across restarts** (`export.saveFolder` in `settings.json`); before the first save it starts in the Export All folder, else the source folder; a remembered folder that no longer exists is skipped. The format comes from the chosen file's extension; an unrecognized extension is reported and nothing is written. **Amended 2026-11-28 after the user's WSLg test:** Avalonia's managed dialog does not rewrite the extension when the file type changes, so the app reconciles the name with the selected type after the dialog closes (`SaveFileNameRules`; `SaveFilePickerWithResultAsync` reports the selected type). If the name still has the *suggested* extension but another type is selected, the type wins and the extension is replaced. An extension the user typed wins over the type, as on Windows. A missing extension takes the selected type's. **Second amendment, same day, after a second WSLg test:** the dialog's own overwrite prompt is **switched off** (`ShowOverwritePrompt = false`). It asked about the name the dialog returned, not the name the app writes. That meant a warning about `name.jpg` when `name.png` was written, and two prompts when both existed. Instead **the app always asks itself, about the final name**, through a reusable choice dialog (*Replace* or *No*), and only when that file exists. **"No" reopens the save dialog** on the final name, folder and type, as the native prompt returns to its dialog. Cancelling the save dialog is the only way to abandon the save. The cost: Windows shows our prompt instead of its own. A Linux desktop portal may still ask on its own (the portal spec cannot turn that off), so a double prompt remains possible there when the app renames. Slice 14b reuses the choice dialog. (g) **Export all:** the user picks an output folder with the folder picker, and files keep their original names, with the extension changed if the format is overridden. The **source folder is refused**, so originals can never be overwritten. When some outputs already exist, the user is **asked once**: *Overwrite all / Skip existing / Cancel*. Export shows progress and can be cancelled. A file that fails does not stop the batch, and a summary is shown at the end. **Details settled while building 14b (2026-11-28, Claude's defaults; the user may revise them):** (1) **A modal dialog** (File → *Export All Images…*, Ctrl+Shift+E, enabled whenever images are loaded, grid or single view) holds the folder (text box + browse), format (*Same as source* / JPEG / PNG / BMP / WebP) and quality, then shows progress with Cancel, then the summary. Being modal keeps the processor settings fixed for the whole run. (2) **Format, quality and the last output folder persist** in `settings.json` (`export`). Save As uses the same format (as the dialog's default type) and quality. (3) **Subfolders are kept** when the folder was loaded with subfolders, so same-named images in different folders stay apart. A folder **inside** the image folder is refused too in that case. (4) **Clashes are not renamed.** If two images would get the same output name (`a.jpg` and `a.png` exported as PNG), the second is listed as a failure. So is any output that would land on an original. (5) ~~The output folder must exist.~~ **Amended 2026-11-29 (user):** the folder can be typed, so a **missing folder is offered for creation**: *Create folder? The folder "X" does not exist. Do you want to create it before exporting?* *Yes* creates it (and any missing parents) and exports; *No* returns to the options, creating nothing. A relative path, or a path naming a file, is refused. (6) Images are written **one at a time**. Cancel stops after the image in progress, which is left unwritten (decision 28e). Closing the window while exporting cancels first. (7) The existing-files prompt is the reusable choice dialog, owned by the Export dialog. *Cancel* there returns to the options, writing nothing. |
| 29 | **Source-selection options (decided 2026-11-29; Slice 15).** Delivers the rest of the "Rich source-selection UI" enhancement. (a) **Layout:** a second row under the folder path, always shown (user's choice): an *Include subfolders* checkbox, a *Formats* drop-down, and a *Names* wildcard box. The row wraps in the narrow horizontal-layout panel. (b) **Formats drop-down (user's design):** a custom-styled combo box. Closed, its text shows the checked formats comma-separated (`JPG, PNG, BMP, WebP` when all are checked). Open, it shows a checked list of the four formats the app reads (JPG covers `.jpg` and `.jpeg`). **Any combination is allowed, including none** (user's choice): with none checked the text reads *None*, and loading finds no images and says so in the status line. The checked formats are turned into the query's format wildcard, and **a blank format wildcard now selects nothing** (it used to mean "everything"), so "none" still loads the folder (it must exist) and yields an empty set. (c) **Names:** a free-text wildcard, `;`/`,`-separated, case-insensitive, as `ImageSourceQuery` already accepts. Blank means `*`. (d) **Changes apply immediately** (user's choice), re-loading the folder that is loaded: the checkbox on toggle, the formats when the drop-down closes with a different selection, the names box on Enter or losing focus (decision 15b's commit rule). With no folder loaded, nothing reloads; the options apply to the next load. A reload re-uses the loaded folder, not whatever has since been typed in the path box. (e) **A reload keeps the current image** when it is still in the new set (matched by full path), and stays in single view; otherwise it goes to the first image as before. Loading the same folder again behaves the same way. (f) **With subfolders included, images are labelled by their path relative to the image folder** (e.g. `2024\flyer.jpg`) in the grid and single view, so same-named files in different subfolders can be told apart. (g) **Persistence:** the options are one global setting, saved as `AppSettings.Source` and restored at startup (not per folder). The viewed image is now remembered by its **relative path** (`ViewedImagePath`), because file names stop being unique once subfolders are included; a file from before Slice 15 falls back to its `ViewedImageFileName`. (h) **Settings hardening, folded in:** the source-generated serializer leaves an `init` property at `default(T)` when its key is missing (found in 14b), so a hand-edited `settings.json` without `processors` would crash the app. New settings records are positional, as `ExportSettings` is, and the store repairs a loaded `AppSettings` (missing `processors` → empty, missing `version` → current). |
| 30 | **Large-folder thumbnail performance (decided 2026-12-06; Slice 16).** Delivers the deferred "Large-folder thumbnail performance" enhancement and amends decision 14's "thumbnails for every image, always retained". (a) **A virtualized grid:** the thumbnails are grouped into rows (columns in horizontal layout) sized to the viewport, inside Avalonia's `VirtualizingStackPanel`, so only on-screen rows have controls. The cells keep their fixed size, so rows are rebuilt only when the number per row changes, and the first visible image stays in view when they are. The look and the mouse behaviour are unchanged. (b) **Visible first, then fill (user's choice):** the grid reports its visible range to the store. Thumbnails are made in order: visible, then one screen ahead and behind, then nearest-first outwards in the background **until the memory cap**. Before the grid reports a range (e.g. starting in single view), the current image is the centre. Full-size window loads still go first. (c) **A memory cap with eviction (user's choice):** thumbnails are kept up to **256 MB** (`ImageStoreOptions.ThumbnailCacheBytes`, about 1,300 flyer thumbnails). Background filling stops when the next one would not fit. When on-screen or nearby work goes past the cap, the thumbnails **farthest from the visible range** are dropped (never on-screen or nearby ones) and are made again if scrolled back to. Small folders therefore behave as before, with every thumbnail ready. (d) **Reduced-size decoding for thumbnails (user's choice):** the loader decodes at the smallest scale the codec supports (JPEG 1/2, 1/4, 1/8; WebP any) whose long edge is still **at least the thumbnail edge (256 px)**, then runs the pipeline on that. Our processors are size-independent (Warp works in percentages, Resize only fits within a box), so the thumbnail looks the same. Single view, Save As and Export still decode at full resolution. (e) **Processor changes (user's choice):** old thumbnails stay on screen until replaced, as before. Visible ones are remade first, then nearby ones, then every other thumbnail still held, nearest first. Nothing past the cap is added. (f) **Found while measuring, fixed in the slice:** every cell had an indeterminate progress bar that was hidden but never switched off, and its animation kept running, costing about 1.4 cores on an idle 2,500-image grid before the slice. Loading progress bars are now indeterminate only while shown (grid cells, single view, the save status). Also, `SourceSettings.SelectedFormats` (derived) is no longer written to `settings.json`. (g) **Pixel memory outside the garbage-collected heap (follow-up, 2026-12-06, after the user saw constant collections while loading):** every pixel array is large-object-heap sized, and filling that heap starts a full (gen 2) collection; loading 2,500 images set off 108 of them in 3 seconds. A store job (full-size load or thumbnail) runs inside a `PixelMemory` scope: the decode writes straight into the buffer, and every buffer allocated in the job (decode, processors, thumbnail) is native memory, freed when the job ends, after its result is copied into a display image. Outside a scope buffers stay managed arrays (Save As and Export got their own scope in (j)). Display-image factories and processors must not keep a buffer past the call. (h) **Grid cells have no background of their own** (user, 2026-12-06): the darker cell boxes made the grid look as if it had a margin on three sides, with cells sliced at the fourth edge. (i) **Cells are reused while scrolling (follow-up, 2026-12-06, after the user saw collection spikes while scrolling):** the virtualizing panel reuses row containers, but a per-row `ItemsControl` built new cells for each row that scrolled in, about one collection a second (mostly gen 1, up to 18 ms). Each row container is now a `ThumbnailRowPanel` (`ThumbnailRowsControl` creates them) that keeps its cells and only gives them new items. A cell's loading progress bar (`LoadingIndicator`) exists only while its thumbnail loads, so loaded cells carry no progress-bar controls. (j) **Exporting uses pixel scopes too (follow-up, 2026-12-06, after the user saw collection churn while exporting):** `ProcessedImageWriter` decoded, processed and encoded each image outside any scope, so its full-size buffers were managed arrays on the large object heap, about one gen 2 collection per exported image. It now runs each image in a `PixelMemory` scope, freed once the file is written. This covers Export All and single-image Save, which share the writer. |
| 31 | **Resizable controls panel (decided 2026-12-06; Slice 17).** A splitter between the controls (folder input and processor tabs) and the images. (a) **Along the layout:** in the vertical layout it is a horizontal bar dragged up and down; in the horizontal layout a vertical bar dragged left and right. (b) **Minimum = today's size:** the controls never go below their natural height (vertical layout, worked out at the current width, so they still grow when content does, e.g. a taller tab) or 300 px (horizontal layout, kept fixed so long folder paths don't widen it). (c) **Only sideways stretch:** a wider panel stretches inputs that already fill their row (the folder box; wrapped option rows reflow); a taller one adds space below the tabs, never taller inputs. Fixed-width number boxes and drop-downs stay their size. (d) **The images keep 150 px** where there is room for both; the controls' minimum wins where there is not, as before. (e) **Kept per orientation for the session,** not saved to `settings.json`; dragging back to the minimum returns the panel to following its content. *Amended 2026-12-26 (Slice 21): both sizes are now saved in `settings.json` and restored at startup.* A custom `SplitLayout` control rather than `Grid` + `GridSplitter`, because `GridSplitter` honours only row and column minimums, and the vertical minimum is the content's own height. |
| 32 | **Fully customizable pipeline (decided 2026-12-06; Slices 18a–18f).** Delivers the "Fully customizable pipeline" enhancement. (a) **Model:** the pipeline is an ordered list of **steps**, each `{ step id (GUID), processor type id, enabled, optional label, options }`. A **processor type registry** knows, for each type id, its display name, its default options, and how to create a step's processor and its settings control. The pipeline is built from the list; list position replaces `IImageProcessor.Order`, and `ProcessorOrder` becomes the default list. The debug-only `DiagnosticLoggingProcessor` stays a fixed last stage outside the list. (b) **Thread safety:** the pipeline swaps in an immutable snapshot of its steps; each `Process` call reads one snapshot, so a list change mid-render is safe and Save/Export are unchanged. Any list change (add, remove, move, on/off, options) raises the existing `SettingsChanged`. (c) **On/off lives on the step:** a checkbox in the list. The `Enabled` setting is removed from every processor's options and settings view; an old file's `Enabled` becomes the step's on/off. (d) **Settings beside the list:** a `ListBox` of steps sits where the processor tabs are now; selecting a step shows its settings next to the list in the vertical layout and below it in the horizontal (300 px) layout. Chosen over expanders in the list items, which would make the panel taller in the vertical layout (its natural height is its minimum, decision 31b) and put inputs inside list items. (e) **Reorder** with up/down buttons and Ctrl+Up/Down first; drag-and-drop is a separate, optional slice. (f) **Add / remove / duplicate:** an Add menu of processor types; new steps are labelled with the type's name, numbered when repeated ("Warp 2"); labels can be renamed. (g) **Selection restore by step id,** replacing the active tab's header text. (h) **Defaults and migration:** `AppSettings.Version` goes to 2. A version 1 file becomes one step per processor in today's default order, keeping each one's options and `Enabled`. A fresh install starts with the same seven steps, all off. (i) **Named presets:** one `.json` file per preset in a `presets` folder beside `settings.json`; save as, load (replaces the current pipeline), delete. Details settled in Slice 18e. |
| 33 | **Parallel Export All (decided 2026-12-13; Slice 19).** Export All wrote one image at a time (Slice 14b), leaving most cores idle. (a) **Several images at once:** by default one fewer than the processor count, at least 1 and at most 8; each image in progress holds a full-size decoded copy, so this also bounds memory. Settable only by editing `settings.json` (`"export": { "maxParallelImages": N }`, used when above zero, capped at 64), which the app always writes with the value in effect, like the thumbnail cap. (b) **Progress** keeps its form, "Exporting *n* of *total*: *name*", the name being the image most recently started. (c) Background **thumbnail filling keeps running** during an export. (d) **Cancel** starts nothing new and abandons every image in progress, left unwritten. Failures are listed in the folder's order, not finishing order. Destination clashes need nothing new: the planner already refuses two images writing the same file. |
| 34 | **Keyboard navigation in the thumbnail grid (decided 2026-12-26; Slice 20).** (a) **Arrows** move the selection the way they point on screen in both layouts: in the vertical layout Left/Right step along a row and Up/Down go to the row above or below; in the horizontal one Up/Down step along a column and Left/Right go to the neighbouring column. Moving on from a column the short last row does not reach lands on the last image; at either end the selection stays put. (b) **Page Up/Down** move the selection by a screenful of rows (like File Explorer), stopping at the first or last image, and the grid scrolls to keep it in view. (c) **Home/End** go to the first and last image; **Enter** opens the selected image in single view. (d) *Amended 2027-01-01 (user):* the keys work **only while the grid has the focus**, and single view's (Left, Right, Escape) only while single view has it. Each view takes the focus when it is shown, and when clicked. (Before, the keys worked wherever the focus was, except in a list of controls that use them.) (e) *Amended after the user's check:* **hover is a faint background tint** (the steps list's, `SystemControlHighlightListLowBrush`) **with no outline**, so only the selected image has an outline; the grey hover outline read as a second, "ghost" selection once the keys moved the selection away from the clicked image. |
| 35 | **Noise processors (decided 2026-12-27; Slices 23a–23c).** Delivers the "Random noise / glitch processor" enhancement. (a) **Three processor types, one slice each (user's choice: all three kinds):** 23a **Grain** (random variation per pixel), 23b **Glitch bands** (horizontal strips shifted sideways, with red, green and blue pulled apart), 23c **Block displacement** (random rectangular chunks moved elsewhere). Separate types, so they can be stacked and reordered. (b) **New types are in the Add menu only.** The default pipeline (fresh install, or a version 1 settings file) stays the original seven: in the vertical layout the controls panel is as tall as the step list (decision 31b), so every extra default step takes room from the images. Which types, and in what order, is one explicit list of type ids (`DefaultPipeline.TypeIds`) handed to `PipelineSteps`, not something a type says about itself (user, 2026-12-27: single responsibility; a plugin should not decide its place in our default either). It replaces `IProcessorType.DefaultOrder` and `ProcessorOrder`; the Add menu lists types in registration order. Amends decision 32h. (c) **Seeded, so repeatable:** preview, export and every re-render of an image must match (decision 28b renders afresh). The image's file name is mixed into the seed, so a folder's images don't all carry the same pattern; renaming a file therefore changes its pattern. (d) Sizes are percentages of the image (decision 26) and nothing is capped for taste (decision 27). |
| 36 | **Palette remap (decided 2026-12-27; Slices 24a–24d).** Delivers the "Palette remap" enhancement. (a) **A step holds a list of colour pairs**, source → new. Several sources may share a new colour, and a source may be left unchanged (to protect e.g. a white background). (b) **Source palette**, a setting on the step: *fixed*; *detected per image*, where each listed source colour is adjusted to the closest match in that image, so "red" is deep red in one flyer and light red in the next (pairing is by similarity, not by how common a colour is); or *averaged across all images*, where each source colour is a centre **plus a range**, so every red in the folder counts as "the red". (c) **The folder is scanned on request** (a **Scan images** button, on small versions of the loaded images) and the result is saved in the step, so preview and export match and presets carry it; adding a file never changes the other images' colours. *Matching* is a setting too, **Match colours in**: *original image* (default) decides which pixels belong to the theme from the unprocessed image, so earlier steps can't break the palette and a scan never goes stale because of them; those pixels get the new colour with the original's shading, and everything else keeps what earlier steps did (so colour changes above the remap don't show in the theme areas). *Image so far* matches the image as it reaches the step. For this the original is carried down the pipeline: steps that move pixels are applied to it, steps that only change colour are not; done only when a step needs it. **Steps may go in any order, never blocked;** the behaviour must just be explainable (user). (d) **Brightness**, a setting on the step: match the new colour, or keep the original lightness. (e) **Panel:** one row per pair (source swatch → new swatch, each opening a colour picker), add, remove, and **Detect from this image**. (f) **Tolerance:** colours too far from the list stay as they are (a green logo on a red, black and white flyer stays green), fading at the limit. All agreed by the user. |
| 37 | **Resize modes (decided 2026-12-28; Slice 25).** Delivers the "Configurable resize output modes" enhancement; amends decision 15e. (a) **In the existing Resize step (user's choice)**, not a second step type; steps can be repeated, each with its own mode. (b) **Five modes (user's choice):** *Fit, never enlarge* (the default, and what older settings and presets mean); *Fit, enlarge if needed*; *Stretch to exact size*; *Fill and crop* (exact size, undistorted, the overhang cropped equally from both sides); *Percentage* of each image's own size. (c) **Limits (mine):** 1–1000%, default 50%, and no side over 20,000 px (a percentage or a fit is held to that in proportion). (d) **Thumbnails (mine)** get the right proportions without being enlarged past thumbnail size, and a percentage doesn't change them. |


---

## Architecture

### Solution layout

```
flyer_flipper/
├── flyer_flipper.sln
├── src/
│   ├── FlyerFlipper.App/          Avalonia desktop entry point, DI composition root
│   ├── FlyerFlipper.UI/           Views, ViewModels, Avalonia controls
│   ├── FlyerFlipper.Core/         Domain abstractions, pipeline interfaces, DTOs
│   ├── FlyerFlipper.Imaging/      SkiaSharp-backed loader + processor implementations
│   └── FlyerFlipper.Infrastructure/  File I/O, settings persistence
└── tests/
    └── FlyerFlipper.Tests/        xUnit + Moq
```

**UI** depends on **Core**; **Imaging** and **Infrastructure** implement **Core** interfaces; **App** is the composition root wiring everything through `IServiceCollection`. This gives clean seams for AOT (no reflection-based resolution) and per-slice testability.

### Key abstractions (in `FlyerFlipper.Core`)

- `ImageSourceQuery` — record: `{ RootPath, Recursive, FormatWildcard, NameWildcard }`.
- `IImageSource` — takes `ImageSourceQuery`, enumerates matching image file references (`ImageReference`). MVP UI supplies only `RootPath` with defaults for the rest. Implemented by `FileSystemImageSource` in Infrastructure.
- `IImageCatalog` — *(added in Slice 2)* holds the current image set (`Query`, `Images`, `ImagesChanged`). Inputs (folder box, later restored settings) call `LoadAsync`; views (thumbnail grid, later single view) observe it. Keeps the input and viewport view models decoupled.
- `ImageBuffer` — *(added in Slice 2)* plain pixel buffer record: `ReadOnlyMemory<byte>` pixels, width, height, stride, `ImagePixelFormat` (MVP: `Bgra8888Premultiplied`). No Avalonia/SkiaSharp types. The pixel payload that `ProcessedImage` will carry in Slice 4.
- `IImageLoader` — reads a source reference into an in-memory `SourceImage` (`ImageReference` + `ImageBuffer`) using SkiaSharp codecs, with EXIF orientation applied. *(Slice 2 change: originally sketched as wrapping an `SKBitmap`, but that would put SkiaSharp into Core; the SkiaSharp ↔ `ImageBuffer` conversion lives only in `FlyerFlipper.Imaging`.)*
- `ProcessedImage` — plain record: pixel buffer (`ReadOnlyMemory<byte>`), width/height, stride, pixel format enum, metadata dictionary. No dependency on Avalonia or SkiaSharp — kept blittable / ABI-friendly in anticipation of the future native-COM plugin boundary. *(Slice 4b: `ImageBuffer Buffer` + `IReadOnlyDictionary<string, string> Metadata`; `FromSource` records `source.path` / `source.fileName` (`ImageMetadataKeys`).)*
- `IImageProcessor` — a single processing step. `ProcessedImage Process(ProcessedImage input, CancellationToken ct)`. Ordered by an `Order` property. In-process MVP processors implement this directly; future native plugins will be wrapped in a `ComWrappers`-backed adapter satisfying this same interface.
- `IImageProcessingPipeline` — receives injected `IEnumerable<IImageProcessor>`, executes them in `Order` sequence per image, returns final `ProcessedImage`. *(Slice 4b: `ImageProcessingPipeline` — stable sort (ties keep registration order), cancellation checked between steps, thread-safe; invoked only inside `ImageStore`, once per decode, so thumbnails and full-size images share processing.)*
- `IImageStore<TImage>` — *(added in Slice 4a)* the single source of display images; see decision 14.
- `IProcessorControlProvider` — each processor tab's UI is discovered via DI. Each processor registers a paired provider that yields the processor's control ViewModel + view type. The UI layer looks these up when building the tab strip.
- `IThumbnailService` — produces thumbnail `ImageBuffer`s (fit within a square, never upscaled) for the grid view. Input becomes the `ProcessedImage` buffer once the pipeline exists (Slice 4). The UI converts buffers to Avalonia bitmaps.
- `IViewportModeService` — publishes current viewport mode (grid vs single) and current image index. *(Slice 3: implemented by `ViewportModeService` over `IImageCatalog`; owns navigation — `ShowSingle(index)`, `ShowGrid`, `ToggleMode`, `MoveNext/Previous` (no wrap-around) — and resets to the first image when the catalog is replaced.)*
- `ILayoutModeService` — publishes vertical vs horizontal main-window layout state, toggled from the View menu.
- `ISettingsStore` — persists last folder, layout mode, active tab, viewport mode, viewed image index. *(Slice 6: `Load()`/`Save(AppSettings)`; `AppSettings` also holds scaling mode, window placement, and id-keyed processor JSON snippets. Implemented by `JsonSettingsStore` in Infrastructure. Processors take part via `IConfigurableImageProcessor.SettingsId` / `GetSettingsJson` / `TryApplySettingsJson`; the UI's `SettingsCoordinator` restores at startup and saves 500 ms after changes. The app accepts `--settings-path <file>` to use a different settings file.)*

### AOT considerations

- `<PublishAot>true</PublishAot>` on the App csproj from slice 1. Each slice's done-check runs `dotnet publish -c Release -r win-x64` with no AOT warnings.
- Compiled bindings on all XAML (matches `AvaloniaControls.csproj` pattern: `<AvaloniaUseCompiledBindingsByDefault>true</AvaloniaUseCompiledBindingsByDefault>`).
- No `Activator.CreateInstance` with runtime-only types, no `System.Reflection.Emit`, no assembly scanning — all DI registrations are explicit in the composition root.
- `CommunityToolkit.Mvvm` source generators produce `INotifyPropertyChanged` plumbing at compile time.
- `System.Text.Json` source generators for settings serialization.

### DI composition

`FlyerFlipper.App/Program.cs` builds an `IHost` via `Microsoft.Extensions.Hosting` that:

1. Registers Core services (`ILayoutModeService`, `IViewportModeService`, `IImageSource`, `IImageLoader`, `IThumbnailService`, `IImageProcessingPipeline`, `ISettingsStore`).
2. Registers each `IImageProcessor` with a matching `IProcessorControlProvider` in the desired MVP order (grayscale first, resize second).
3. Registers ViewModels and top-level Views.
4. Resolves `MainWindow` and hands it to Avalonia's `ClassicDesktopStyleApplicationLifetime.MainWindow`.

Future extensibility: additional processors are added by registering more `IImageProcessor` + `IProcessorControlProvider` pairs. A later `IPipelineOrderingService` can rearrange them at runtime without touching `IImageProcessingPipeline`.

### Preparing for the future plugin story (no MVP work, just interface hygiene)

The plugin architecture (decisions 10–12) does not add MVP code, but it does shape a few MVP choices so the future native-plugin adapter plugs in cleanly:

- **`IImageProcessor` is the host-side processor abstraction.** In-process MVP processors implement it directly. Future native plugins will be wrapped by a `NativePluginProcessorAdapter` (in a future `FlyerFlipper.PluginHost` project) that owns the loaded COM object and calls its methods through the `ComWrappers`-generated managed proxy, satisfying `IImageProcessor` on this side.
- **`ProcessedImage` must be ABI-friendly.** Its shape is a plain record — pixel buffer (`ReadOnlyMemory<byte>` or a pinned `byte[]`), width, height, stride, pixel-format enum, metadata. No Avalonia types, no SkiaSharp types. This keeps it representable across the ComWrappers boundary later without a redesign. Conversion to/from `SKBitmap` happens only inside `FlyerFlipper.Imaging`.
- **`IProcessorControlProvider` returns an Avalonia `Control` (or factory).** For in-process processors, it is a normal Avalonia view. For future native plugins, it is a `NativeControlHost`-derived adapter that wraps the native window handle the plugin returned. Same interface either way — the host doesn't distinguish.
- **Contracts stay dependency-light.** `IImageProcessor`, `IProcessorControlProvider`, and `ProcessedImage` live in `FlyerFlipper.Core` and have no dependency on Avalonia or SkiaSharp. This is what allows their eventual mirror in a `FlyerFlipper.PluginContracts` project to be `[GeneratedComInterface]` types — pure C# interfaces with primitive/blittable parameter shapes.

---

## Vertical slices

Each slice compiles, runs, and demonstrates observable behavior. Each ends with an AOT publish sanity check on `win-x64` **and a manual verification gate** — after the automated checks pass, I stop and wait for the user to build/run/evaluate the slice themselves. The next slice begins only after explicit user approval. This gives the user hands-on time with the design at every increment.

### Slice 1 — Skeleton app + main window with layout toggle
- Create solution + all projects per layout above.
- `App.axaml` with Fluent theme + Inter font (mirrors `AvaloniaControls`).
- `MainWindow` with `ILayoutModeService` driving a `Grid` that swaps between vertical (rows: controls / viewport) and horizontal (cols: controls / viewport) layouts.
- Menu bar with **View → Toggle Orientation** command.
- Placeholder panels for control region and viewport region.
- AOT publish passes.
- **Automated verification:** `dotnet build -c Release` clean; `dotnet publish -c Release -r win-x64` with `<PublishAot>true</PublishAot>` — no AOT warnings; new xUnit tests pass.
- **Manual verification (STOP — wait for user):** User builds and runs the app themselves. User verifies orientation toggle behavior in-app, reviews the code + project layout, and explicitly approves before Slice 2 begins.

### Slice 2 — Folder input + image enumeration + thumbnail grid
- Add a folder-path `TextBox` (MVP UI) in the controls region.
- Implement `IImageSource` (`ImageSourceQuery`-driven, MVP wires only `RootPath`), `IImageLoader` (SkiaSharp), `IThumbnailService`.
- Viewport shows a scrollable grid of thumbnails; scroll direction bound to `ILayoutModeService` (vertical scroll when app is vertical; horizontal scroll when app is horizontal).
- No pipeline yet — thumbnails are of *originals*.
- **Automated verification:** Build + AOT publish clean; xUnit tests pass (including tests for `IImageSource` enumeration).
- **Manual verification (STOP — wait for user):** User builds and runs; points at a folder of images; verifies thumbnails render and grid reflows on orientation toggle. User reviews the imaging abstractions before Slice 3 begins.

### Slice 3 — Single-image viewport mode
- Menu **View → Viewport Mode** cycles/toggles between grid and single.
- Single-image view: image fills viewport, left/right chevron controls overlay to cycle previous/next.
- Keyboard: Left/Right arrows navigate, Escape returns to grid.
- **Automated verification:** Build + AOT publish clean; tests pass.
- **Manual verification (STOP — wait for user):** User runs the app, switches between viewport modes, navigates images, verifies Photos-app-like feel. Explicit approval before Slice 4.

### Slice 4a — Image store (sliding window) refactor
*(Split from the original Slice 4 — see decision 14.)*
- Add `IImageStore<TImage>` / `ImageStore<TImage>` in Core: the single place images are loaded for display.
  - **Thumbnails** for every catalog image, generated in the background when a folder is entered and always retained.
  - **Full-size window**: current image ± 1, loaded **only while in single view**; images leaving the window are released; returning to the grid releases all full-size images.
  - Window loads take priority over background thumbnail generation.
  - A full-size load whose thumbnail isn't ready yet also produces the thumbnail (no second decode).
  - Holds display-ready images created by an injected `IDisplayImageFactory<TImage>` (UI implements it for Avalonia `Bitmap`), so there is exactly one copy of each thumbnail/full image.
  - UI-thread-affine: reconciles its state with `IImageCatalog` + `IViewportModeService` on their events; always raises its change event *before* disposing a replaced image.
- `ThumbnailGridViewModel` and `SingleImageViewModel` become pure observers of the store (their loading/caching logic moves into it).
- No pipeline yet — **behavior must be unchanged** from Slice 3.
- **Automated verification:** Build + AOT publish clean; store unit tests (window slide, mode gating, priority, cancellation on folder change, thumbnail reuse, disposal) + existing headless tests pass.
- **Manual verification (STOP — wait for user):** User confirms nothing changed in the running app and reviews the store design before Slice 4b.

### Slice 4b — Pipeline architecture (pass-through)
- Define `IImageProcessor`, `IImageProcessingPipeline`, `ProcessedImage`.
- Implement default pipeline that runs the injected `IEnumerable<IImageProcessor>` in `Order` sequence.
- Wire the pipeline inside the image store, between decode and display-image creation (so both views get processed images). With zero processors registered, pipeline is pass-through and behavior is unchanged.
- Add a debug-only logging processor and verify it fires per load.
- **Automated verification:** Build + AOT publish clean; xUnit tests (including pipeline ordering + cancellation) pass.
- **Manual verification (STOP — wait for user):** User runs, confirms UX unchanged, observes log output proving the pipeline runs. User reviews pipeline abstractions before Slice 5.

### Slice 5 — Processor tabs + grayscale + resize processors
- Controls region gains a `TabControl` (below the folder input) populated from `IProcessorControlProvider` implementations resolved from DI (decision 15).
- Implement `GrayscaleProcessor` (SkiaSharp `SKColorFilter`) with an enable checkbox on its tab.
- Implement `ResizeProcessor` (SkiaSharp `SKBitmap.Resize`) with enable + max width/height inputs on its tab; fit inside, keep aspect, never enlarge.
- Processor setting changes trigger re-processing (with cancellation of in-flight work per image): the image store regenerates thumbnails and the full-size window, keeping the previous image visible until its replacement is ready.
- **View → Image Scaling** submenu: fit to window (default) / fit without enlarging / stretch to fill / actual size — display-only scaling of the single-image view.
- **Automated verification:** Build + AOT publish clean; tests pass.
- **Manual verification (STOP — wait for user):** User runs, toggles grayscale, adjusts resize, verifies grid + single view refresh correctly. User reviews the processor + control-provider seam before Slice 6.

### Slice 6 — Settings persistence
- Implement `ISettingsStore` (JSON file at OS-appropriate path, `System.Text.Json` source generators).
- Persist and restore (decision 16): last folder, layout mode, active tab (by name), viewport mode, viewed image (by file name), image scaling mode, window size/position/maximized, and each configurable processor's settings as an id-keyed JSON snippet.
- **Automated verification:** Build + AOT publish clean; tests pass (including round-trip serialization).
- **Manual verification (STOP — wait for user):** User closes and relaunches the app, verifies state is restored. Explicit approval before Slice 7.

### Slice 7 — Polish + Linux verification
- Cross-platform verification on Linux — **WSL2** (decision 17).
- Final AOT publish check on `win-x64` and `linux-x64`.
- Unit test pass across `FlyerFlipper.Core` and `FlyerFlipper.Imaging`.
- **Automated verification:** Full test suite green on Windows; both `win-x64` and `linux-x64` AOT publish clean.
- **Manual verification (STOP — MVP acceptance):** User runs on Windows and (optionally) Linux, exercises the whole MVP flow end-to-end, formally accepts MVP.

### Slice 8 — Custom window chrome (verified; committed `ad63d1e`)

- `SystemDecorations="None"` on `MainWindow`; custom title bar row above the existing menu bar.
- Title bar: app icon, `Title`, and minimize / maximize-restore / close buttons, themed from the app's
  own resources so both platforms match.
- Re-implement what the OS decorations provided: `BeginMoveDrag` on the title bar, `BeginResizeDrag`
  from eight edge/corner regions, double-click title bar to toggle maximize, and a visual
  active/inactive state.
- Watch for interaction with decision 19: removing system decorations changes the window's frame
  extents, so the X11 read-back offset that the placement restore corrects for may change or vanish.
  **Re-verify the placement round trip on Linux after this slice.**
- Expected to also fix the residual startup **frame** jump on Linux: `Opacity = 0` hides only the
  client area, and WSLg draws the frame server-side, so today an empty frame still jumps into place.
  With no system decorations the whole window is client area and the hide covers all of it. If that
  holds, revisit whether the pre-show hide still needs a full settle delay on Windows.
- **Automated verification:** full suite green on both platforms; both AOT publishes clean.
- **Manual verification (STOP — wait for user):** user drags, resizes from every edge and corner,
  maximizes/restores by button and by double-click, minimizes, and confirms the frame looks the same
  on Windows and Linux.

### Slice 9 — Flip and rotate processors (verified; committed `8419bfe`)

Per decision 21. First work after MVP acceptance.

- `Core/Processors`: `FlipOptions`, `RotateOptions` + `RotationAngle`, and two new `ProcessorOrder` values.
- `Imaging/Processors`: `FlipProcessor`, `RotateProcessor` (Skia canvas transforms), registered in the
  JSON context so their settings persist like the others.
- `UI`: a settings view, view model and control provider for each, registered in `Program.cs`.
- **Automated verification:** full suite green on both platforms; both AOT publishes clean.
- **Manual verification (STOP — wait for user):** exercise both tabs on a real folder; confirm the
  rotation direction and flip axes match expectations, that a quarter turn swaps the image dimensions,
  and that both survive a restart.

### Slice 10 — Channel map processor (verified; committed `5af91b5`)

Per decision 22.

- `Core/Processors`: `ChannelMapOptions` + `ColorChannel`, and a new `ProcessorOrder.ChannelMap` (50).
- `Imaging/Processors/ChannelMapProcessor` — byte-level channel moves, stride-aware.
- `UI`: a "Channels" tab with one combo box per output channel.
- **Automated verification:** full suite green on both platforms; both AOT publishes clean.
- **Manual verification (STOP — wait for user):** exercise the tab on a real folder; confirm swaps look
  right, that one source can feed all three outputs, and that the settings survive a restart.

### Slice 11 — Invert processor (verified; committed `e002bbd`)

Per decision 23.

- `Core/Processors/InvertOptions`, and a new `ProcessorOrder.Invert` (75).
- `Imaging/Processors/InvertProcessor` — byte-level, premultiplication-correct, stride-aware.
- `UI`: an "Invert" tab with a single checkbox.
- **Automated verification:** full suite green on both platforms; both AOT publishes clean.
- **Manual verification (STOP — wait for user):** confirm inverted images look right, that inverting
  twice returns the original, and that the setting survives a restart.

### Slice 12 — Folder browse button (verified; committed `3a84a42`)

Per decision 24.

- `UI/Dialogs`: `IFolderPicker` + `StorageProviderFolderPicker`.
- `ImageSourceViewModel.BrowseCommand`; a "…" button between the folder box and **Load**.
- **Automated verification:** full suite green on both platforms; both AOT publishes clean.
- **Manual verification (STOP — wait for user):** browse to a folder on Windows and on Linux; confirm
  the dialog opens at the current folder, that picking loads the images, and that cancelling leaves the
  typed path alone.

### Slice 13 — Warp processor, percentage-based (verified; committed `3b248fe`)

Per decision 25.

- `Core/Processors/WarpOptions`, and a new `ProcessorOrder.Warp` (170).
- `Imaging/Processors/WarpProcessor` — reverse-mapped swirl, bilinear, stride-aware.
- `UI`: a "Warp" tab with two offset fields and an intensity field.
- **Automated verification:** full suite green on both platforms; both AOT publishes clean.
- **Manual verification (STOP — wait for user):** confirm the swirl looks like a drain; that the radius
  now changes how far the effect reaches; that 100% offsets land the centre on the edges; that intensity
  sign flips the direction; and that the values survive a restart.

### Slice 14a — Save current image (verified; committed `d1fe2a4`)

Per decision 28.

- `Core/Export`: `ImageFileFormat` (+ extension mapping), `ImageEncodeOptions` (format, quality),
  `IImageEncoder`, and `ProcessedImageWriter`, which loads the source, runs the pipeline, encodes to a
  temporary file and moves it over the target.
- `Imaging`: `SkiaImageEncoder` (PNG/JPEG/WebP through SkiaSharp) and `BmpEncoder` (ours).
- `UI`: `ISaveFilePicker` + `StorageProviderSaveFilePicker`; `SaveImageViewModel` with
  `SaveImageAsCommand`; File → *Save Image As…* (Ctrl+S), enabled only in single view with an image; a
  short-lived status toast over the viewport ("Saved name.png" / the error).
- *Added after the user's WSLg test (decision 28f amendment):* `Core/Export/SaveFileNameRules`, which
  reconciles the returned name with the selected file type, and `UI/Dialogs`: `IChoiceDialog` +
  `ChoiceDialogWindow` (reusable, own chrome), used to confirm replacing any existing target (the dialog's own prompt is off; "No" reopens the dialog).
  `DialogPositioner` centres it on the main window, or on the screen as a fallback, applying the position
  after the dialog is mapped as decision 19 does for the main window, because WSLg ignores `CenterOwner`.
- **Automated verification:** encoder round trips for all four formats (opaque and transparent BMP);
  writer tests (processing applied, no partial file on failure); view-model tests over a stub picker;
  full suite green on both platforms; both AOT publishes clean.
- **Manual verification (STOP — wait for user):** save a processed image in each format and open it in
  another viewer; confirm it matches the screen at full resolution; that cancelling the dialog writes
  nothing; that the overwrite prompt appears; and that the menu item is disabled in the grid. On WSLg:
  switching the file type saves under that type's extension; only one "Replace file?" prompt ever
  appears, about the file really written; and "No" goes back to the save dialog.

### Slice 14b — Export all images (verified; committed `4e17e98`, review changes through `e303519`)

Per decision 28 (see the 14b details at the end of 28g).

- `Core/Export`: `ExportSettings` + `ExportPreferences` (format, quality and last folder, shared with Save
  As and persisted as `AppSettings.Export`), `ExportPlanner` (every output path worked out up front;
  refuses the image folder, or a folder inside it when subfolders are included; flags clashes and outputs
  that would land on an original), `ImageExporter` (sequential, collects failures, cancellable).
- `UI`: `ExportViewModel` + `ExportDialogWindow` (modal, own chrome, centred by `DialogPositioner`;
  options → progress → summary), `IExportDialog`, File → *Export All Images…* (Ctrl+Shift+E).
  `AppWindows.Topmost()` makes the folder picker and the choice dialog belong to the Export
  dialog while it is open. `IFolderPicker` takes an optional title.
- **Automated verification:** planner, exporter, preferences and settings round-trip tests; view-model
  and headless window tests (existing-files prompt, skip/overwrite/cancel, failures, cancel while
  running, closing while running); full suite green on both platforms; both AOT publishes clean.
- **Manual verification (STOP — wait for user):** export a real folder in each format; confirm the
  overwrite prompt, skipping, cancellation part-way, and that a failing file does not stop the rest.

### Slice 15 — Source-selection options (verified; approved 2026-12-06)

Per decision 29.

- `Core/Source`: `SourceSettings` (subfolders, formats, names; persisted as `AppSettings.Source`) and
  `SourceFormats` (checked formats ↔ wildcard, display text). `ImageReference` gains a relative path, set
  by `FileSystemImageSource`, and a display name used by the grid and single view.
- `Core/Viewport`: a reload keeps the current image when it is still present (by full path).
- `Core/Settings` + `Infrastructure/Settings`: `ViewedImagePath` (relative, falling back to
  `ViewedImageFileName`); the store repairs missing `processors`/`version` after loading.
- `UI`: `ImageSourceViewModel` gains the three options and reloads the loaded folder when they change;
  `ImageSourceView` gets the second row; a `FormatsDropDown` control (combo-styled toggle + popup with a
  checked list); `SettingsCoordinator` saves and restores the options.
- **Automated verification:** formats ↔ wildcard and display-text tests (all, some, none); enumeration with
  names and subfolders, relative paths; view-model reload rules (on change, not without a folder, re-uses
  the loaded folder, none → no images); viewport keeps the current image; settings round trip, old files
  without `source`/`processors`/`version`, viewed-image fallback; headless tests of the row and the
  drop-down. Full suite green on both platforms; both AOT publishes clean.
- **Manual verification (STOP — wait for user):** on a folder with subfolders: toggling subfolders,
  checking formats and typing a name filter each reload at once; the drop-down text matches the checks
  (including *None*); subfolder images show their relative path; the current image survives a filter
  that keeps it; options survive a restart; the row wraps sensibly in horizontal layout; on WSLg, the
  drop-down opens and closes like the other pop-ups.

### Slice 16 — Large-folder thumbnail performance (verified; approved 2026-12-06)

Per decision 30.

- `Core/Imaging`: `IImageLoader` gains a reduced-size load (`minimumLongEdge`), defaulting to a full load;
  `SkiaImageLoader` picks the smallest codec scale that still meets it.
- `Core/Store`: `IImageStore.SetVisibleRange`; a demand-driven thumbnail scheduler (visible, nearby,
  nearest-first fill with headroom under the cap, stale held thumbnails after a processor change) and
  farthest-first eviction over `ThumbnailCacheBytes`. Thumbnails use the reduced-size load.
- `UI`: `ThumbnailGridViewModel` groups items into rows from the viewport size, works out the visible range
  and reports it; `ThumbnailGridView` uses a `VirtualizingStackPanel` of rows, and scrolling an image into
  view goes through its row.
- `Core/Imaging`: `PixelMemory` scopes (decision 30g); the loader decodes straight into the buffer, and the store
  runs each job in a scope.
- `UI`: `ThumbnailRowsControl` and `ThumbnailRowPanel` reuse cells across rows; `LoadingIndicator` creates the
  cell progress bar only while loading (decision 30i).
- `Core/Export`: `ProcessedImageWriter` writes each image inside a `PixelMemory` scope (decision 30j).
- **Automated verification:** scheduler order (visible → nearby → fill), cap and eviction (never visible or
  nearby; farthest first; refill on scroll-back), processor change (visible first, held ones remade, none
  added past the cap), scaled decode sizes per format; row grouping and visible-range maths; headless tests
  that only on-screen rows have controls on a large folder, and that selection, open and scroll-into-view
  still work. Full suite green on both platforms; both AOT publishes clean.
- **Manual verification (STOP — wait for user):** on a folder with thousands of images (subfolders on):
  it opens quickly; scrolling shows thumbnails arriving on screen first; memory stays bounded while
  scrolling end to end; scrolling back to the start re-makes dropped thumbnails; resizing the window
  reflows the rows without losing your place; both orientations; a processor change updates what's on
  screen first.

---

### Slice 17 — Resizable controls panel (verified; committed `f4387a6`, approved 2026-12-06)

Per decision 31. A small UI change requested by the user before the next planned slice.

- `UI/Views`: `SplitLayout`, a pane, a draggable splitter and the content, stacked (vertical) or side by side
  (horizontal), with the pane's minimum, the user's size and a content minimum.
- `UI`: `MainWindow` puts the controls panel and the image area in a `SplitLayout` in place of the docked
  `Border`; `MainWindowViewModel` exposes `ControlsOrientation`, `ControlsMinimum` and `ControlsExtent`
  (kept per orientation) in place of `ControlsDock` and `ControlsWidth`.
- **Automated verification:** sizes and positions in both orientations; dragging within the limits and back
  to the minimum; following content that grows; a shrinking window taking space from a widened pane, never
  below its minimum; in the main window, a wider side panel widens the folder box and a taller one leaves
  the inputs their height; the dragged size kept per orientation. Full suite green on both platforms; AOT
  publish clean.
- **Manual verification (STOP — wait for user):** both orientations: the splitter's cursor and drag; the
  panel stops at today's size; widening stretches the folder box sideways and reflows the option row;
  making it taller adds space below the tabs only; the images keep some room; toggling orientation keeps
  each orientation's size; switching processor tabs still sizes the panel to fit in the vertical layout.

---

### Slices 18a–18f — Fully customizable pipeline (designed 2026-12-06; 18a done and approved 2026-12-11; 18b done and approved 2026-12-12; 18c done and approved 2026-12-12; 18d done and approved 2026-12-13; 18e done and approved 2026-12-13; 18f done and approved 2026-12-13: series complete)

Per decision 32. Small steps so each is easy to test, review and approve; each ends with the usual STOP gate.

- **18a — Step model under the hood (no visible change).** Processor type registry; the pipeline built from a
  step list with snapshot swapping; per-step settings; `AppSettings` version 2 with migration from version 1;
  the selected tab restored by step id. The tabs are still one per step, which is one per type.
  Steps whose type is not registered are kept, unavailable, and written back unchanged (as version 1 kept entries
  for unregistered processors). `IImageProcessor.Order` now only orders fixed stages; removing it is left for 18c.
  *Manual check:* everything looks and behaves as before, and an existing `settings.json` (back it up first)
  comes through with every processor's settings intact.
- **18b — The list replaces the tabs.** A `ListBox` of steps with on/off checkboxes and the selected step's
  settings beside it (vertical layout) or below it (horizontal layout). `Enabled` moves from the processors'
  options and views to the step. No add, remove or reorder yet.
  *As built (2026-12-11):* each step saves its own `enabled`; a step written before 18b (version 1, or 18a's
  version 2) takes it from its options' `enabled`, which the processors then ignore and stop writing. A step
  that is off stays editable (no greyed-out settings); editing it is saved but does not reprocess the images.
  Grayscale and Invert have no options left, so their settings only describe what they do. Space turns the
  selected step on or off. The tab host became `PipelineListViewModel` / `PipelineListView`. The controls panel is
  headed "IMAGES" and "PROCESSING STEPS" with a line between them, and the rows are compact (28 px) so the
  vertical layout keeps a full thumbnail row at the default window size.
  *Manual check:* every processor still works from its new place; on/off from the list; both orientations;
  the selected step comes back after a restart.
- **18c — Reorder.** Up/down buttons and Ctrl+Up/Down; the image updates.
  *As built (2026-12-12):* the up/down buttons sit in a column beside the list (width, not height, in the
  vertical layout) and are off at the ends. A move keeps every step as it is (its settings control too), skips
  over steps that have no row, and reprocesses only when the order of the steps that are on changes. Ctrl+Up/Down
  keep the focus on the moved row so they can be repeated. `IImageProcessor.Order` is gone: steps run in list
  order and fixed stages (the diagnostic logger) in registration order, after them; `ProcessorOrder` is only the
  default list order *(replaced by the `DefaultPipeline` list in Slice 23a)*.
  *Manual check:* e.g. Rotate before and after Resize gives different results; the order survives a restart.
- **18d — Add, remove, duplicate, rename.** Add menu of processor types; remove; duplicate; numbered labels
  ("Warp 2"); rename.
  *As built (2026-12-12), with the user's choices:* Add (a "+" button with a menu of every type) puts the new step
  just after the selected one, turned on, with default options, and selects it. Duplicate (Ctrl+D) is an exact copy
  (options and on/off) just below the original. Remove (Delete) acts at once, no confirmation, and selects the row
  that takes its place. Rename is inline: F2 or a double-click on the name; Enter or clicking away keeps it, Escape
  drops it; blank or the type's own name goes back to the type's name. New steps of a type already shown are
  numbered with the lowest free number ("Warp 2"). Labels are saved per step (`label`, left out when there is
  none). The steps section stays visible with an empty list, showing "No steps. Use + to add one."
  *Manual check:* two or three Warps stacked in one image; removing and re-adding; everything survives a
  restart.
- **18e — Named presets.** Save as, load, delete; one file per preset in a `presets` folder.
  *As built (2026-12-13), with the user's choices:* a **Presets** button at the right end of the PROCESSING STEPS
  heading line (it takes that line's height, so the controls panel is no taller). Its menu: **Save "name"** (only
  when the current preset has been edited; saves over it without asking), **Save as…** (a small name dialog,
  starting from the current preset's name; Save stays off, saying why, while the name can't be a file name; a name
  already used, in any case, asks "Replace it?", and Cancel goes back to the name dialog), the saved presets
  (click to load: replaces the steps at once, no question), and a **Delete** submenu (asks first). The button
  shows the current preset (the last loaded or saved) with a `*` once the steps differ from it (type, on/off, name
  and options of each step, in order; ids don't count, and undoing an edit clears the mark). The current preset
  is remembered (`preset` in `settings.json`) and compared with its file at startup; if the file is gone or
  damaged, no preset is current. A damaged preset is still listed; loading it reports the error in the status
  bubble and leaves the steps as they were. Files: `presets/<name>.json` beside `settings.json` (so beside a
  `--settings-path` copy too), `{"version": 1, "steps": [...]}` with steps as in the settings file. Names: those
  of a Windows file name everywhere (no `\ / : * ? " < > |`, no trailing period, no reserved device names, at
  most 100 characters), trimmed, matched ignoring case. The menu is kept filled at all times: on a real window an
  empty menu flyout does not open (the first build filled it only on opening, so the button did nothing). It is one
  collection refilled in place: the open menu keeps the list it was first given, so a new list each time left it
  showing the presets as they were at the first opening.
  *Manual check:* save, change, load back; presets survive a restart; a damaged preset file is reported, not
  fatal.
- **18f — Drag-and-drop reorder (optional).** Drag steps within the list.
  *As built (2026-12-13), with the user's choices:* press anywhere on a row (not its checkbox) and drag; moving
  less than 4 px is still a click, so selecting and double-click renaming are unchanged. The rows stay put while
  dragging: the dragged row is dimmed and an accent line shows where it would land (none over its own place).
  Only the drop changes the list, as one move through the same path as up/down, so the images reprocess once and
  the moved step stays selected. Escape, or letting go outside the list, cancels. No drag while a row is being
  renamed. Done with pointer capture inside the list, not the platform's drag and drop, so it behaves the same on
  Windows and Linux and can be tested with real mouse input headlessly.

**After Slice 18 — issues to investigate (raised by the user 2026-12-12).** *Investigated 2026-12-13: both as designed (decision 30b/c/e; Slice 14b's one-at-a-time export). Done so far: the thumbnail cap (decision 30c, still 256 MB by default) is settable in `settings.json` only (`"thumbnails": { "cacheMegabytes": N }`); see PROGRESS.md.* Look into these once 18a–18f are done,
before anything new:

1. **Thumbnail processing ignores virtualization.** At startup, and on every processor change, 1800+ thumbnails
   appear to be processed, though only the rows on screen have controls. Expected: the visible page, plus perhaps
   one or two pages above and below. Check what the store queues (all thumbnails, decision 14?) against what the
   grid's visible range asks for, and whether a settings change re-queues everything.
2. **Export appears single-threaded.** In the debugger, image after image is processed on the same thread.
   Expected several images processing at once on several threads. Check how Export All schedules its work and
   whether something serializes it.

*Outcome (2026-12-13):* no further limit on thumbnail filling (the settable cap is enough); export
parallelism became Slice 19.

### Slice 19 — Parallel Export All (decision 33) — DONE (approved 2026-12-19, commit `3086c83`)

Export All works on several images at once instead of one after another.
*As built (2026-12-13), with the user's choices:* `ImageExporter` runs a fixed number of workers on the
thread pool, each taking the next image in list order until none are left (`ExportParallelism.From`: the
file's `export.maxParallelImages` when above zero, capped at 64, else cores − 1 within 1–8). Each image's
outcome goes in its own slot, so the summary lists failures in list order. Progress is reported as each image
starts, with the count finished so far, so the dialog's line is unchanged. Cancel stops all workers: images in
progress are abandoned unwritten (the writer's temporary file is removed), and `Cancelled` is set when any
image was not done. `SettingsCoordinator` writes the value in effect into the `export` section.
*Manual check:* Export All on a large folder is clearly faster, with CPU use well up; the progress line
moves smoothly; Cancel stops promptly and leaves no partial or temporary files; `maxParallelImages` appears
in `settings.json` and a hand-set value (for example 1, then 4) changes the speed after a restart.

### Slice 20 — Keyboard navigation in the grid (decision 34) — DONE (approved 2026-12-26, commits `6bd33c9`, `41a2eac`)

*As built (2026-12-26), with the user's choices:* `ThumbnailGridViewModel.MoveSelection(GridMove)` works
out the target from `ItemsPerRow`, the orientation and `RowsPerPage` (whole rows that fit on screen),
selects it and raises `ScrollIntoViewRequested` (the same path as returning from single view), so the
selection is brought into view even when it had been scrolled away. `OpenSelected()` is Enter.
`MainWindow`'s tunnelling key handler sends grid-mode keys there unless the source is inside a
`TextBox`, `ListBox`, `ComboBox`, `Slider`, `Menu` or `MenuItem` (and, for Enter, a `Button`).
`ThumbnailGridView` is focusable and takes focus on any press in its scroller.
*Manual check:* in both layouts the arrows move as they point; Page Up/Down move a screenful and scroll with
it; Home/End and Enter work; typing in the folder box keeps its keys until the grid is clicked; the steps
list still uses Up/Down itself; hovering tints a cell without outlining it.

### Slice 21 — Remember the controls panel size between runs (amends decision 31e)

Delivers the Future enhancements item of the same name, in the shape it already described.
*As built (2026-12-26):* a Core `ControlsPanelSizes` service holds the dragged size for each layout (height
in the vertical one, width in the horizontal one; NaN = the minimum, where the panel follows its content).
`MainWindowViewModel` keeps its per-orientation sizes there instead of in its own fields, and shows a size the
settings restore. `SettingsCoordinator` restores both in phase 1 and saves them with its usual debounce, as
`"controlsPanel": { "vertical": N, "horizontal": N }` rounded to whole pixels; a size at its minimum is left
out, and so is the whole section while both are. An unusable saved size (not above zero, not finite, past
100,000) means the minimum; `SplitLayout` still clamps a usable one between the panel's minimum and leaving
the images 150 px, so a size saved on a bigger window just shrinks to fit. The splitter commits a drag only when it ends (`DragCompleted`: mouse up or capture lost), so dragging stays smooth and the save runs once per drag. *Approved 2026-12-26 (commit `a1b64b0`).*
*Manual check:* drag the splitter in each layout, close and reopen: both sizes come back (the hidden layout's
when switching to it); drag back to the minimum and reopen: the panel follows its content again.

### Slice 22 — Choose the theme from the View menu (amends decision 18)

Delivers the Future enhancements item "User-selectable theme", in the shape it already described.
*As built (2026-12-26):* **View ▸ Theme** (after Image Scaling) has three radio items: **Follow System** (decision 18's
behaviour, and the default), **Light** and **Dark**. The choice takes effect at once, restyling the open window, and is
saved as `"theme": "System" | "Light" | "Dark"`; a file without it, or with a value that is not one of these, means
Follow System. A Core `ThemePreference` (DI singleton) holds the choice, shared by the menu (`MainWindowViewModel`:
`IsTheme…`, `SetThemeCommand`), the settings coordinator (restores it in phase 1, saves it) and a UI `ThemeApplier`, which
`App` creates after the settings load and before the window exists, so there is no flash of the wrong theme. It sets
`Application.RequestedThemeVariant`: Light and Dark are forced; Follow System is `Default` (ask the OS), or Dark where
the OS has no answer (`StartupTheme`, unchanged). This replaces the startup-only check that was in `App.Initialize`.
*Approved 2026-12-26 (commit `9531fed`).*
*Manual check:* switch between the three in View ▸ Theme: the whole window, title bar included, changes at once; close
and reopen: the choice comes back, checked in the menu.

### Slice 23a — Grain processor (decision 35; done, approved 2026-12-27)

Four settings. **Amount:** the most a pixel can move, as a percentage of the black-to-white range (any finite number;
default 20). **Size:** the width of one grain as a percentage of the image's shorter side, never less than a pixel
(default 0, every pixel on its own). **Seed** (any whole number, default 1). **Coloured grain:** red, green and blue vary
separately (default off: they lighten and darken together). Alpha is untouched and transparent areas stay clear.
Grains wider than a pixel are square. *Note:* one-pixel grain cannot look the same in a thumbnail as in the full image,
because a thumbnail has far fewer pixels; a larger Size does carry over.
*Manual check (STOP — wait for user):* add Grain with **+**; try Amount 20, 100 and 300, Size 0 and 1, both colour
settings and several seeds; export an image and compare it with the preview; restart and see the step come back.

### Slice 23b — Glitch bands processor (decision 35; done, approved 2026-12-27)

Random strips of the image shift along their length, with red and blue pulled apart. Settings: **Orientation**
(horizontal strips move left and right, vertical ones up and down; default horizontal; the user's addition),
**Coverage** (roughly how much of the image is glitched; default 30%), **Band size** (typical strip size across the
image, varying at random from a quarter to one and three quarters of it, never under a pixel; default 4%), **Shift**
(the furthest a strip moves either way; default 10%), **Colour split** (how far red and blue each move from green;
default 1%) and **Seed** (default 1). Sizes are percentages of the image: Band size across the strips, Shift and Colour
split along them. *Decided by the user 2026-12-27:* a shifted strip wraps around, and the colour split applies only
inside the glitched strips (Coverage 100 with Shift 0 splits the whole image).
*Manual check (STOP — wait for user):* add Glitch bands with **+**; try both orientations, Coverage 30 and 100, Band
size 0, 4 and 20, larger shifts and splits, several seeds; compare the grid's thumbnails with the single view, and an
export with the preview; restart and see the step come back.

### Slice 23c — Block displacement processor (decision 35; done, approved 2026-12-27)

Random rectangles of the image show a piece of it from somewhere else. Settings: **Coverage** (the blocks' total area;
default 20%), **Block width** and **Block height** (typical sizes, as percentages of the image's width and height,
varying at random from a quarter to one and three quarters, never under a pixel; default 12% and 6%), **Distance** (the
furthest the contents come from, on each axis; default 15%) and **Seed** (default 1). *Decided by the user 2026-12-27:*
the piece is copied, so nothing leaves a hole; blocks are scattered and may overlap (so they hide less than the coverage:
about 63% of the image at 100, 95% at 300), not on a grid; contents wrap around at the image's edges. No colour split:
a Glitch bands step with Coverage 100 and Shift 0 adds one.
*Manual check (STOP — wait for user):* add Block displacement with **+**; try Coverage 20, 100 and 300, wide, tall and
tiny blocks, Distance 5 and 50, several seeds; compare thumbnails with the single view, and an export with the preview;
restart and see the step come back.

### Slice 24a — Palette remap with a fixed palette (decision 36)

The processor with a palette picked by hand, matching the image so far. Panel: a row per colour (source picker → new
picker, **Keep** to leave it as it is without losing its new colour, remove), **Add colour**, **Tolerance** (default 15%), **Brightness** (match new
colour, or keep original). A new step starts with red → blue, black and white kept. Shades and tints of a listed colour
follow it, brighter versions too.
*Manual check (STOP — wait for user):* add Palette remap with **+** on real flyers; pick source and new colours; try Keep,
several colours sharing one new colour, Tolerance 5, 15 and 40, both Brightness settings; compare an export with the
preview; restart and see the step come back; look at the panel in both layouts.

### Slice 24b — Matching colours in the original image (decision 36c)

**Match colours in** on the Palette remap panel: *Original image* (default, also for steps saved by 24a) or *Image so far*.
The pipeline carries the original along up to the last step that needs it: steps that move pixels (Flip, Rotate, Warp,
Resize, Glitch bands, Block displacement) are applied to it too, colour-only steps are not. Theme colours found in the
original get their new colour with the original's shading. Everything else, **including kept colours**, keeps what earlier
steps did. A blend of a remapped and a kept colour leans on the original only when it is mostly the remapped one.
*Manual check (STOP — wait for user):* put Channels, Grayscale, Invert or Grain above Palette remap and switch **Match
colours in** between both settings; add Warp or Glitch bands between them; try two Palette remap steps; compare an export
with the preview; restart and see the setting come back; look at the panel in both layouts.

### Slice 24c — Detecting colours, and adjusting them per image (decision 36b)

Agreed by the user 2026-12-28:
- **Detect from this image** lists up to six main colours of the current image (single view's, or the selected one in the
  grid; greyed out without images). It looks at whichever image **Match colours in** selects. Shades, tints and blends count
  as their colour; colours covering under about 1% are left out. A row whose colour is still there keeps its new colour and
  **Keep**; one whose colour isn't is removed; newly found colours start on **Keep**.
- **Source palette:** *Fixed* (default) or *Adjust per image*: each listed colour becomes the image's closest main colour of
  a similar hue (black, greys and white: of similar brightness). Without a match the listed colour is used. The panel keeps
  showing the listed colours.

*Manual check (STOP — wait for user):* Detect on several real flyers, in the grid and in single view; pick new colours, then
Detect on another flyer and see the matching rows stay; switch to *Adjust per image* on a folder whose reds differ; compare
thumbnails with single view and an export with the preview; restart; look at the panel in both layouts.

### Slice 24d — Averaging the palette across all images (decision 36b, c)

Agreed by the user 2026-12-28:
- **Source palette: *Average of all images*.** The average of a colour becomes exactly the new colour; deeper and lighter shades
  become deeper and lighter versions of it, so a deep red flyer comes out deeper. Everything found in the scan counts as the
  colour, even where the tolerance alone would not reach. *Adjust per image* stays the choice for the same colour everywhere.
- **Scan images** (shown only in this mode) lists up to six colours. Every image counts equally; a colour in fewer than 1 in 10
  images is left out. Matching rows keep their new colour and **Keep**, new ones start on **Keep**, others are removed.
- It covers all loaded images, shows progress and can be cancelled, which leaves the list alone. Unreadable images are skipped
  and counted. It follows **Match colours in**; with *Image so far* a change to an earlier step means scanning again.
- Each row shows a strip from the deepest over the average to the lightest shade. Editing a source colour drops that row's
  range, and Detect drops them all; without a range a row works as in *Fixed*.

*Manual check (STOP — wait for user):* scan a folder of real flyers whose reds differ, and judge the colours and strips; pick
new colours and compare the three **Source palette** settings; cancel a scan; scan with an unreadable file in the folder; scan
again after picking colours; edit a source colour; export and compare with the preview; restart and load a preset; look at
the panel in both layouts.

*Implementation notes (mine):* detection and scanning look at whichever image **Match colours in** selects, on a small copy
of a fixed size, so that a thumbnail and the full image agree.

### Slice 25 — Resize modes (decision 37; done, approved 2026-12-28)

- `Core`: `ResizeOptions` gains `Mode` and `Percent`; `ResizePlan` works out the crop and the new size;
  `ProcessedImage.PreviewEdge` marks runs that are only for a thumbnail or for finding colours.
- `Imaging`: `ResizeProcessor` follows the plan. `UI`: a mode list; the width and height, or the percentage, shown to suit it.

*Manual check (STOP — wait for user):* each mode in the grid, in single view (View → Image Scaling → Actual size shows the real
size) and in an export, with images smaller and larger than the box and of other proportions; two Resize steps with different
modes; switch modes and back, and see the numbers kept; restart; load a preset saved before this slice; look at the panel in both layouts.

### Slice 26 — Shared commit behavior for number boxes (refactor; first of the code-behind candidates; done, approved 2026-12-28)

- `UI/Behaviors/NumericInput.cs`: the attached property `CommitOnEnterOrSpin` replaces the handler copied into six settings
  views (Block displacement, Glitch bands, Grain, Palette remap, Resize, Warp; 21 number boxes). No visible change.
- Bindings keep `UpdateSourceTrigger=LostFocus`, which covers focus loss.

*Manual check (STOP — wait for user):* in each of the six panels, type a value and see that nothing changes until Enter or Tab;
the spinner buttons and the up and down arrow keys apply at once.

### Slice 27 — The colour pickers' number boxes wait for a commit (raised by the user checking Slice 26; done, approved 2026-12-29)

- `UI/Behaviors/ColorPickerInput.cs`: the attached property `CommittedColor`, bound instead of `Color` in the Palette remap panel.
  It follows the picker's colour, except while typing in one of its number boxes, which then waits for Enter, focus loss, a spin
  or the picker closing (decision 15b).
- Drags still show live, after the 200 ms rest `PaletteRemapSettingsViewModel` already had.

*Manual check (STOP — wait for user):* in a Palette remap colour picker, type in the R, G and B boxes and see the images wait for
Enter, Tab or closing the picker, while the picker's own swatch follows; the spinner arrows apply; dragging in the spectrum and on
the sliders still previews; the hex box applies on Enter as before.

### Slice 28 — One behavior for dragging windows (refactor; second of the code-behind candidates; done, approved 2026-12-29)

- `UI/Behaviors/WindowDrag.cs`: the attached property `IsDragArea` replaces the drag handlers in `CaptionBar`, `ExportDialogWindow`,
  `ChoiceDialogWindow` and `PresetNameDialogWindow`, and `CaptionBar`'s double-click-to-maximize.
- When a drag may start stays in `WindowChromeRules.CanDrag`. The dialogs can't be resized, so double-clicking their titles
  still does nothing.
- **The dialogs drag by their whole top strip (user, 2026-12-29)**, edge to edge like a real title bar; before, only the title
  text itself (in the Export dialog, its line) took the drag. They look the same.

*Manual check (STOP — wait for user):* drag the main window by its title bar, normal and maximized (on Windows a maximized one
restores under the pointer; on Linux it stays put), and into a snap layout; double-click to maximize and restore; the caption
buttons still work; drag the Export, question and Save preset dialogs by any part of
their top strip, corners included.

### Slice 29 — The Names box commits through a behavior (refactor; third of the code-behind candidates; done, approved 2026-12-29)

- `UI/Behaviors/TextInput.cs`: the attached property `CommitCommand` runs a command on Enter and on losing focus. The Names box
  uses it in place of a `KeyBinding` plus a `LostFocus` handler (decision 29d). No visible change.
- `ImageSourceView`'s code-behind is down to `InitializeComponent()`. The folder box keeps its `KeyBinding`: it loads on Enter only.

*Manual check (STOP — wait for user):* with a folder loaded, type a wildcard in the Names box and see that nothing reloads until
Enter, or until clicking or tabbing away; clear the box and see it become `*`.

### Slice 30 — The resize grips' behavior (refactor; fourth of the code-behind candidates; done, approved 2026-12-29)

- `UI/Behaviors/ResizeGrip.cs`: the attached property `Edge` makes a control resize its window by that edge or corner, and sets the
  matching cursor. It replaces `MainWindow`'s handler and the `Tag` and `Cursor` on each of the eight grips. No visible change.
- Hiding the grips while the window can't be resized is a `MultiBinding` on their `Grid` (user's choice, 2026-12-29), through
  `WindowChromeConverters.ShowsResizeGrips`, which calls the existing rule in `WindowChromeRules`. `MainWindow`'s code-behind
  keeps only the native frame setup and the keyboard handling.

*Manual check (STOP — wait for user):* resize the main window by all four edges and all four corners, on Windows and Linux, and
see the matching cursor on Windows; maximize it and see that its edges no longer resize it.

### Slice 31 — Closing the Export dialog from its view model (refactor; fifth of the code-behind candidates; done, approved 2026-12-29)

- `UI/Behaviors/DialogClose.cs`: the attached property `Dialog`, bound to the view model, closes the window when the view model
  asks, and keeps it open when it refuses. The view model implements `IClosableDialog` (`UI/Dialogs`). No visible change.
- `ExportDialogWindow`'s code-behind is down to its two constructors.

*Manual check (STOP — wait for user):* close the Export dialog with Cancel, Escape and Alt+F4; during an export, press Alt+F4 and
see it stop the export and show the summary instead of closing; then close the summary.

### Slice 32 — The image keys as a behavior (refactor; sixth of the code-behind candidates; done, approved 2026-12-29)

- `UI/Behaviors/ImageKeys.cs`: the attached property `ViewModel`, set on the main window, turns on the keys for moving through the
  images: Left, Right and Escape in single view, and the grid's keys (decision 34). Moved from `MainWindow`; no visible change.
- `MainWindow`'s code-behind keeps only its constructors and the native frame setup.
- Also fixes a bug the user found in the check: with a drop-down's list open, the keys moved the grid instead of the list.

*Manual check (STOP — wait for user):* in the grid, the arrows, Page Up/Down, Home, End and Enter; in single view, Left, Right and
Escape; with the focus in the folder box, the steps list, a drop-down (closed and open) and an open menu, the same keys work that control instead.

---

### Slice 33 — Keys in the drop-downs, and keys by focus (fixes found in the checks; done, approved 2027-01-01)

- `UI/Behaviors/DropDownKeys.cs`: the attached property `Popup`, set in `FormatsDropDown`, gives the *Formats* list the keys of a combo
  box. While it is open, Up and Down move through the check boxes, stopping at the ends, and Escape closes it and focuses the button.
- `ImageKeys` no longer listens on the whole window with a list of exceptions. `ImageKeys.Grid` and `ImageKeys.SingleImage` go on the
  two views, which handle their keys only while they have the focus (decision 34d, amended).
- `UI/Behaviors/ViewFocus.cs`: the attached property `When`, bound to whether the view is shown, gives the view the focus.
- Single view's overlay buttons are mouse only, so that the view keeps the focus; the keys do the same as they do.
- `UI/Behaviors/MenuFocus.cs`: the attached property `ReturnsOnClose`, set on the main window, gives the focus back to the control that
  had it once the menu bar closes.

*Manual check (STOP — wait for user):* in the grid, open *Formats* with the mouse and with Space: Up/Down, Space to toggle, Escape. The
grid's selection stays put. In single view, Left, Right and Escape work at once, and
Alt+F opens the menu; with the focus on a title bar button, *Formats* or a combo box, they leave the images alone.
In the grid, Alt+F, Escape, Escape: the arrows move the grid again. Choose *Export All Images…* from the menu:
Tab and Shift+Tab stay in the dialog, Escape closes it, and the arrows move the grid again. Tab from *Names* goes to
the steps and through their settings, and reaches *Presets* last.

---

### Slice 34 — The thumbnail grid's behaviors (refactor; seventh of the code-behind candidates; done, approved 2027-01-01)

- `ThumbnailGridView`'s code-behind keeps only its constructor. Its parts are now attached properties in `UI/Behaviors`:
  - `ImageClicks.Grid`: a click on a thumbnail selects it, and a double-click opens it.
  - `WheelScroll.Sideways`: in the horizontal layout, the plain wheel scrolls sideways.
  - `ThumbnailScroll.Grid`: tells the view model what is on screen, and scrolls to the image or offset it asks for.
- The code that focused the grid on a click is gone: Avalonia does that itself for a left click, as the grid is focusable.
- The click that closes an open list or menu also goes to what was clicked (`OverlayDismissEventPassThrough`); found in the check.

*Manual check (STOP — wait for user):* in both layouts: click and double-click thumbnails, scroll with the wheel, and resize the window
part-way down a large folder (the first image shown stays on screen). Move with the arrows past the edge of the screen. Open an image,
go on several screens' worth, and press Escape: the grid shows that image. With the focus in the folder box, click in the grid: the arrows move it.
Open *Formats*, a combo box, *Add*, *Presets* and the *File* menu in turn, and click a thumbnail: one click closes the list, selects the
thumbnail, and the arrows work. Clicking what opened the list closes it.

---

### Slice 35 — The title bar's buttons as a behavior (refactor; eighth of the code-behind candidates; done, approved 2027-01-01)

- `UI/Behaviors/WindowButton.cs`: the attached property `Action` (`Minimize`, `ToggleMaximized` or `Close`) makes a button do that to
  its window. `CaptionBar`'s code-behind keeps only its constructor; no visible change.
- The title is a binding to the window's. The maximize button's icon and tooltip are styles, switched by one bound class, `enlarged`.
- Still to do (user's choice): `PipelineListView`, in two slices: renaming a step in place, then dragging steps to reorder them.
  `PresetsButton` builds a menu in code-behind, which would be a different kind of cleanup.

*Manual check (STOP — wait for user):* minimize, maximize, restore and close with the buttons. The maximize button's icon and tooltip
change with the window, also after double-clicking the title bar, dragging a maximized window loose, and Win+Up / Win+Down.

---

### Slice 36 — Renaming a step in place as behaviors (refactor; ninth of the code-behind candidates; done, approved 2027-01-01)

- `UI/Behaviors/InPlaceEdit.cs`: the attached properties `CommitCommand` and `CancelCommand`, for a text box shown in place of a name.
  It takes the focus with its text selected when it appears. Enter, Tab and clicking away keep the text, and Escape drops it.
- `UI/Behaviors/ListRows.cs`: the attached properties `DoubleClickCommand` and `KeepFocus`, for any `ListBox`. `KeepFocus` gives the
  selected row the focus when the control that had it goes away.
- `PipelineListView`'s code-behind keeps only the dragging, which is the next slice if the user wants it. No visible change.

*Manual check (STOP — wait for user):* rename a step with F2 and with a double-click. Type a name with spaces, and use the arrows,
Home, End, Delete and Backspace in it. Finish with Enter, Tab, Escape and by clicking elsewhere; after the first three, the arrows move
through the steps. Double-clicking a check box only toggles it. After Ctrl+Up, Ctrl+Down, Ctrl+D and Delete, the list's keys still work.

---

### Slice 37 — Dragging steps to reorder them as a behavior (refactor; tenth of the code-behind candidates; done, approved 2027-01-01)

- `UI/Behaviors/ListReorder.cs`: the attached properties `MoveCommand` and `DropMarker`, for any `ListBox`. It handles the drag, dims the
  row, places the line, and runs the command once on the drop with a `RowMove` (from, to). No drag starts while the command can't run.
- `PipelineListView`'s code-behind keeps only its constructor.
- Two old bugs fixed: losing the pointer during a drag now cancels it, and if the row is removed or moved by a key during its drag, the drop
  no longer moves another step.
- Left: `PresetsButton`, which builds a menu in code-behind; a different kind of cleanup, if the user wants it.

*Manual check (STOP — wait for user):* drag steps up, down, to the top and to the bottom: the row dims, the line shows where it will land,
and the arrows work after the drop. Escape, or letting go outside the list, cancels. Press Delete while dragging a step: it goes,
and letting go moves nothing. Press Alt+Tab while dragging: the line and the dimming go. Clicking, the check boxes and
double-click to rename work as before.

---

### Slice 38 — The Presets menu without code-behind (refactor; last of the big code-behind candidates; done, approved 2027-01-02)

- `PresetsViewModel.MenuItems` says what is in the menu, as `MenuEntry` records, and `PresetsButton.axaml` says how they look.
  `PresetsButton`'s code-behind keeps only its constructor.
- `UI/Behaviors/FlyoutOpening.cs`: the attached property `Command` runs a command just before a flyout opens; here it refills the menu.
- Old bug fixed: the menu stayed open after choosing a preset or Save "name". It no longer changes while it is open.

*Manual check (STOP — wait for user):* with no presets, the menu says so and *Delete* is off. Save two presets, one with an underscore
in its name. Load each: the steps change and the menu closes. Edit a step: the menu offers Save "name", which saves and closes it.
*Delete* lists the presets and asks first. Copy a preset file in the presets folder while the app runs: the menu lists it the next time it opens.
The keyboard works: Space opens the menu, the arrows skip the lines, Enter chooses, and Escape closes.

---

## Critical files

- `flyer_flipper/flyer_flipper.sln`
- `src/FlyerFlipper.App/Program.cs` — composition root, `IHost` build
- `src/FlyerFlipper.App/App.axaml[.cs]` — Avalonia bootstrap (Fluent + Inter, compiled bindings)
- `src/FlyerFlipper.UI/Views/MainWindow.axaml[.cs]` — layout Grid + menu bar
- `src/FlyerFlipper.UI/ViewModels/MainWindowViewModel.cs`
- `src/FlyerFlipper.UI/Views/ProcessorTabHost.axaml[.cs]` — resolves and hosts processor tabs
- `src/FlyerFlipper.Core/Store/ImageStore.cs`
- `src/FlyerFlipper.Core/Pipeline/ProcessedImage.cs`
- `src/FlyerFlipper.Core/Pipeline/ImageProcessingPipeline.cs`
- `src/FlyerFlipper.Core/Pipeline/IImageProcessor.cs`
- `src/FlyerFlipper.Core/Pipeline/IImageProcessingPipeline.cs`
- `src/FlyerFlipper.UI/Processors/IProcessorControlProvider.cs` *(moved from Core — decision 15)*
- `src/FlyerFlipper.Core/Source/ImageSourceQuery.cs`
- `src/FlyerFlipper.Core/Source/IImageSource.cs`
- `src/FlyerFlipper.Core/Source/IImageCatalog.cs`
- `src/FlyerFlipper.Core/Imaging/ImageBuffer.cs`
- `src/FlyerFlipper.Infrastructure/Source/FileSystemImageSource.cs`
- `src/FlyerFlipper.UI/ViewModels/ThumbnailGridViewModel.cs`
- `src/FlyerFlipper.Core/Layout/ILayoutModeService.cs`
- `src/FlyerFlipper.Core/Viewport/IViewportModeService.cs`
- `src/FlyerFlipper.UI/ViewModels/SingleImageViewModel.cs`
- `src/FlyerFlipper.UI/Views/SingleImageView.axaml[.cs]`
- `src/FlyerFlipper.Core/Settings/ISettingsStore.cs`, `src/FlyerFlipper.Core/Settings/AppSettings.cs`
- `src/FlyerFlipper.Infrastructure/Settings/JsonSettingsStore.cs`
- `src/FlyerFlipper.Imaging/SkiaImageLoader.cs`
- `src/FlyerFlipper.Imaging/SkiaThumbnailService.cs`
- `src/FlyerFlipper.Imaging/Processors/GrayscaleProcessor.cs`
- `src/FlyerFlipper.Imaging/Processors/ResizeProcessor.cs`

---

## Future enhancements

Items discussed during planning but explicitly deferred out of MVP. Captured here so nothing is lost.

- **Verify the window chrome on a real Linux desktop.** WSLg propagates no X cursor changes at all — not
  even a `TextBox` I-beam — so the resize grips give no hover feedback there whatever cursor shapes are asked for, and it draws a
  drop shadow
  for the window surface before the placement restore moves it. Both are compositor behaviour, not app
  bugs, and neither occurs on Windows. WSLg verifies the app's logic on Linux but not its window-manager
  behaviour; a Hyper-V Linux VM (decision 17's named fallback) would settle both.
- **Random noise / glitch processor.** *(Scheduled 2026-12-27 as Slices 23a–23c — decision 35.)* Raised by the user 2026-09-21 while discussing the warp dissolving
  into noise at extreme twists: deliberate noise is worth having as an effect in its own right. Open
  questions if it is built: what kind (per-pixel grain, channel-shifted glitch bands, block displacement),
  whether it is seeded so a folder processes reproducibly, and whether the amount is a percentage like the
  warp's settings.
- **Palette remap ("recolor theme") processor.** *(Raised by the user 2026-11-27. Done 2026-12-28: decision 36, Slices 24a–24d; working name, "Palette" for the tab.)* Re-theme an image built around a few dominant colours — e.g. many test flyers are red/black/white — to a different set, e.g. blue/yellow/white, keeping the shading.
  - **How it differs from Channel map (decision 22):** Channel map moves whole byte channels, so it affects every pixel the same way and can only permute R/G/B. It cannot turn red into yellow, and it changes every colour in the image, not just the theme colours. Palette remap works on *colours*, not channels: it decides how much each pixel belongs to each theme colour and moves it toward the matching new colour, keeping its shading.
  - **Sketch:** (1) find the source palette — k-means or median-cut over pixels in a perceptual space (OKLab/OKLCH), offered as suggestions the user can edit, with 1–n entries; (2) the user picks a target colour for each source colour; (3) per pixel, find its nearest source colour(s) with **soft weights** (nearest-only gives hard posterized edges on gradients and anti-aliasing); (4) apply each source→target *difference* in hue, chroma and lightness, weighted, rather than replacing the colour, so a dark red becomes a dark yellow and a highlight stays a highlight.
  - **Things that make it harder than a swap:** lightness differs between hues (pure yellow is much lighter than pure red), so the processor needs to choose between keeping each pixel's lightness and shifting it by the source→target lightness difference, and should probably let the user choose. Neutrals (black/white/greys) have no meaningful hue, so they map through chroma and lightness only. Use a tolerance/falloff setting so colours outside the theme are left alone. Buffers are premultiplied BGRA: unpremultiply before converting colour spaces (the rounding this causes, noted against `SKColorFilter` in the Slices 9–11 notes in PROGRESS.md, affects only partially transparent pixels).
  - **Decided 2026-12-27 (user), to be built after Slice 23:** (1) *Where the source palette comes from* is a setting on the step with three choices: **fixed** (chosen once, with suggestions detected from the current image; every image gets the identical mapping), **detected per image** (each image's own dominant colours), and **averaged across all images** (the palette covers the whole loaded folder, so if the first image has deep reds and the others light reds, the source red spans that range instead of only the first image's). (2) *Brightness* is also a setting on the step: match the new colour (red becomes bright yellow, shading kept relative to it) or keep the original lightness.
  - **Open questions:** settled 2026-12-27; see decision 36 and Slices 24a–24d.
- **Re-check the Linux startup shadow flash on a real desktop.** Under WSLg the compositor draws a drop
  shadow for the window surface at its first position before the placement restore moves it, so a shadow
  briefly flashes even though the window itself is hidden. It follows surface geometry, so neither
  `Opacity` nor `TransparencyLevelHint` suppresses it (both tried). A different compositor may not draw
  it at all. If it must be fixed, the remaining idea is to map the window at a near-zero size, position
  it, then restore the real size — which trades the flash for a visible grow-into-place.
- **Clamp a restored window to the screen it lands on.** *(Done 2026-12-26 as a small fix after Slice 22: fitted to the screen under its title bar, size and position.)* `WindowPlacementTracker.Apply` clamps the saved size *upward* only (to `MinWidth`/`MinHeight`), and `IsReachable` checks only that a 120×24 strip of title bar is on a screen — never that the window *fits*. Because size is saved in device-independent pixels (correctly — see below), a window saved on a large display at 150% can be restored taller than a smaller display, leaving the bottom off-screen. Unreachable on the current single 3840×2160 monitor, so deferred: a window would need to exceed the working area after scaling. Fix would clamp width/height to the target screen's working area before applying.
- **User-selectable theme.** *(Delivered in Slice 22, 2026-12-26.)* A Light/Dark/System choice in the **View** menu, persisted in `settings.json` beside the other restored state. Decision 18 settled MVP behaviour (follow the OS, dark where it says nothing); this would let the user override it. The menu and the settings store already exist, so it is View-menu plumbing plus one `AppSettings` field.
- **Rich source-selection UI.** *(Delivered: browse button in Slice 12 — decision 24; subfolders, formats and names in Slice 15 — decision 29.)*
- **Save/export processed images.** *(Delivered in Slices 14a and 14b — decision 28.)* Two flavors: (a) *Export all* — user picks output folder; every processed image is written. (b) *Save current* — save the currently-viewed single-view image. Requires: format selection, filename convention (suffix vs sibling folder), overwrite policy.
- **Fully customizable pipeline — multiple instances, reorderable, toggleable.** *(Scope widened by the user 2026-11-27; supersedes the earlier "configurable / reorderable pipeline UI" item. Scheduled 2026-12-06 as Slices 18a–18f — decision 32.)* The user builds the pipeline: add **one or more instances of any processor**, reorder them, enable/disable each, and give each instance its own parameters. Motivating example: two or three Warp steps, each at a different offset with a different intensity, stacked into one image. Not every processor gains much from repeats (a second Grayscale is a no-op), but the model should allow it uniformly rather than special-case processors.
  - **This is more than UI.** Today's architecture supports *reordering* (`IEnumerable<IImageProcessor>` sorted by `Order`), but not *multiple instances*: each processor is a DI singleton with one options object, there is one tab per processor type, and `AppSettings.Processors` stores settings keyed by a per-type settings id. The change is from "a set of processor types" to "an ordered list of processor instances".
  - Likely shape: a processor **type registry/factory** (type id → create instance, create settings UI); a **pipeline definition** that is an ordered list of `{ instance id, type id, enabled, options JSON }`; the pipeline built from that definition rather than from DI enumeration; `Order` becoming list position rather than a property of the type.
  - **Why an enable toggle when steps can simply be removed:** for A/B comparison. Toggling a step off shows the image without it while keeping the step's position and settings, so turning it back on restores the exact pipeline; remove-and-re-add would lose both.
  - **Settings migration:** bump `AppSettings.Version`; convert today's per-type dictionary into a default pipeline list (one instance per processor, in today's default order) so existing `settings.json` files keep working.
  - **UI:** a pipeline list (add from a menu of types, remove, drag or up/down to reorder, enable checkbox, optional per-instance label such as "Warp 2") with the selected instance's settings shown beside it — replacing the fixed one-tab-per-type layout.
  - Open questions: whether pipeline definitions can be saved and loaded as named presets; whether the active-tab restore (keyed by header text today) becomes an instance id; how the future native plugins (decisions 10–12) register as instantiable types.
- **User-installable processor plugins.** Full plugin architecture per decisions 10–12:
  - New `FlyerFlipper.PluginContracts` project with `[GeneratedComInterface]`-decorated interfaces (`IImageProcessorPlugin`, `IProcessorControlPlugin`, and a root factory `IPluginFactory` returned by the DLL entry point). ComWrappers source generators produce the marshaling. AOT-safe.
  - **Plugin DLL packaging.** Plugins are **native unmanaged libraries** — `.dll` on Windows, `.so` on Linux, `.dylib` on macOS. They can be authored in any language capable of producing a native library and a COM vtable (C, C++, Rust with `windows`/`com` crates, etc.). Each DLL exports a single C entry point (proposed name `FlyerFlipperCreatePlugin`) with a signature like `HRESULT FlyerFlipperCreatePlugin(REFIID iid, void** ppv)`.
  - New `FlyerFlipper.PluginHost` project in the main host — provides `NativePluginProcessorAdapter : IImageProcessor` and `NativePluginControlProvider : IProcessorControlProvider`. Loading flow: `NativeLibrary.Load(path)` → `NativeLibrary.GetExport(handle, "FlyerFlipperCreatePlugin")` → invoke the function pointer to receive an `IUnknown*` → hand to `ComWrappers.GetOrCreateObjectForComInstance` → cast to `IPluginFactory` → enumerate the processors + control providers the plugin advertises → register each in the DI container as adapter instances satisfying `IImageProcessor` / `IProcessorControlProvider`.
  - **Native UI handle wiring.** Plugin's control-provider COM object exposes a method returning a native window handle. `NativePluginControlProvider` wraps that handle in a `NativeControlHost`-derived Avalonia control and returns it to the host as any other processor control. All in-process — the plugin owns its native window, the host embeds it.
  - **AOT compatibility.** The host still publishes with `<PublishAot>true</PublishAot>`. All plugin code is *native*, so no managed IL is loaded at runtime — the AOT constraint is not violated. `ComWrappers` and `NativeLibrary` are both AOT-supported.
  - Plugin discovery folder location TBD (candidates: alongside the executable, `%APPDATA%/FlyerFlipper/plugins` on Windows, `~/.local/share/FlyerFlipper/plugins` on Linux).
- **Large-folder thumbnail performance.** *(Deferred in Slice 2; delivered in Slice 16 — decision 30.)* The MVP grid is an `ItemsControl` + `WrapPanel` (not virtualized) and generates every thumbnail up front (bounded to ≤4 concurrent decodes). For folders with thousands of images: a virtualizing wrap layout, generating thumbnails only for visible/near-visible cells, and optionally a reduced-resolution decode path (SkiaSharp `SKCodec` scaled decode for JPEG) — the last must be reconciled with the pipeline running on full-resolution originals.
- **Breathing room at the thumbnail grid's edge.** *(Raised in Slice 16, 2026-12-06; put off after the transparent-cell fix, decision 30h; done 2026-12-26 as a small fix after Slice 22.)* Cells that scrolling cuts off are sliced right at the window edge, which looks unpolished. Try a margin around the grid or the whole window content, outside the scrolling area, so partly visible cells end a little inside the edge. Keep `ThumbnailGridViewModel`'s layout constants in step with any margin inside the scroller.
- **A grid panel that keeps its rows attached.** *(Raised in Slice 16, 2026-12-06; the user chose to leave it.)* Avalonia 11.3.22's `VirtualizingStackPanel` removes recycled row containers from the tree and adds them back on reuse. Each re-attach re-applies styles, resources and bindings and rebuilds rendering objects, which is most of the remaining garbage-collection churn while scrolling (about 5 gen 0 collections in 20 s). A small custom panel would keep a fixed set of `ThumbnailRowPanel`s attached and just move them and give them new items: cell sizes are fixed, so placement is arithmetic. It would replace `ThumbnailRowsControl` and the `VirtualizingStackPanel`, and scroll-into-view would set the offset directly. Only then is keeping each cell's progress bar worth retrying; with today's panel it made things worse (PROGRESS.md, Slice 16).
- **Remember the controls panel size between runs.** *(Left out of Slice 17, 2026-12-06 — decision 31e; delivered in Slice 21, 2026-12-26.)* The splitter position is kept per orientation for the session only. Saving it would add two fields to `AppSettings` (vertical and horizontal size, NaN or absent for "minimum") alongside the window placement and orientation the settings coordinator already restores.
- **Byte-budget retention for the image store.** *(Deferred before Slice 4 — decision 14.)* Replace the store's fixed "current ± 1 in single view" window with a memory budget (proposed default ~25% of RAM, capped at 4 GB, exposed as a setting) and LRU eviction, never evicting current ± 1 — so folders that fit stay fully decoded and reopening any image is instant. Memory reference: 12 MP photo ≈ 46 MB BGRA; 600 dpi letter scan ≈ 128 MB. Should be a change to the store's retention policy only; views are unaffected.
- **Configurable resize output modes.** *(Deferred in Slice 5 — decision 15. Built as Slice 25, 2026-12-28 — decision 37.)* Let the user choose how processing resizes pixels (fit without enlarging / fit allowing enlargement / exact W×H stretch), distinct from the viewport's display scaling. Might be best delivered simply as an additional "Resizing" processor (or plugin) with its own mode setting rather than by extending the MVP `ResizeProcessor`.
- **Keep decoded originals for the full-size window.** *(Raised before Slice 4; decide in Slice 5.)* Retaining the unprocessed decode of the 3 window images lets processor-setting changes re-process single view instantly without re-decoding, at ~2× window memory. Thumbnails would still re-decode in the background.
- **Keyboard navigation inside the thumbnail grid.** *(Deferred in Slice 3; delivered in Slice 20 — decision 34.)* Thumbnails are opened by double-click or via View → Toggle Viewport Mode (opens the current image). Arrow-key movement between thumbnails and Enter-to-open would need focusable/selectable items (e.g. a `ListBox` with a wrap panel).
- **Display-sized decoding in single view.** *(Deferred in Slice 3.)* Single view shows full-resolution bitmaps (current + both neighbours kept decoded). Very large scans (e.g. 50 MP ≈ 200 MB each) could be decoded/downscaled to the viewport size instead; would need re-decoding on window resize/zoom, and must be reconciled with the pipeline output.
- **Wider format support.** TIFF, HEIC, RAW — would need Magick.NET or platform-specific codecs beyond SkiaSharp's native set.
- **Replace view code-behind with attached properties and attached behaviors.** *(Raised by the user 2026-11-29. Not scheduled; a refactor with no visible change.)* Move the event-handling logic out of `*.axaml.cs` files into reusable, XAML-declared attached properties/behaviors, leaving code-behind at `InitializeComponent()` (and constructor DI where unavoidable).
  - **Candidates found today:**
    - `ResizeSettingsView` / `WarpSettingsView` — *(Built as Slice 26, 2026-12-28, for all six views that had the copy.)* the duplicated "commit `NumericUpDown` on Enter or spin" handler (decision 15b) becomes one attached property, e.g. `CommitOnEnterOrSpin="True"`.
    - `ImageSourceView` *(Slice 15)* — *(Built as Slice 29, 2026-12-29.)* the Names box commits on losing focus through a `LostFocus` handler; the same commit-on-Enter-or-focus-loss behaviour, as a `TextBox` attached property.
    - `ThumbnailGridView` — tap/double-tap to select/open → command-bound attached behaviors; the view-model's `ScrollIntoViewRequested` event → an attached "scroll index into view" property; the pointer-wheel handling → a behavior.
    - `MainWindow` — *(built as Slice 32, 2026-12-29, with the grid keys)* the Left/Right/Escape preview key handling → key-gesture behavior or `KeyBinding`s routed through commands; *(built as Slice 30, 2026-12-29)* resize grips → an attached `ResizeGrip.Edge` property that calls `BeginResizeDrag`.
    - `CaptionBar`, `ExportDialogWindow`, `ChoiceDialogWindow` — *(Dragging and double-click built as Slice 28, 2026-12-29, with `PresetNameDialogWindow`; the Export dialog's closing as Slice 31.)* drag-to-move (`BeginMoveDrag`) and double-click-to-maximize → an attached `WindowDrag.IsDragArea` property shared by all three (the two dialogs duplicate it today); the Export dialog's `CloseRequested` → close-window behavior bound to the view model; "refuse close while exporting" → a closing behavior that asks the view model.
    - *(Decided against, 2026-12-29: it is already one shared class, called in one line where the owner is known.)* `DialogPositioner` could become an attached `CenterOnOwner` behavior on the dialog windows.
  - **Constraints:** must stay Native AOT-safe — plain `AttachedProperty<T>` registrations with change handlers, compiled bindings, no reflection-based behavior libraries. Avalonia's `Avalonia.Xaml.Behaviors` package is an option only if it publishes cleanly under AOT; otherwise hand-rolled attached properties in a `FlyerFlipper.UI/Behaviors` folder.
  - **Testing:** behaviors become unit-testable in isolation with Avalonia.Headless; the existing headless UI tests (keyboard, mouse, dialogs) should pass unchanged as the regression net.
- **Stop saving derived option properties.** *(Noticed in Slice 18b, 2026-12-11. Done 2026-12-26, as a small fix after Slice 22.)* `ChannelMapOptions.HasEffect`, `RotateOptions.HasEffect` / `SwapsDimensions` and `WarpOptions.HasEffect` are computed, but the serializer writes them into each step's options (they are ignored on read). Marking them `[JsonIgnore]`, as Slice 18b did for the new `FlipOptions.HasEffect`, would drop them from `settings.json`.

---

## Verification

**Per slice (all steps required before the next slice begins):**
1. `dotnet build -c Release` clean.
2. `dotnet publish -c Release -r win-x64 --self-contained` with `<PublishAot>true</PublishAot>` — no AOT warnings.
3. New unit tests pass (`dotnet test`).
4. **Manual developer verification (STOP gate).** I hand off; the user builds and runs the slice themselves, exercises the new behavior, reviews the code and design as it stands, and explicitly approves. I do not begin the next slice until this approval is given.

**At MVP:**
- All per-slice steps above on Windows for the final slice.
- `dotnet publish -c Release -r linux-x64` AOT publish.
- Smoke test on Linux (WSL2 — decision 17).
- Full test suite green.
- **Final manual developer verification.** User exercises the whole MVP flow end-to-end and formally accepts MVP.
