<p align="center">
  <a href="https://mingle180.github.io/Codex-Shadow/zh/"><picture><source media="(prefers-reduced-motion: reduce)" srcset="docs/art/cover.png"><img src="docs/art/cover.gif" alt="Codex Shadow，17 款 Windows 光标和可选的箭头倾斜效果" width="100%"></picture></a>
</p>

<p align="center">
  <a href="README.md">English</a> &nbsp; / &nbsp; <strong>简体中文</strong> &nbsp;&nbsp; · &nbsp;&nbsp; <a href="https://mingle180.github.io/Codex-Shadow/zh/">在线体验 ↗</a> &nbsp;&nbsp; · &nbsp;&nbsp; <a href="https://github.com/Mingle180/Codex-Shadow/releases/latest">版本说明</a>
</p>

**Codex Shadow** 为 Windows 的 17 种指针状态提供统一的黑白光标，采用白色描边和柔和阴影。链接指针采用空心圆环，点击位置位于圆心。

「正常选择」箭头提供**大号**和**小号**两种尺寸。大号为默认选项，宽度和高度均比小号增加 25%。小号沿用 1.1 版的原始尺寸。切换大小仅影响正常箭头，其余 16 种光标保持不变。

启用 **CodexTilt** 后，箭头会根据鼠标的水平移动方向和速度调整倾角。按住鼠标主键时，箭头保持左倾 6°，松开后平滑回正。旋转中心始终位于箭尖。

<p align="center">
  <a href="https://github.com/Mingle180/Codex-Shadow/releases/latest/download/Codex-Shadow-Windows-x64.zip"><strong>↓ 下载 Windows x64 完整版</strong></a>
  &nbsp;&nbsp; · &nbsp;&nbsp;
  <a href="https://github.com/Mingle180/Codex-Shadow/releases/latest/download/Codex-Shadow-Cursors.zip">仅下载光标</a>
  &nbsp;&nbsp; · &nbsp;&nbsp;
  <a href="https://github.com/Mingle180/Codex-Shadow/releases/latest/download/SHA256SUMS.txt">SHA-256 校验值</a>
</p>

> [!NOTE]
> **数字签名说明**
>
> 本版本中的 Windows 可执行文件 `Setup.exe` 和 `CodexTilt.exe` 均未进行数字签名。请从 [GitHub Releases](https://github.com/Mingle180/Codex-Shadow/releases/latest) 下载压缩包，并对照 [SHA256SUMS.txt](https://github.com/Mingle180/Codex-Shadow/releases/latest/download/SHA256SUMS.txt) 核验文件完整性。SHA-256 校验值无法验证发布者身份。

## 开始使用

1. **完整解压**到准备长期使用的目录，将 `Setup.exe`、`CodexTilt.exe` 和 `cursors` 文件夹放在一起。
2. **打开 `Setup.exe`**，选择「大号」（默认）或「小号」，再点击「应用光标」。程序会先备份当前账户的原指针方案。
3. **按需启动 `CodexTilt.exe`**。右击托盘图标，选择「正常选择箭头大小」即可切换尺寸。退出程序或重启电脑后，Windows 会保留所选尺寸。

适用于 **Windows 10 和 11 x64**，需要 .NET Framework 4.8。安装和使用均无需管理员权限。中文系统显示简体中文界面，其他系统默认显示英文。

## 全套光标

[![深浅背景下的 17 种光标，包括链接圆环和小号文本光标](docs/art/gallery-zh.png)](https://mingle180.github.io/Codex-Shadow/zh/#gallery)

在[在线图鉴](https://mingle180.github.io/Codex-Shadow/zh/#gallery)中可以切换深浅背景、查看两种动态光标，或单独保存透明 PNG。演示区的大小按钮会同步切换图鉴中的正常箭头及对应的 PNG。

两种尺寸的正常箭头各有独立文件，因此 17 种指针状态共对应 18 个文件，包括 16 个静态 `.cur` 文件和 2 个 18 帧动态 `.ani` 文件。每个文件均内置多档分辨率。

## 托盘设置

| 托盘操作 | 效果 |
| --- | --- |
| 单击箭头图标 | 暂停或恢复倾斜 |
| 正常选择箭头大小 | 大号（默认）或小号，暂停倾斜时也可切换 |
| 最大倾角 | 轻微 12°、标准 20°（默认）、明显 26° |
| 按住时左倾 | 单独开关 6° 的按压反馈 |
| 退出并还原箭头 | 结束程序，保留静态光标方案 |

只有「正常选择」箭头会倾斜。按住主键时优先保持左倾，拖动过程中只要仍显示正常箭头，就会保持这个角度。松开后约 0.12 秒回正。文本、链接、调整大小和应用自行绘制的指针不受影响。

程序在本机读取当前指针和主键按压状态，角度变化时才切换预先绘制的图案。它不改变鼠标位置，不安装输入钩子，不保存移动轨迹，也不联网。

<details>
<summary><strong>不运行程序，手动安装光标</strong></summary>

把[纯光标包](https://github.com/Mingle180/Codex-Shadow/releases/latest/download/Codex-Shadow-Cursors.zip)解压到固定目录。按 **Win + R**，输入 `main.cpl`，打开「指针」选项卡。选中要替换的角色，点击「浏览」，选择对应编号的文件。「正常选择」使用 `01-Arrow-Large.cur`（默认大号）或 `01-Arrow-Small.cur`（原版小号），二选一即可。完成后可通过「另存为」保存方案。文件按 Windows 指针列表顺序编号，其中 `Hand` 是链接圆环。

</details>

<details>
<summary><strong>登录自动启动与恢复原方案</strong></summary>

发行版默认不自启。按 **Win + R**，输入 `shell:startup`，将 `CodexTilt.exe` 的快捷方式放入该目录。在快捷方式的目标路径后加一个空格，再加 `--limit=26` 或 `--limit=12` 可改变启动档位。移除快捷方式即可取消自启。

如需恢复，先从托盘退出 CodexTilt，重新打开 `Setup.exe`，点击「恢复原方案」。安装器把当前用户的光标文件和备份存放在 `%LOCALAPPDATA%\CodexShadow`。恢复成功后可移除该目录和先前的解压目录。手动安装的用户请先在鼠标属性中选回原方案。

</details>

## 源码和许可证

[构建与测试](CONTRIBUTING.md) · [反馈问题](https://github.com/Mingle180/Codex-Shadow/issues) · [MIT 许可证](LICENSE)

代码和光标图案均采用 MIT 许可证。网站使用的 Geist 字体另遵循 [SIL Open Font License](docs/fonts/LICENSE.txt)。

本项目由 [Mingle180](https://github.com/Mingle180) 独立制作，灵感来自 Codex 的鼠标指针，与 OpenAI 无隶属关系。
