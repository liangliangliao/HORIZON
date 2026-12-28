# 从开奖瞬间恢复即时与回声演出

还原参考为 [HORIZON 的 c283f7f](https://github.com/liangliangliao/HORIZON/tree/c283f7f9cd14ffc9dbe39468765ca62382145f0b) 和 [第 230 次构建的 Unity 实录](https://github.com/liangliangliao/HORIZON/actions/runs/51947871492)。可以用下面的命令对照原文件。

```sh
git show c283f7f:Assets/Scripts/UI/HorizonWorld3D.PracticeRewardCinematic.cs
git show c283f7f:Assets/Scripts/UI/HorizonWorld3D.RecordedEcho.cs
git diff c283f7f -- Assets/Resources/EchoArchive Assets/Resources/HorizonCaseFlame.png
```

## 从哪里开始播

即时片从旧片 7.20 秒开始，回声片从 8.00 秒开始。两处冲击帧都对应当前的第 0 秒。旧的行动文案表演、蓄力、引导音、等待开奖与旧抽取规则没有接入。目标模式保留原有的 14 个可替换行动剧本。玩家提交实践记录后才播放开奖。

| 画面 | 取自旧版的部分 | 现在的入口 |
| --- | --- | --- |
| 即时开奖 | Practice 的房间和奖励物件、PracticeRewardCinematic 的冲击镜头、火焰、桌面光波、火星、跟拍、落座 | [PracticeRewardCinematic](../Assets/Scripts/UI/HorizonWorld3D.PracticeRewardCinematic.cs) |
| 时间回声和最终回声 | RecordedEcho 的档案室、黄铜读档器、双叶开合、闸门、随物特写、汇流和拉远 | [RecordedEcho](../Assets/Scripts/UI/HorizonWorld3D.RecordedEcho.cs) 与 [GoalReveal](../Assets/Scripts/UI/HorizonWorld3D.GoalReveal.cs) |
| 特写实物 | RewardObjects、RewardDevices、RewardDetail 的电池、提灯、镜头、联结环、钱包、工具 | [RewardObjects](../Assets/Scripts/UI/HorizonWorld3D.RewardObjects.cs) |
| 两类冲击点 | ThemeStage 与 SharedActions 的微缩场景及开奖后的反应 | [ThemeStage](../Assets/Scripts/UI/HorizonWorld3D.ThemeStage.cs) 和 [RevealTheme](../Assets/Scripts/UI/RevealTheme.cs) |
| 屏幕特效 | 场景能量、金翼标题、数字渐变扫光与暗角 | CinematicRevealGraphic、PrizeFlightGraphic、PrizeLettering、CinematicCurtainGraphic |

旧资源包括 EchoArchive 下的模型、表面贴图、HorizonCaseFlame 图集、HorizonPracticeRays 与 HorizonEnergyRelease。HorizonCaseEnergy 继续使用同版着色器。项目使用 Unity 2022 内置渲染管线和 uGUI，旧版使用 URP 和 TMP。金属表面、文字和人物姿势分别适配到 HorizonArchive、PrizeLettering 和当前人物骨架。不同设备的光照、字形和抗锯齿会有差别。

## 如何验证

- 目标计划使用自己的记录。每次即时开奖后，下一次实践会带回上一步，收官时依次跟拍开端、中段、结尾各自的实物。三个读数来自已完成行动、不同阶段、不同实践日期。编辑 [GoalFilms.json](../Assets/Resources/GoalFilms.json) 或提供 [可替换的模型和动画](GOAL_STUDIO.md) 不改变这些数值。
- 人生推演使用已经结算的资源变化。关系与金钱按当前存档字段映射。支出单列。如果没有增加资源，只展示已发放的星尘或「暂无新增」。最后一次行动先播即时开奖，再从该次人生的行动、点亮的门和结算星尘生成最终回声。收看进度保存在 pendingFeedback.drawsSeen。重看、跳过和续播都不发放奖励。旧回执不会被重新排入队列。
- 目标主页按本目标完成步数与总步数定位人物。提交后收下记录，人物走过新增路段。切换、重开和回看时直接定位，完成时与投影重合。开启减弱动效后直接显示终点或当前进度。
- Unity 的 GoalStudioTests 使用游戏本身的相机与画布生成 8g-departure、8g-half、8g-arrived、两种模式的开奖截图和无声影片 GoalFilms.mp4。人生演示使用固定示例回执，另有运行中的人生选择、存档续播与重看测试。
