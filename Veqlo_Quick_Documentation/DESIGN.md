# Veqlo Quick — Design Direction

## 1. Product experience

Veqlo Quick should feel like a small, native Windows utility that appears only when requested. It is not the Veqlo marketing website placed inside a window.

The product has two distinct surfaces:

1. **Windows File Explorer context menu:** the entry point to available actions.
2. **Quick Mini UI:** a compact focused window shown only after the user chooses an action such as Convert.

The separate Veqlo Control Center is for future account and global settings. It must not interrupt the quick file-action workflow.

## 2. Context-menu hierarchy

The user-facing structure is:

- Veqlo Quick
  - Convert
  - Compress
  - Resize
  - Inspect details

All four actions are fully implemented and functional. There are zero placeholder or nonfunctional actions.

The menu integrates into the modern Windows 11 context menu via a Sparse Package COM server (`IExplorerCommand`), without requiring the user to select "Show more options". A cascading submenu registry registration is also provided for Windows 10 and classic Explorer fallback.

## 3. Implemented Mini Action Dialogs (native-sheet UI, v1.3)

All dialogs are built with WPF, DWM immersive dark mode and rounded corners, and Lucide vector icons. Since v1.3 the visual system is a calm native sheet centralized in `src/app/WpfTheme.cs`: grouped inset lists on a grouped background, hairline separators, uppercase section headers, one Veqlo violet accent (#6C4EFF), a floating capsule action bar, segmented controls, iOS-metric switches, thumbnails, live light/dark following Windows, and visible keyboard focus. No Apple assets are used. Research and rationale: `docs/design-references.md`.

### A. Convert Window
- Compact file summary strip showing filename, detected format badge, pixel dimensions, and size.
- One segmented control with all 6 formats: **PNG**, **JPEG**, **WebP**, **BMP**, **TIFF**, **ICO**, plus a footer explaining the chosen format.
- Quality fidelity slider for lossy formats (JPEG/WebP) with live percentage readout.
- Alpha transparency preservation checkbox.
- Destination directory selector ("Same directory as source" or custom browse).
- Convert button with smooth progress animation.
- Success state displaying resulting filename and actions: **Open File**, **Show in Folder**, **Done**.

### B. Compress Window
- Displays current file size and target format.
- Quality presets: **Balanced (75%)**, **Maximum (50%)**, **Light (90%)**.
- Fine-tuning quality slider (15% – 95%).
- Live estimated savings readout.
- Optional **Target Max File Size ceiling (KB)** with binary search optimization.
- **Strip Metadata toggle** for privacy and extra byte reduction.
- Destination directory selector.
- Strict size reduction guarantee: output file size is strictly verified to be smaller than the original.
- Result card displaying: `Saved X% • Original Size → Compressed Size`.

### C. Resize Window
- Displays original dimensions (`W × H px`) and aspect ratio.
- Sizing modes: **Fit** (proportional contain within bounds), **Fill** (crop to exact dimensions), **Stretch** (exact width and height).
- Quick scale presets: **25%**, **50%**, **75%**, **Original (100%)**, **150%**, **200%**.
- Custom Width & Height input fields with real-time numeric validation.
- Interactive Aspect Ratio Lock button (`🔒 Locked` / `🔓 Free`) to prevent unintended distortion.
- **Auto-swap width and height** toggle for portrait orientation photos.
- **Prevent upscaling** toggle ("Do not enlarge if smaller than target").
- Destination directory selector.
- High-quality bicubic resampling interpolation.

### D. Inspect & Privacy Window (`VeqloQuick.exe inspect`)
- Displays technical image specifications: dimensions, aspect ratio, megapixels, color space, DPI, transparency.
- Full EXIF camera metadata: camera make/model, lens, exposure time, F-stop, ISO speed, focal length, date taken, GPS coordinates.
- Multi-file pager (`◀ 1 of N ▶`) when multiple files are inspected.
- **Copy Specs** action (copies clean text summary to clipboard).
- **Strip Metadata (Privacy Clean)** action (creates a pristine, metadata-free copy with no camera tracking or GPS location data).

### E. Setup & Uninstaller Window (`VeqloQuickSetup.exe`)
- Polished Fluent UI installer embedding the full application payload.
- Veqlo monogram logo and version badge.
- Custom installation directory picker with FolderBrowserDialog.
- Feature selection checkboxes.
- Animated progress bar and status updates.
- Success completion screen with "Finish" action.
- Full uninstallation support via `--uninstall`, `--silent`, or Windows Add/Remove Programs.

## 3. Convert interaction

### Step A — Invocation

The user right-clicks a JPG/JPEG in File Explorer and chooses:

`Veqlo Quick → Convert`

The selected file is passed to the action handler. Do not open a general file picker if the user has already selected a file.

### Step B — Inspection

Inspect the selected file locally. Determine the actual image format from the file content/decoder, not just the extension.

The mini UI should show:

- File name.
- Detected current format.
- A clear question: **“Which format?”**
- Only output formats that are genuinely supported for that input.

For the initial MVP, JPG/JPEG → PNG is the required path.

### Step C — Conversion

After the user chooses PNG:

- Start conversion locally.
- Show progress only if the operation takes long enough to justify it.
- Keep the interface responsive.
- Allow cancellation where safe.
- Do not upload the image or its contents.

### Step D — Completion

Show a concise success state with:

- “Converted successfully” (or equivalent).
- Output filename.
- An action to open the containing folder, if practical.
- A close/done action.

If the destination exists, do not overwrite it silently. Use a safe alternative filename or ask the user.

### Error states

Design clear messages for:

- Unsupported file type.
- File cannot be read.
- Corrupt or invalid image.
- No write permission.
- Destination name already exists.
- Conversion failed.
- User cancelled.

Avoid exposing raw exception messages to normal users.

## 4. Visual direction

The visual identity should be recognizably Veqlo but adapted to a Windows utility.

Desired qualities:

- Minimal.
- Calm and precise.
- Modern, but not flashy.
- Clear hierarchy.
- Compact without feeling cramped.
- Fast to understand at a glance.
- Native-feeling on Windows 11.

Do not simply reuse the landing page layout, giant centered headline, or marketing-page spacing. The product UI has a different job.

### Color and theme

Start with a restrained neutral palette that works in both light and dark themes. Use semantic colors only when they communicate status (success, warning, error). Respect Windows theme preferences where feasible.

Do not hard-code a light-only interface. Verify contrast and focus visibility in both themes.

### Typography and layout

- Use a clear system-friendly typeface.
- Keep labels short and descriptive.
- Use consistent spacing and alignment.
- Make the primary action visually obvious.
- Avoid unnecessary cards inside a tiny dialog.
- Avoid oversized branding that pushes the task below the fold.

### Icons

Use simple, consistent icons. Icons should clarify actions, not decorate every line. Do not use emoji as product UI icons.

## 5. Mobbin research

Mobbin is available to the design workflow. Use it before finalizing the mini UI.

Search for references involving:

- Desktop utility dialogs.
- File conversion and export flows.
- Format selection.
- Compact settings panels.
- Progress and completion feedback.
- Empty, error, and unsupported states.

For each useful reference, note the pattern being borrowed (for example: clear file summary, segmented format choice, concise progress feedback). Do not copy the exact screen, brand identity, illustrations, wording, or proprietary assets.

Prefer desktop references where available. If Mobbin examples are primarily mobile or web, extract only general interaction principles and validate the final design against Windows desktop conventions.

## 6. Accessibility and usability

- All controls must be keyboard accessible.
- Focus state must be visible.
- Use accessible names for icon-only controls.
- Support Windows display scaling and high-DPI monitors.
- Keep text readable at normal Windows scaling.
- Do not rely on color alone to communicate status.
- Ensure the window can be closed and cancelled predictably.
- Avoid blocking the entire desktop during conversion.

## 7. Motion and feedback

Use restrained transitions only if they improve clarity. Do not add animations that delay the action or consume resources.

Never fake progress. If conversion is effectively immediate, show a brief processing state only when needed and then the real result.

## 8. Design deliverables

Before implementation is considered visually complete, produce:

- A short Mobbin research note with links or reference names and the patterns observed.
- A mini UI design for the conversion selection state.
- A processing state, if needed.
- A success state.
- Error/unsupported states.
- Light and dark theme checks.
- A screenshot of the implemented UI at normal Windows scaling.

The final UI should be original Veqlo product design, not a clone of the Veqlo website or a Mobbin reference.

---

## 9. Implemented Visual System (v1.3)

- **Tokens** live in `WpfTheme.cs` (colors, radii, type scale) and every
  window/control consumes them; brushes mutate in place so a Windows
  light/dark flip updates open windows live.
- **Palette**: grouped background `#F2F2F7` with white groups (light)
  and black with `#1C1C1E` groups (dark); one Veqlo violet accent
  `#6C4EFF` (`#8B73FF` for dark-mode text/icons). Full token table in
  `docs/design-references.md`.
- **Controls**: capsule primary button in a floating action bar, quiet
  filled secondary, ghost text actions, segmented controls, iOS-metric
  switches (51×31), circular checkboxes, keyboard-operable slider,
  grouped list rows with hairlines. Content surfaces are flat; only
  the floating bar casts a shadow.
- **States**: options, real per-file progress with cancellation,
  completed (including partial success with per-file errors), and error
  with a way back. No fake progress anywhere.
- **Accessibility**: full keyboard operation, visible focus, automation
  names, Enter = primary action, Escape = cancel/close.
