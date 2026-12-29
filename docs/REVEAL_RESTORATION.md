# 即时开奖与回声的蓄力、揭晓和落座

还原参考为 [HORIZON 的 c283f7f](https://github.com/liangliangliao/HORIZON/tree/c283f7f9cd14ffc9dbe39468765ca62382145f0b) 和 [第 230 次构建的 Unity 实录](https://github.com/liangliangliao/HORIZON/actions/runs/51947871492)。可以用下面的命令对照原文件。

```sh
git show c283f7f:docs/PRIZE_DRAW_REFERENCE.md
git show c283f7f:Assets/Scripts/Game/PrizeDraw.cs
git show c283f7f:Assets/Scripts/UI/HorizonWorld3D.PrizeAudio.cs
git show c283f7f:Assets/Scripts/UI/HorizonWorld3D.PracticeRewardCinematic.cs
git show c283f7f:Assets/Scripts/UI/HorizonWorld3D.RecordedEcho.cs
git diff c283f7f -- Assets/Resources/EchoArchive Assets/Resources/HorizonCaseFlame.png
```

## 从蓄势开始播

[原项目的录屏分析与时间表](https://github.com/liangliangliao/HORIZON/blob/c283f7f9cd14ffc9dbe39468765ca62382145f0b/docs/PRIZE_DRAW_REFERENCE.md) 和 [V4 情绪演出说明](https://github.com/liangliangliao/HORIZON/blob/c283f7f9cd14ffc9dbe39468765ca62382145f0b/docs/HORIZON_EMOTIONAL_CINEMATIC_SYSTEM_V4.md) 记录了团队如何参考途游捕鱼等演出设计自己的节拍。此处找回的是 HORIZON 仓库内自制的程序和音效。旧游戏素材、行动文案表演、抽取算法和虚构倍率均未引入。目标模式提供 24 个可替换的行动剧本。

第 236 版将起点裁到了冲击帧。现在目标计划和人生推演都从第 0 秒的场景开始，在三拍接触后短暂拉开镜头，再向物件的局部推近。倒数五拍加速，光线消退，画面停住。无需操作就能自动揭晓。轻触画面能加强一次聚焦，间隔至少 0.6 秒，最终静止段不接受聚焦。触摸不改变结果和时长。

| 演出 | 前三次接触（秒） | 再次加速（秒） | 画面静止且无声（秒） | 冲击（秒） | 首行读数（秒） |
| --- | --- | --- | --- | --- | --- |
| 即时 | 1.25、2.51、3.67 | 4.69、5.47、6.08、6.48、6.70 | 6.80 至 7.20 | 7.20 | 9.85 |
| 时间回声与最终回声 | 1.81、2.98、4.15 | 5.27、6.14、6.81、7.25、7.49 | 7.60 至 8.00 | 8.00 | 10.69 |

[RevealRhythm 与 RevealMoment](../Assets/Scripts/Game/RevealRhythm.cs) 恢复原来的节拍、回弹、特写和读档器受力曲线。FilmDuration 表示完整片长。已有的 Duration、Shown、Contact 和 Readout 仍以冲击为零点，便于直接核对旧入账时刻。暂停时画面与音效同步暂停。跳过、减弱动效和重看均沿用原存档。

| 画面 | 取自旧版的部分 | 现在的入口 |
| --- | --- | --- |
| 蓄势与静止 | ThemeStage 的立体弧光、ScenicEnergy 向内光束、DrawGather 的飞星和弧线、原版负时间着色分支 | [Gathering](../Assets/Scripts/UI/HorizonWorld3D.Gathering.cs)、[PrizeFlightGraphic](../Assets/Scripts/UI/PrizeFlightGraphic.cs) 和 [HorizonRevealField](../Assets/Resources/HorizonRevealField.shader) |
| 气流、低频接触和停顿 | PrizeAudio.GatherSounds、DrawTransient、原版 RevealToday 与 RevealReturn 两段非音乐音效 | [RevealSoundtrack](../Assets/Scripts/Game/RevealSoundtrack.cs) 与 [PrizeAudio](../Assets/Scripts/UI/HorizonWorld3D.PrizeAudio.cs) |
| 即时开奖 | Practice 的房间和奖励物件、PracticeRewardCinematic 的冲击镜头、火焰、桌面光波、火星、跟拍、落座 | [PracticeRewardCinematic](../Assets/Scripts/UI/HorizonWorld3D.PracticeRewardCinematic.cs) |
| 时间回声和最终回声 | RecordedEcho 的档案室、黄铜读档器、双叶开合、闸门、随物特写、汇流和拉远 | [RecordedEcho](../Assets/Scripts/UI/HorizonWorld3D.RecordedEcho.cs) 与 [GoalReveal](../Assets/Scripts/UI/HorizonWorld3D.GoalReveal.cs) |
| 特写实物 | RewardObjects、RewardDevices、RewardDetail 的电池、提灯、镜头、联结环、钱包、工具 | [RewardObjects](../Assets/Scripts/UI/HorizonWorld3D.RewardObjects.cs) |
| 两类冲击点 | ThemeStage 与 SharedActions 的微缩场景及开奖后的反应 | [ThemeStage](../Assets/Scripts/UI/HorizonWorld3D.ThemeStage.cs) 和 [RevealTheme](../Assets/Scripts/UI/RevealTheme.cs) |
| 屏幕特效 | 场景能量、金翼标题、数字渐变扫光与暗角 | CinematicRevealGraphic、PrizeFlightGraphic、PrizeLettering、CinematicCurtainGraphic |

旧资源包括 EchoArchive 下的模型、表面贴图、HorizonCaseFlame 图集、HorizonPracticeRays 与 HorizonEnergyRelease。HorizonCaseEnergy 继续使用同版着色器。项目使用 Unity 2022 内置渲染管线和 uGUI，旧版使用 URP 和 TMP。金属表面、文字和人物姿势分别适配到 HorizonArchive、PrizeLettering 和当前人物骨架。不同设备的光照、字形和抗锯齿会有差别。

## 如何验证

- 目标计划使用自己的记录。每次即时开奖后，下一次实践会带回上一步，收官时依次跟拍开端、中段、结尾各自的实物。三个读数来自已完成行动、不同阶段、不同实践日期。编辑 [GoalFilms.json](../Assets/Resources/GoalFilms.json) 或提供 [可替换的模型和动画](GOAL_STUDIO.md) 不改变这些数值。
- 人生推演使用已经结算的资源变化。关系与金钱按当前存档字段映射。支出单列。如果没有增加资源，只展示已发放的星尘或「暂无新增」。最后一次行动先播即时开奖，再从该次人生的行动、点亮的门和结算星尘生成最终回声。收看进度保存在 pendingFeedback.drawsSeen。重看、跳过和续播都不发放奖励。旧回执不会被重新排入队列。
- 目标主页按本目标完成步数与总步数定位人物。提交后收下记录，人物走过新增路段。切换、重开和回看时直接定位，完成时与投影重合。平时步态循环，关闭自动开奖也能照常前进。开启减弱动效后直接显示终点或当前进度。
- Unity 的 GoalStudioTests 使用游戏本身的相机与画布生成 8g-departure、8g-half、8g-arrived、两种模式的开奖截图和含代表场次开奖音效的影片 GoalFilms.mp4。GoalEffects.pcm 为 22050 Hz 单声道 16 位小端数据，每次冲击前连续 8820 个采样为零。人生演示使用固定示例回执，另有运行中的人生选择、存档续播与重看测试。
