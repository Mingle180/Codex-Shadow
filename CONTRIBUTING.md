# Build Codex Shadow

The Windows apps, cursor artwork and static site have separate build paths. The repository includes the finished cursors and the data needed to compile both apps, so you can work on the Windows code offline.

## Windows apps

Use an x64 Windows 10 or 11 machine with .NET Framework 4.8 and PowerShell. From the repository root, run

```powershell
.\build.ps1 -Test
.\tools\package.ps1
```

The first command compiles `build/Setup.exe` and `build/CodexTilt.exe` with the system C# compiler. It also runs two test suites. The second command produces the release ZIPs and `SHA256SUMS.txt` in `dist/`. The packaging script checks each archive entry against its source. The Windows executables in the current release are not digitally signed.

- **Setup** writes the 17 roles for the current user and saves a copy of the previous settings in `%LOCALAPPDATA%\CodexShadow\Previous.json`. The tests use a memory-backed profile and a temporary directory. They cover missing values, empty strings, environment variables, partial writes, refresh errors, duplicate installation, upgrades from 1.1 and 1.2, size switching and rollback. Both sizes share one backup. The initial selection is Large. Changing sizes updates all six matching slots in the active and saved scheme. Only the six recognized pairs are eligible for replacement. Custom files are left alone.
- **CodexTilt** reads the visible pointer and polls the physical button mapped to primary. It never sets the pointer position. The normal arrow uses a damped spring and an independent press transition. The worker resets velocity during a press and cancels pending motion when another pointer takes over.
- **Motion tests** include repeated native cursor reads, all 1,060 tilt frames across both arrow sizes, fixed hotspots, identical neutral pixels, low and high movement speeds, a long press, a drag, rapid re-press and release. Run these tests in an interactive Windows session. The default tests do not switch system pointers.

To switch all installed arrow cursors from a terminal, run `CodexTilt.exe --size=large` or `CodexTilt.exe --size=small`. These commands also work while CodexTilt is paused or closed. They require a matching Codex Shadow arrow.

To benchmark live frame swaps, install the matching arrow, exit any running copy of CodexTilt, then run `.\build\MotionTests.exe --live`. The arrow will visibly rotate during this optional test.

## Artwork

Use Node.js 20.9 or newer. The checked-in artwork was rendered on Windows x64. From the root, run

```sh
npm ci --ignore-scripts
npm run art
npm test
```

The renderer writes into `build/art/`. The tests compare the new files with the shipped copies, verify the ring's transparent center, check each CUR hotspot and mask size, parse all three animated files and decompress both tilt tables. Each animated file contains 18 frames at five resolutions. The 20 static files contain ten resolutions each. The six paired roles share the same vector arrow. Large scales it by 1.25 before rasterization. Badge offsets are adjusted independently. The full package uses 23 unique files, while the cursors-only ZIP contains two complete folders of 17 files.

- `art/art.cjs` holds the vector paths, shadows and hotspot coordinates.
- `art/compile.cjs` encodes 32-bit cursor bitmaps and the Windows animation container.
- `art/tilt.cjs` rotates the arrow about its tip, keeps the shadow below it and generates the tray icon.

When changing the art deliberately, review the output before copying the new Windows files into `cursors/` and the matching `frames.bin`, `frames-small.bin` and `tray.ico` into `src/assets/`. `build.ps1` generates the hash manifest from the 23 cursor files. The test suite pins the original Small file by SHA-256. When shipping incompatible artwork, update the installer cache path in `src/Scheme.cs` and `src/Arrows.cs` together.

## Website and README

Run `npm run gallery` after rendering the artwork to update the transparent previews, animation strips and both setup illustrations. Run `node tools/site.cjs` to regenerate the English and Chinese pages and the cursor CSS. Edit the source template for copy changes. Serve `docs/` as a static folder for testing.

The optional README artwork generator uses the TTFs in the `dist/fonts` directory of the `geist` 1.10.0 package. Point `TYPE_DIR` at that directory. The Chinese gallery uses Microsoft YaHei on Windows. To rebuild the animated cover with FFmpeg, run

```sh
node tools/cover.cjs --animate
ffmpeg -framerate 25 -i "build/motion/%03d.png" -filter_complex "[0:v]split[s0][s1];[s0]palettegen=stats_mode=full:max_colors=256:reserve_transparent=1[p];[s1][p]paletteuse=dither=none:diff_mode=rectangle" -loop 0 docs/art/cover.gif
```

The site loads its fonts locally. The two Geist webfonts are distributed under the [SIL Open Font License](docs/fonts/LICENSE.txt). Application code, cursor art and the project's original documentation are [MIT licensed](LICENSE).

## Reporting issues

Include your Windows version, display scaling, cursor size, application, active pointer role and whether tilt was enabled. For a press issue, mention whether your primary button is swapped. Please omit private paths and screenshots containing personal data.
