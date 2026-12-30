# AI 行动预演

先问自己最可能在哪里停下，再决定到了那一刻做什么。可以只留下预案，也可以把它拍成一段便于想象和复习的短片。预演、观看和保存都不会完成任务或触发开奖。

## 在哪里开始

- 没有计划时，点首页右上角「AI 预演」，直接写一个行动或目标。以后可以从「我的目标 → 我的预演」新建，或找回草稿、待查询任务和上次成片。
- 已有计划时，点「先预演」或「改预案」，再点「AI 预演」。顶部可以切换「这次行动」和「整个目标」。两份草稿分开保存。「行动计划」里也能直接预演整个目标或某个未来步骤。
- 人生推演的「行动预演与回顾」里有「AI 行动与视频预演」。选定今天的一件事后也可以点「AI 多选与视频预演」。原有的手写预案和本地模拟仍可离线使用。

## 走一遍软件测试示例

1. **说明处境**。目标写「测试待办应用的新建功能」，条件写「下班后只有十分钟，我要留下可以复查的记录」。检查页面预填的文字，点「文字 AI」配置模型，再点「让 AI 列出至少 10 种困难」。
2. **选自己常遇到的困难**。例如「只有十分钟，不够走完全部流程」和「找不到人帮忙复核」。每页 5 项，点行选择或取消，翻页不丢选择。「全文」可读完长句。至少选一项，再点「让 AI 提出应对办法」。
3. **选能亲自实行的办法**。AI 提供至少 10 种不同的办法，整组需要覆盖全部已选困难。点「依据」看对应的困难、必要条件和验证办法。例如，要比较两次结果，需要使起点可比。可以重置应用，依照记录重复一次，再比较两条结果。这种办法也适用于核对账目、重做错题等场景。必要条件不能保证考试通过、别人配合或测试结果正确。
4. **决定如何实践**。可多选或只选一种。页面显示已覆盖多少项困难，允许有些困难暂时没有答案。点「用所选办法设计预演」。在当前行动里可以直接采用预案，行动后再对照实际情况。独立预演也可用于起草目标。
5. **写分镜并检查原稿**。默认 15 秒、9:16 竖屏、3D 动画。可选写实电影、手绘动画、定格动画，或填写镜头偏好。点「让 AI 编写视频提示词」后可以浏览、编辑、复制、重写或保存。改选困难会清除后续办法和提示词，改选办法会清除提示词。改时长或风格后，可以重写或手动校正原稿。
6. **确认是否生成视频**。点「检查并生成视频」，核对模型、参数与全文。只有点「确认提交给视频模型」且凭证齐全时，才会向视频服务商发起可能计费的请求。只复制提示词就可以在别处使用。

一份可改写的示例分镜如下。

> 15 秒，9:16，3D 动画。0–4 秒，夜里的书桌，橙衣青年看向倒计时，手机上没有新回复。4–10 秒，镜头越过肩膀，他合上多余窗口，只新建一条待办，记下输入和结果。10–15 秒，手部特写，他清空环境再做一次，把两条记录并排，圈出不同之处。保留键盘轻响，不加音乐或字幕。

## 可以配置哪些模型

文字 AI 用 [DeepSeek 或 Azure / Foundry](ONLINE_AI.md)，新配置默认采用的 DeepSeek 模型名为 [deepseek-flash](https://api-docs.deepseek.com/quick_start/pricing)。已保存的自定义模型名会保留。服务商停止支持旧模型时，请在配置页更换。文字生成和视频制作分开计费。可以先选视频模型，写好并保存提示词之后再填视频凭证。

下表列出应用内置的文生视频接口，按 2026 年 12 月 30 日可查的服务商文档整理。应用请求单条 720p 竖屏短片，时长按整数秒设置。实际可用性、额度、内容审核和计费由账号及地域决定。

| 应用选项与官方文档 | 模型标识 | 时长 | 凭证和地域 |
| --- | --- | --- | --- |
| [Google Gemini Omni Flash](https://aistudio.google.com/docs/omni) | `gemini-omni-1.2-flash` | 3–15 秒 | Google AI Studio 的 Gemini API 密钥 |
| [字节跳动 Seedance 2.6](https://docs.volcengine.com/docs/ark/video-generation-tutorial) | `doubao-seedance-2-6-261215` | 4–30 秒 | 火山方舟北京 API 密钥 |
| [字节跳动 Seedance 2.0](https://docs.volcengine.com/docs/ark/create-video-generation-task-api) | `doubao-seedance-2-0-260128` | 4–15 秒 | 火山方舟北京 API 密钥 |
| [阿里云万相 2.6](https://help.aliyun.com/zh/model-studio/legacy-wan-text-to-video-api-reference) | `wan2.6-t2v` | 2–15 秒 | 百炼北京业务空间 ID 与对应的 API 密钥 |
| [Grok Imagine Video 1.5](https://docs.grok.com/developers/model-capabilities/video/generation) | `grok-imagine-video-1.5` | 1–15 秒 | Grok API 密钥 |
| [Google Cloud Veo 3.1](https://docs.cloud.google.com/gemini/platform/models/veo/3-1-generate) | `veo-3.1-generate-001` | 4、6、8 秒 | 项目 ID、具备调用权限的短期 OAuth 访问令牌，us-central1 |

要在 Google 上直接做 15 秒视频可用 Omni。Veo 走 [Google Cloud 长任务接口](https://docs.cloud.google.com/gemini/platform/models/video/generate-videos-from-text)，选中后如原时长不兼容会改用 8 秒，并要求文字 AI 输出英文提示词。不要把服务账号私钥文件粘贴到凭证栏。[Runway Gen-4.5、可灵 Kling 4.0 和万相 3.0](https://docs.dev.runwayml.com/guides/models/) 也可作为外部选择，当前可以复制提示词到这些服务。

## 数据、费用和恢复

- 文字 AI 第一轮只接收主题和处境。第二轮加入已选困难，第三轮加入已选办法、对应关系、依据、验证方式和镜头要求。每轮点生成才发送。每轮候选接受 10–12 项，会检查空值、重复项和对应关系。内容不合格时保留旧草稿，可以重试。判断是否切合自己的处境仍由玩家完成。
- 直连和自建文字网关都可用。旧网关需部署本仓库更新后的 [services/ai-gateway](../services/ai-gateway)，支持 `RehearsalRisks`、`RehearsalMethods` 和 `RehearsalScript`。网关只处理文字。视频由应用直连选定服务，发送最终提示词及生成参数，凭证只发往该服务。请先删去不愿分享的内容。应用不会把账号密钥、视频链接或电影文件写进文字存档。退出应用后需要重新填密钥。导出备份含草稿、勾选、提示词、项目 ID、任务号和本机成片标识，请妥善保管。
- 保持应用在前台。Omni 直接返回成片。其他预设取得任务号后每 6 秒查询一次，约 10 分钟后暂停。收到任务号后，可在「我的预演」里找到原任务，使用原账号继续查询和下载。暂停、返回、切到后台或移除本机任务号都不能撤销服务商的处理和扣费。未收到任务号又断线时，请先在服务商处核对用量，应用不会自动重复下单。
- 每份预演保留最新一部本机 MP4。视频文件不随备份迁移，请及时下载。内联 JSON 上限 32 MiB，独立下载上限 48 MiB，下载不携带服务商密钥。播放依赖设备的解码能力。

## 开发验证

- [RehearsalDraft.cs](../Assets/Scripts/Game/RehearsalDraft.cs) 定义三轮数据与文字提示，网关使用相同约束。[VideoApi.cs](../Assets/Scripts/Game/VideoApi.cs) 负责供应商请求和响应。界面、配置和播放分在 HorizonApp.Workshop、HorizonApp.VideoSetup、HorizonApp.VideoPlayback。
- 运行 `dotnet run --project tools/RulesHarness.csproj -- --workers=0`、`node --test services/ai-gateway/server.test.mjs` 及 Unity EditMode 测试。测试借助模拟响应验证流程，不会产生模型费用。实际投产前还要用有权限的账号在目标设备上验证生成与播放。
- GitHub 工作流的预览包中可查看 `8g-studio-*.png`。这是 由 Unity 编辑器渲染的游戏界面截图，使用固定的示例数据。
