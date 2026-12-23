<p align="center">
  <a href="https://mingle180.github.io/Codex-Shadow/"><picture><source media="(prefers-reduced-motion: reduce)" srcset="docs/art/cover.png"><img src="docs/art/cover.gif" alt="Codex Shadow — 17 Windows cursors with a tilting arrow" width="100%"></picture></a>
</p>

<p align="center">
  <strong>English</strong> &nbsp; / &nbsp; <a href="README.zh-CN.md">简体中文</a> &nbsp;&nbsp; · &nbsp;&nbsp; <a href="https://mingle180.github.io/Codex-Shadow/">Try it in your browser ↗</a> &nbsp;&nbsp; · &nbsp;&nbsp; <a href="https://github.com/Mingle180/Codex-Shadow/releases/latest">Release notes</a>
</p>

**Codex Shadow** includes 17 monochrome Windows cursors with white outlines and soft shadows. The link cursor is a hollow ring that keeps the click target visible.

The Normal Select arrow comes in two sizes. **Large** is the default, with 25% more width and height than **Small**, the original arrow from version 1.1. Changing the size leaves the other 16 cursors untouched.

With **CodexTilt** enabled, the arrow tilts according to the direction and speed of horizontal movement. It holds a 6° left tilt while the primary mouse button is pressed and returns smoothly on release. The tip stays on the click point.

<p align="center">
  <a href="https://github.com/Mingle180/Codex-Shadow/releases/latest/download/Codex-Shadow-Windows-x64.zip"><strong>↓ Download for Windows x64</strong></a>
  &nbsp;&nbsp; · &nbsp;&nbsp;
  <a href="https://github.com/Mingle180/Codex-Shadow/releases/latest/download/Codex-Shadow-Cursors.zip">Cursors only</a>
  &nbsp;&nbsp; · &nbsp;&nbsp;
  <a href="https://github.com/Mingle180/Codex-Shadow/releases/latest/download/SHA256SUMS.txt">SHA-256</a>
</p>

> [!NOTE]
> **Code signing**
>
> The Windows executables in this release, `Setup.exe` and `CodexTilt.exe`, are not digitally signed. Download the ZIP from [GitHub Releases](https://github.com/Mingle180/Codex-Shadow/releases/latest) and verify its integrity against [SHA256SUMS.txt](https://github.com/Mingle180/Codex-Shadow/releases/latest/download/SHA256SUMS.txt). A matching SHA-256 hash does not establish the publisher’s identity.

## Get started

1. **Extract the Windows ZIP** to a folder you plan to keep. Leave `Setup.exe`, `CodexTilt.exe` and `cursors` together.
2. **Open `Setup.exe`** and choose **Large** (default) or **Small**, then select **Apply cursors**. Setup saves the previous pointers for this Windows account.
3. **Open `CodexTilt.exe`** to enable motion. Right-click its tray icon and select **Normal arrow size** to switch sizes. Windows retains your choice after you exit the app or restart your PC.

The Windows build targets **Windows 10 and 11 x64** with .NET Framework 4.8. No administrator access is required. The setup and tray menus use Simplified Chinese on Chinese-language systems and English elsewhere.

## All 17 cursors

[![All pointer roles on light and dark backgrounds, including the link ring and compact text cursor](docs/art/gallery.png)](https://mingle180.github.io/Codex-Shadow/#gallery)

[Open the gallery](https://mingle180.github.io/Codex-Shadow/#gallery) to switch backgrounds, preview the two animated cursors or save individual PNGs. The size buttons in the demo also change the normal arrow in the gallery and its PNG download.

The 17 roles use 18 files because the two normal arrows have separate files. The set includes 16 static `.cur` files and two 18-frame `.ani` files. Each file contains multiple resolutions.

## Tray settings

| Tray control | Action |
| --- | --- |
| Click the arrow icon | Pause or resume motion |
| **Normal arrow size** | Switch between Large (default) and Small, even when motion is paused |
| **Maximum tilt** | Choose 12°, 20° (default) or 26° |
| **Lean left while pressed** | Toggle the 6° press effect independently |
| **Exit and reset tilt** | Stop the app and keep the cursor theme |

Only **Normal Select** tilts. A held press takes priority over movement, including during drags that keep the normal arrow. The arrow eases back over about 120 ms after release. Text, links, resize handles and application-drawn cursors keep their own behavior.

The helper reads the current pointer and primary button state locally. It swaps pre-rendered arrow frames when the angle changes. It doesn't reposition the pointer, install input hooks, save movement history or use the network.

<details>
<summary><strong>Use the cursors without running an app</strong></summary>

Extract the [cursors-only ZIP](https://github.com/Mingle180/Codex-Shadow/releases/latest/download/Codex-Shadow-Cursors.zip) to a permanent folder. Press **Win + R**, enter `main.cpl` and open **Pointers**. Choose a role, click **Browse** and select the matching numbered file. For **Normal Select**, use either `01-Arrow-Large.cur` (default) or `01-Arrow-Small.cur` (original). Save the scheme with **Save As**. The numbered files follow the Windows list order. The `Hand` file is the link ring.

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
