# 讲解鼠 · Jiangjieshu

一只会咧嘴笑、摇尾巴、拍手和跳舞的 Codex 桌面宠物。全身版从三段共 513 帧的动图中选取动作，组合成 9 组动画，共 57 个有效帧位。

**[下载全身版宠物包](./jiangjieshu.zip?raw=true)**　·　[观看 28.8 秒动作视频](./docs/showcase.mp4?raw=true)　·　[下载上一版](https://github.com/fluonia/jiangjieshu/raw/cd0d8946f93d611e7c724595cb774215febf3fb1/jiangjieshu.zip)

![讲解鼠的九种动作同屏预览](./docs/actions.gif)

## 安装到 Codex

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

## 动作与规格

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

### 仅制作宠物包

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
