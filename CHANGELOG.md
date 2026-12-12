# Changelog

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
