# 小鸡毛探险素材

探险站姿采用贴背面朝向观众的大背包。角色挡住背板中央，卷毯从头顶后面露出，水瓶在右侧。肩带位于项圈下方。角色层沿用原待机首帧和原走路六帧，左右各增加 16 像素、上方增加 32 像素。脚底锚点从 (72,130) 平移至 (88,162)，桌面上的脚底位置不变。

- [standing.png](standing.png) 是 176×176 站姿，[walk.png](walk.png) 是对应的六帧图集。
- [rucksack-back.png](rucksack-back.png) 是当前背包图层。背包的贴背面朝向观众，尺寸与[站立母版](../standing/standing-master.png)匹配。
- [PackTravel.cs](../../tools/PackTravel.cs) 在项目根目录编译运行，可重新打包站姿、走路和对照图。运行 build.ps1 将站姿和走路图集复制进 assets/expedition。

[明信片原稿](postcards/) 在运行 `tools/build-assets.ps1` 时按 796px 宽度压缩导出到 `assets/expedition/postcards/`。01～07 各对应一个目的地，08 是风铃花岬的合影，完整到访五次后可切换查看。
