# 小鸡毛动画资源

角色的站立母版位于 `art/standing/standing-master.png`。已确认的透明 PNG 动画图集保存在 `art/animation`，构建时原样复制到 `assets/motion`。

角色造型以这张站立母版和已确认的动画为准。新增姿势要沿用母版的脸、耳朵、项圈、身体轮廓和双脚，不把小鸡毛改画成四足动物。

桌面跑酷的绘制与运动逻辑在 [src/Play/Runner](../src/Play/Runner/)。跑步直接加速播放 `Walk` 的六帧，向右沿用桌宠的镜像规则。跳跃时定住起跳帧，整只角色一起离地。蹲下只用一个姿势，沿用 `Idle` 的头部、项圈、手臂和脚底。

`assets/approved-animations.xml` 为新版运行时配置。每格素材为 144×144，地面锚点为 (72,130)，实际脚底在 y=129。每个片段按 `ms` 中的逐帧时长播放。动画播放器共享图集中的帧，图片用最近邻缩放。

| 动作 | 运行方式 |
| --- | --- |
| Idle + Blink | 呼吸循环。每隔 2.1–5.8 秒尝试一次独立眨眼，将半闭和闭眼帧的眼部叠加在当前呼吸帧 |
| Walk | 六帧循环。向左使用原图，向右水平镜像，起步和收步沿用同一朝向。脚底固定，步频随移动速度变化 |
| Sleep + Wake | 闭眼后循环播放睡眠。[叫醒动画](../art/animation/wake-sheet.png)从睡姿过渡到睁眼和伸懒腰，最后接回待机或排队的互动 |
| Petting + Feed | 单次播放闭眼、起伏和像素爱心，结束后接回待机 |
| Cry | 低亲密时随机单次播放。蓝色泪线从双眼逐渐向下延伸，和难过表情一起停留 2.3 秒再接回待机 |
| Fall + Land | 下落先改变表情，停在惊讶帧直至接地。接地后压缩和回弹，回到待机 |

叫醒时双脚贴地，双臂平伸和举高沿用 B03 开心蹦跳的爪形。在项目根目录运行 `./tools/BuildPersonalityMotion.ps1 -WakeOnly` 可重绘叫醒图集第 4～8 帧的双臂并生成动图，再运行 `./tools/build-assets.ps1` 同步到运行目录。

拖起时使用站立帧，松手后播放下落和落地。轻点播放抚摸反应。「接住小鸡毛」复用待机、期待、起跳、落地和噘嘴动作，空中旋转待机帧。蹦床、蓝鸟和道具由 [src/Play/Art.cs](../src/Play/Art.cs) 绘制。

探险归来后，头顶宝物和印章册使用相同的 48×48 像素图标。原有的 11 件宝物使用[宝物图集](../art/treasures/README.md)，新增的 17 件纪念品和 7 种旅行点心由 [TravelSprite.cs](../src/Travel/TravelSprite.cs) 绘制。出现时宝物升起并轻微回弹，停留时上下浮动 3 像素。点击区域固定在原位，领取后星光向外散开，角色播放 Petting 动画。

[明信片原稿](../art/expedition/postcards/) 在构建时按手帐显示宽度（796px）导出高质量 JPEG 到 `assets/expedition/postcards/`，01～07 对应七个目的地，08 是风铃花岬的合影。手帐从 [assets/expedition/font](../assets/expedition/font/) 加载 Fusion Pixel 12px 简体中文字体，随包保留字体及其原始许可，无需安装到系统。

`build.ps1` 会调用 [tools/build-assets.ps1](../tools/build-assets.ps1) 打包确认稿，再编译桌宠。`test.ps1` 验证逐帧时长、贴地锚点、随机眨眼及状态衔接。

## 性格动作

[六组透明图集](../art/personality/README.md)与站立母版共用画布和地面锚点。运行 `tools/build-assets.ps1` 时，从 `art/personality/motion/animations.xml` 读取帧序和时长，将 PNG 复制到 `assets/motion`，并按名称更新 `assets/approved-animations.xml` 中的六个片段。

| 编号 | 片段名 | 使用场景 |
| --- | --- | --- |
| A02 | Expect | 抬头等待抚摸、零食或出行 |
| A03 | Pout | 连点后或重复提起落地后鼓脸 |
| B02 | Wave | 打招呼和索要摸摸 |
| B03 | Jump | 欢迎、邀请玩耍和出发 |
| C01 | Yawn | 打盹前、出发前或探险归来 |
| C02 | Peek | 赖床，首尾使用原睡眠帧 |
