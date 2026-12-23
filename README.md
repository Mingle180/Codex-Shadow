<p align="center">
  <a href="https://mingle180.github.io/Codex-Shadow/"><picture><source media="(prefers-reduced-motion: reduce)" srcset="docs/art/cover.png"><img src="docs/art/cover.gif" alt="Codex Shadow — 17 Windows cursors with a tilting arrow" width="100%"></picture></a>
</p>

<p align="center">
  <strong>English</strong> &nbsp; / &nbsp; <a href="README.zh-CN.md">简体中文</a> &nbsp;&nbsp; · &nbsp;&nbsp; <a href="https://mingle180.github.io/Codex-Shadow/">Try it in your browser ↗</a> &nbsp;&nbsp; · &nbsp;&nbsp; <a href="https://github.com/Mingle180/Codex-Shadow/releases/latest">Release notes</a>
</p>

**Codex Shadow** is a set of 17 Windows cursors drawn in black with a white outline and a soft shadow. The link pointer is a hollow ring, so you can see exactly what you're about to click.

**CodexTilt** adds optional motion. Move sideways and the arrow leans with you. Hold the primary button and it leans **6° left until you release**. The tip stays on the click point.

<p align="center">
  <a href="https://github.com/Mingle180/Codex-Shadow/releases/latest/download/Codex-Shadow-Windows-x64.zip"><strong>↓ Download for Windows x64</strong></a>
  &nbsp;&nbsp; · &nbsp;&nbsp;
  <a href="https://github.com/Mingle180/Codex-Shadow/releases/latest/download/Codex-Shadow-Cursors.zip">Cursors only</a>
  &nbsp;&nbsp; · &nbsp;&nbsp;
  <a href="https://github.com/Mingle180/Codex-Shadow/releases/latest/download/SHA256SUMS.txt">SHA-256</a>
</p>

## Get started

1. **Extract the Windows ZIP** to a folder you plan to keep. Leave `Setup.exe`, `CodexTilt.exe` and `cursors` together.
2. **Open `Setup.exe`** and select **Apply cursors**. It saves your previous pointers for this Windows account.
3. **For motion, open `CodexTilt.exe`**. Try moving left and right over an empty area of the desktop. Press, hold and release to see the second effect.

The Windows build targets **Windows 10 and 11 x64** with .NET Framework 4.8. The binaries are unsigned. No administrator access is required. The setup and tray menus use Simplified Chinese on Chinese-language systems and English elsewhere.

## All 17 cursors

[![All pointer roles on light and dark backgrounds, including the link ring and compact text cursor](docs/art/gallery.png)](https://mingle180.github.io/Codex-Shadow/#gallery)

[Open the gallery](https://mingle180.github.io/Codex-Shadow/#gallery) to switch backgrounds, preview the two animated cursors or save individual PNGs. The set includes 15 static `.cur` files and two 18-frame `.ani` files. Each file contains multiple sizes.

## Tune the motion

| Tray control | Action |
| --- | --- |
| Click the arrow icon | Pause or resume motion |
| **Maximum tilt** | Choose 12°, 20° (default) or 26° |
| **Lean left while pressed** | Toggle the 6° press effect independently |
| **Exit and reset tilt** | Stop the app and keep the cursor theme |

Only **Normal Select** tilts. A held press takes priority over movement, including during drags that keep the normal arrow. The arrow eases back over about 120 ms after release. Text, links, resize handles and application-drawn cursors keep their own behavior.

The helper reads the current pointer and primary button state locally. It swaps pre-rendered arrow frames when the angle changes. It doesn't reposition the pointer, install input hooks, save movement history or use the network.

<details>
<summary><strong>Use the cursors without running an app</strong></summary>

Extract the [cursors-only ZIP](https://github.com/Mingle180/Codex-Shadow/releases/latest/download/Codex-Shadow-Cursors.zip) to a permanent folder. Press **Win + R**, enter `main.cpl` and open **Pointers**. Choose a role, click **Browse** and select the matching numbered file. Save the scheme with **Save As**. The numbered files follow the Windows list order. The `Hand` file is the link ring.

</details>

<details>
<summary><strong>Start at sign-in or restore the previous scheme</strong></summary>

Startup is opt-in. Press **Win + R**, enter `shell:startup` and add a shortcut to `CodexTilt.exe`. Append `--limit=26` or `--limit=12` to its target to start at a different angle. Remove the shortcut to stop launching at sign-in.

To restore, exit CodexTilt and choose **Restore previous** in `Setup.exe`. Setup keeps the installed files and the backup for your account under `%LOCALAPPDATA%\CodexShadow`. After restoration you can remove that folder and the extracted ZIP contents. For a manual installation, reselect your previous scheme in Mouse Properties first.

</details>

## Build and license

[Build and test from source](CONTRIBUTING.md) · [Report an issue](https://github.com/Mingle180/Codex-Shadow/issues) · [MIT license](LICENSE)

The code and cursor artwork are licensed under MIT. The website's Geist fonts have their own [SIL Open Font License](docs/fonts/LICENSE.txt).

An independent project by [Mingle180](https://github.com/Mingle180), inspired by the cursor in Codex. No affiliation with OpenAI.
