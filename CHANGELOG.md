# Changelog

## 1.3.0 — Apple sheet

A proper Apple-style sheet: system-grey grouped background, white
inset groups with hairlines, native segmented control and switch,
pill buttons, translucent material footer and one sober accent
(system blue). No garish colours, no gradients. See
`docs/design-system.md`.

### Changed
- Every window (Convert, Compress, Resize, Inspect, batch/progress,
  empty/error/success states) and the installer share the same
  grouped-sheet language, light and dark following Windows.
- 28px bold titles, 15px body, uppercase section labels, file group
  with a 56px photo thumbnail.
- Apple behaviour (apple-design skill by Emil Kowalski, MIT): real
  interruptible springs, feedback on pointer-down, sliding segmented
  indicator, physical switch, slider with rubber-band ends, gentle
  window entrance, reduced motion respected.
- Liquid glass footer bar (app and installer) that costs almost
  nothing: translucent fill, specular top edge and a layered static
  shadow drawn as plain rounded rects. No backdrop blur, no
  DropShadowEffect re-rendering on every press. See
  `docs/design-system.md` for what was deliberately not used.

### Fixed
- Closing the installer (Esc or the X) during an install killed it
  halfway through copying files. It now refuses until it finishes.
- The segmented pill slid outside its track for custom values
  (Compress quality between presets, Resize without quick scale).
  It now hides when nothing is selected, and it animates again in
  Convert/Compress instead of snapping.
- Dragging the quality slider queued a full size-estimate encode per
  tick. Estimates are now truly debounced: only the final value is
  computed.
- Cancelling a batch and then closing could leave the window
  impossible to close. "Back" after failures now retries only the
  files that failed, and a finished batch no longer says "Cancelled".
- Inspect could be closed or navigated mid-strip/copy; Enter/Esc in
  a text field could start or abort the operation; the switch knob
  and slider thumb could stay deformed after a cancelled press.
- Windows light/dark flips now update the installer live too, and
  the switch track, focus ring and glass bar follow the theme.
- The PNG size estimate in Convert promised a quantized size while
  the real conversion is lossless. Estimates now encode exactly the
  way the real operation does.

## 1.2.0 — quality pass

### Fixed
- The app did not compile from source (`FolderBrowserDialog` without a
  WinForms reference). Replaced with the modern Windows folder picker.
- "Done"/"Close" buttons re-ran the operation before closing (handler
  accumulation). All windows now use a single state machine.
- Compressing BMP/ICO/TIFF could produce a file whose content did not
  match its extension (e.g. JPEG bytes in a `.bmp`). Output format is now
  always the real format, verified by signature before saving.
- PNG "compression" did nothing; it now quantizes to an indexed palette
  below 95% quality.
- Compress retry reused a temp path opened with `CreateNew` and crashed.
- Target-size compression created and deleted candidate files in the
  user's folder and could silently miss the limit; it now searches in
  temp files and fails honestly when the limit is unreachable.
- Inspect could strip metadata from the previous file after a load error.
- Escape/closing during a batch killed the process mid-file; closing now
  cancels cleanly between files.
- One bad file aborted the whole batch and hid the successes.
- Installer ignored its own integration checkboxes, failed on reinstall
  (zip extraction without overwrite), uninstalled the default folder even
  for custom installs, and its Finish button restarted the install.
- Shell extension icon pointed at a non-existent DLL resource; huge
  selections overflowed the command line; enumerator Clone lost position.
- Renamed/corrupt files were trusted by extension; signatures are truth.
- EXIF orientation was ignored (sideways phone photos) and GPS data was
  claimed in the UI but never parsed. Both work now.
- Resize file names lied about the output size after Fit/swap/upscale.
- `cwebp`/`dwebp` timeouts were ignored and could hang or crash.

### Added
- Apple-inspired UI across all windows and the installer: pill buttons,
  soft cards, segmented controls, switches, thumbnails, live light/dark,
  visible keyboard focus, full keyboard operation.
- Real per-file progress with cancellation and partial-success reports.
- Honest size estimates from actually encoding the first image.
- Headless CLI mode with exit codes for scripts and automation.
- Remembered choices per action, drag & drop onto any window, copy image
  to clipboard, GPS privacy warning in Inspect.
- Generated app icon, real Windows CI with engine/COM/CLI tests.

### Repo
- Proper README, `.gitignore`, changelog, version 1.2.0 everywhere,
  `veqlo.com` → `veqlo.me`, dead WinForms UI and stray test files removed,
  fake "simulated" test scripts replaced with tests of the real binary.
