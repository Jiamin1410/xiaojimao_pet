# 小鸡毛的探险宝物

头顶宝物和印章册共用纪念品图标。编号 0～10 来自这套[透明图集](treasures.png)，编号 11～27 由 [TravelSprite.cs](../../src/Travel/TravelSprite.cs) 绘制。浮动、星光和领取时的光点由 [TreasureReward](../../src/Travel/TreasureIcon.cs) 绘制。

透明图集共 4 列、3 行，每格 48×48 像素，图案最长边为 40 像素。按 Expedition.Names 的索引从零开始，按行排列。绘制时建议使用最近邻采样。

| 第一列 | 第二列 | 第三列 | 第四列 |
| --- | --- | --- | --- |
| 00 小树叶 | 01 溪边石子 | 02 蓝纽扣 | 03 毛线球 |
| 04 四叶草 | 05 小贝壳 | 06 小铃铛 | 07 星星碎片 |
| 08 彩虹羽毛 | 09 月亮糖果 | 10 第一封信 | 空 |

[打包工具](../../tools/PackTreasures.cs) 读取[源图](source.png)并生成图集。在项目根目录运行 `./tools/build-assets.ps1` 即可将图集同步到 `assets/expedition`。
