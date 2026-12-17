# 小鸡毛 · 性格动作

| 动作 | 单次时长 | 动作细节 | 原始素材 |
| --- | ---: | --- | --- |
| A02 抬头期待 | 1.91 秒 | 视线先上移，口鼻和项圈跟着抬起，轻轻再抬一次 | [确认稿](keys/A02.png) · [图集](motion/A02-sheet.png) |
| A03 生气鼓脸 | 2.01 秒 | 抿嘴，眼角上挑，鼓起脸颊，慢慢消气 | [确认稿](keys/A03.png) · [图集](motion/A03-sheet.png) |
| B02 挥手招呼 | 1.83 秒 | 画面左侧的爪子抬到脸旁，挥两次后放下，另一侧不动 | [确认稿](keys/B02.png) · [图集](motion/B02-sheet.png) |
| B03 开心蹦跳 | 1.23 秒 | 微蹲后双臂抬起，脚底最高离地 9 像素，落地缓冲后笑一会儿 | [确认稿](keys/B03.png) · [图集](motion/B03-sheet.png) |
| C01 打哈欠 | 2.40 秒 | 眯眼，慢慢张嘴，停顿后合嘴再睁眼 | [确认稿](keys/C01.png) · [图集](motion/C01-sheet.png) |
| C02 偷睁一只眼 | 1.95 秒 | 从原睡姿睁开画面左侧的眼睛，瞥一眼再闭上 | [确认稿](keys/C02.png) · [图集](motion/C02-sheet.png) |

## 素材与复现

- 每个透明 PNG 图集为一行，单格 144×144，地面锚点 (72,130)。[播放清单](motion/animations.xml) 中的 `frames` 从 0 开始，同一姿势可以重复使用。`ms` 按播放顺序给出每一帧的毫秒数。在项目根目录运行 `./tools/build-assets.ps1` 会把这六组片段合并进运行时清单。
- 在项目根目录用 PowerShell 运行 `./tools/BuildPersonalityMotion.ps1`，通过 .NET Framework 编译[动画制图工具](../../tools/PersonalityMotion.cs)和[关键姿势工具](../../tools/PersonalityKeys.cs)。动画入口只读取 `keys` 中的确认稿，更新 `motion` 中的图集和播放清单，另在本地生成预览动图。
- 导出时校验脚底、画布边界、头身内部透明空隙、B02 未抬手的一侧、C02 单眼范围，以及 GIF 的帧数、循环和时长。
