# 讲解鼠 · Jiangjieshu

会摆尾、拍手，还会跳一整段舞的讲解鼠。Windows 独立版可以在退出 Codex 后继续陪你，原来的 Codex 小精灵也可以单独使用。

**[下载 Windows 桌宠 1.0](./Jiangjieshu-Windows.zip?raw=true)**　·　[下载 Codex 小精灵](./jiangjieshu.zip?raw=true)　·　[九种动作视频](./docs/showcase.mp4?raw=true)

## Windows 独立桌宠

1. 下载并解压 `Jiangjieshu-Windows.zip`。
2. 双击 **`Jiangjieshu.exe`**。讲解鼠第一次会出现在主屏幕右下角。
3. 右键点它，选「跳支舞」试试。独立版内置 9 组日常动作和一段 120 帧、9.6 秒的连续舞蹈。

<p align="center">
  <img src="./desktop/dance-preview.gif" width="192" alt="讲解鼠的连续舞步">
  <img src="./desktop/panel.png" width="306" alt="讲解鼠右键控制面板">
</p>

| 想做什么 | 怎么操作 |
| --- | --- |
| 打招呼、跳跃 | 单击、双击讲解鼠 |
| 换位置、调大小 | 按住拖动、滚动鼠标滚轮。可选 65% 到 160% 五档 |
| 选择动作或暂停 | 右键讲解鼠或任务栏通知区的鼠头图标 |
| 不挡住工作 | 在面板中关闭自由走动或置顶，也能切换气泡和鼠标穿透 |
| 找回、取消穿透 | 左键点通知区的鼠头图标，或再次双击 EXE，讲解鼠会回到当前屏幕右下角 |
| 结束程序 | 面板中选「退出」。「隐藏」会保留托盘图标 |

适用于 Windows 10 / 11 和 .NET Framework 4.8。动画已嵌入程序，运行无需 Python、管理员权限或网络。当前发布包没有数字签名。程序不会自行添加开机启动项。

偏好保存在 `%LOCALAPPDATA%\Jiangjieshu\desktop.ini`。退出后移除此文件即可恢复默认值。独立版和 Codex 小精灵可同时运行，若只想看到一只，请关闭其中一个。

### 校验 Windows 1.0 下载包

```powershell
Get-FileHash -Algorithm SHA256 ./Jiangjieshu-Windows.zip
```

此仓库中发布的 ZIP 的 SHA-256 为 `5D163EA854D4186DDFEA27493C6DFB3CB062F0614CB26C628FC8C89F52C80339`。自行编译或重新压缩后的哈希值可能不同。

## 安装到 Codex

[下载全身版宠物包](./jiangjieshu.zip?raw=true)　·　[下载上一版](https://github.com/fluonia/jiangjieshu/raw/cd0d8946f93d611e7c724595cb774215febf3fb1/jiangjieshu.zip)

适用于支持本地自定义宠物的 Codex 桌面版本。已在 Windows 上验证文件结构和构建流程。

1. 下载并解压 `jiangjieshu.zip`，得到 `xiaoya` 文件夹。
2. 把整个文件夹放进 `%USERPROFILE%\.codex\pets\`。如果你设置了 `CODEX_HOME`，请使用该目录下的 `pets`。已有同名宠物时请先备份。
3. 重新打开 Codex，在宠物选择界面选择「讲解鼠」并开启显示。若当前版本没有本地宠物入口，可先使用仓库内的离线预览。

正确的目录结构如下。内部 ID 沿用早期的 `xiaoya`，显示名是「讲解鼠」。

```text
.codex/
└── pets/
    └── xiaoya/
        ├── pet.json
        └── spritesheet.png
```

想看实际帧序列，可以下载完整仓库并解压，双击 [preview.html](./preview.html)。可以选动作、调速、暂停和逐帧查看。预览不依赖网络。展示视频另加了布景、横向移动和配乐，安装包中只包含宠物本体。

## Codex 动作与规格

![讲解鼠的九种动作同屏预览](./docs/actions.gif)

图集为透明 PNG，1536 × 1872 像素，8 列 9 行。每格 192 × 208 像素，各行从左向右播放，其余 15 格透明。

| 行号（从 0 开始） | 动作 | 帧位 |
| --- | --- | ---: |
| 0 | 待机 · 咧嘴摆尾 | 6 |
| 1 | 向右移动 · 交叉舞步 | 8 |
| 2 | 向左移动 · 镜像舞步 | 8 |
| 3 | 挥手 · 举手招呼 | 4 |
| 4 | 跳跃 · 提膝起跳 | 5 |
| 5 | 失败 · 低头捂脸 | 8 |
| 6 | 等待 · 摊开双手 | 6 |
| 7 | 工作中 · 拍手打节拍 | 6 |
| 8 | 检查 · 竖指讲解 | 6 |

这套九行图集没有额外的视线方向帧。部分原始帧在脚尖处收边，放大后可以看到原动图的颗粒和轮廓。近景动作沿用全身动图里的站姿，保证切换时脚底高度一致。

| 制作素材 | 尺寸 | 帧数 | 用途 |
| --- | --- | ---: | --- |
| [拍手](./assets/clap.gif) | 240 × 320 | 167 | 拍手、捂脸 |
| [讲解](./assets/talk.gif) | 240 × 240 | 226 | 摊手、指点 |
| [舞步](./assets/dance.gif) | 320 × 424 | 120 | 摆尾、移动、招手、起跳与站姿 |

仓库保留了[上一版的原动图](./assets/source.gif)，当前构建只读取表中三份素材。

## 从源码构建

以下命令都从仓库根目录执行。脚本只在 `build/` 生成文件，不会安装宠物、修改 Codex 配置或访问账号。

### 编译 Windows 桌宠

在 Windows、PowerShell 7.2 以上及 .NET Framework 4.8 环境中运行。脚本使用系统的 C# 编译器、WPF 和 Windows Forms，无需还原 NuGet 依赖。

```powershell
pwsh -NoProfile -File ./desktop/build.ps1 -Test
```

脚本从现有图集和 `assets/dance.gif` 生成内嵌资源，输出 `build/windows/Jiangjieshu.exe` 及 `build/windows/Jiangjieshu-Windows.zip`。加上 `-Test` 会执行离线自检并生成面板预览，测试不写用户偏好。详见 [窗口与托盘](./desktop/Program.cs)、[动作与位置](./desktop/Motion.cs)、[控制面板](./desktop/Panel.cs) 和 [自检](./desktop/Tests.cs)。

### 仅制作 Codex 宠物包

使用 Windows 和 PowerShell 7.2 或更高版本，无需 Python。

```powershell
pwsh -File ./scripts/build.ps1
```

输出为 `build/jiangjieshu.zip` 和 `build/xiaoya/`。帧序列、比例和跳跃位移位于 [build.ps1](./scripts/build.ps1)。[Matte.cs](./scripts/Matte.cs) 根据三张 GIF 的调色板分别提取主体，[Underlay.cs](./scripts/Underlay.cs) 将近景动作对齐到站姿。更换素材时需要调整参数。

### 制作视频与配乐

还需要 Python 3.12、带 libx264 和 AAC 编码器的 FFmpeg，以及 Windows 中文字体。脚本优先使用思源宋体 Heavy 和思源黑体，缺失时会尝试微软雅黑或黑体。不同字体或编码器版本可能影响输出。

```powershell
python -m venv .venv
./.venv/Scripts/python.exe -m pip install -r requirements.txt
./scripts/video.ps1 -Python ./.venv/Scripts/python.exe -FFmpeg ffmpeg
```

视频输出在 `build/showcase.mp4`，格式为 1080 × 1350、30 fps、H.264 + AAC。可把 `-FFmpeg` 的值改成可执行文件的完整路径。

- [show.py](./scripts/show.py) 按各行动作时长合成画面，并检查 57 个帧位是否全部展示。
- [score.py](./scripts/score.py) 用 NumPy 合成 100 BPM 的配乐。[chapters.txt](./scripts/chapters.txt) 保存片头、动作和片尾的时间点。

### 验证

```powershell
./.venv/Scripts/python.exe -m unittest discover -s tests -v
```

七项测试覆盖三份源图、宠物信息、图集帧位、四边留白、左右镜像与起跳落地、打包内容及逐像素重建结果。重建测试需要先运行构建脚本。

## 许可

代码与文档使用 [MIT 许可证](./LICENSE)。原始 GIF、宠物形象和展示成片的使用范围见 [素材说明](./NOTICE.md)。本项目为社区作品。
