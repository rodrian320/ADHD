# Open Tabs 原型：完整体验与 Quest Link 开发说明

**当前支持 Quest Link 头显预览、空间菜单/字幕、双手柄射线及 Desktop 模式。** 当前正常路线为：舒适度设置 → 教师身份开场与会谈 → Aaron 的课堂回忆 → 回到原会谈 → 第二次对话及重试 → 第二次测验 → 反思 → 结束与概念回顾。Scene 3 的第一次对话和测验暂时跳过，内容和开发入口保留。当前沿用 placeholder 美术，开场与两轮会谈已接入现有配音；正式声音与角色表演仍需最终验收。

## 抓笔调试（2026-11-26）

捏合稳定性更新：抓笔时指尖距离 ≤25 mm 或 Meta 捏合任一成立即可触发；指尖张开到 ≥40 mm 必定释放，两阈值之间保持捏合状态，Meta OPEN 不再覆盖贴近的指尖。菜单仍使用原有判定。抓取范围为 30 cm 进入、35 cm 退出：未进入过 30 cm 的手不会直接获得缓冲，追踪丢失／菜单占用会清除缓冲。日志每次记录后关闭文件，不再跨生命周期持有 StreamWriter；禁用再启用工具会创建新日志。

场景已启用 `HandGrabDebug`：Play 后在视线上方显示左右手状态，蓝色线圈表示抓取球体的一圈截面，不参与碰撞或拦截 UI。面板以 5 Hz 更新，日志记录诊断状态变化，并每两秒记录一次有效追踪手的空间采样；调试工具本身不修改抓取规则。

坐姿交互已调整：课堂座位视点向桌边前移 22 cm，纸面与笔向座位侧移动 15 cm，纸面仍完整位于桌上。徒手抓笔球半径从 6 cm 放宽到 30 cm（`TrackedHandInteraction > Seated Grab Radius`），仅作用于笔交互层；仍需有效手追踪、课堂交互可用、菜单关闭和主动捏合。安装／重置入口为 `Prototype > 43 Apply seated desk reach`。日志新增 `GrabWorld`、`PenWorld`、`VisualPinchWorld`、`VisualGrabGapCm`，用于区分实际伸手距离与显示模型错位；采样位于 LateUpdate，快速移动时可能与后续渲染姿态有时间差。

- **F8** 隐藏／显示面板和线圈（隐藏后仍记录）；**F9** 保存双手诊断快照。
- 首行是当前首要阻塞原因，下方显示追踪、捏合来源、指尖间距、armed、select、到笔碰撞体的距离／抓取半径、XRI hover、held、交互层和输入模式。
- `No running XRHandSubsystem`：没有手追踪子系统；`Hand not tracked`：当前手未追踪；`Open thumb/index to arm`：需先张开手；`Move pinch closer to pen`：距离太远；`In geometric reach; XRI has no hover`：已靠近但 XRI 没识别悬停；`Select sent; XRI has not selected`：输入已发出但未选中；`HELD`：抓取成功。
- 日志位于 `Application.persistentDataPath/HandDebug`，本机是 `C:/Users/25018/AppData/LocalLow/DefaultCompany/Classroom Prototype/HandDebug`。Console 输出 `[HandDebug]` 和日志路径。失败时按 F9，退出 Play 后提供本次 `.log` 排查。
- 可在 Experience Mode Controller 所在物体上禁用 `HandGrabDebug`。重新安装：`Prototype > 42 Enable hand grab debug`。使用现有英文字体避免中文缺字。已有发布 ZIP 不会自动更新。
- 模拟关节测试覆盖抓取、写字、释放及距离不足／追踪丢失／恢复待松手的诊断；真实头显仍需试玩。

## 当前有效状态（2026-11-18）

- 开始页仅保留 Begin / Exit Experience，Settings 入口只在暂停菜单出现。Begin 后仍进入无障碍设置；该界面的 Reset View 已移除，暂停菜单里的 Reset View 保留。验证与截图见 `Builds/Verification/MenuSimplification`。
- 新增真正的裸手输入：安装 Unity XR Hands 1.10.0，并在 Windows OpenXR 开启 Hand Tracking Subsystem / Meta Hand Tracking Aim。双手模型来自官方 HandVisualizer 示例，骨骼跟随 XRHandSubsystem 的真实关节数据；拇指和食指靠近笔后捏合拿取，张开放下，纸面写画沿用既有实现。菜单支持手部指向＋捏合；有效追踪时隐藏同侧手柄射线／抓取提示，丢失追踪时隐藏手模型并释放抓取，恢复后需先张开手再捏合。未收到手部数据时保留手柄后备操作，不将手柄位置伪装成手部追踪。
- 裸手安装入口为 **Prototype → 41 Install tracked hands**。关节数据注入测试 `Tools/ExperienceFlow/VerifyTrackedHands.cs` 已覆盖两手模型与指尖坐标一致性、菜单捏合选择、两手拿笔／写画／释放、追踪丢失与恢复、暂停保留笔迹；结果见 `Builds/Verification/TrackedHands`。真实 Quest 的追踪、捏合手感与握笔角度尚未验收。
- Quest Link 裸手试玩前：头显启用手部追踪，电脑 Meta Horizon Link 使用 Meta OpenXR Runtime，并在 Settings → Developer 启用 Developer Runtime Features；旧版 Link 的入口可能在 Beta。更改后重启 Unity，再进入 Link、放下手柄并让双手处于头显可见范围。参见 [Meta Link 开发说明](https://developers.meta.com/vr/documentation/unity/unity-link/)；项目端就绪不等于运行时已经提供手部数据。
- 新增可试玩的课堂桌面互动：复用 Aaron 桌上的笔和纸，VR 双手均可近距离按住握持键拿笔，笔尖接触纸面即可写画，松开握持键放下。手靠近笔时有小圆点提示；课堂仍不显示菜单射线。Desktop 用右键按住笔，拖到纸面写画，松开右键放下；左键拖动转头不变。课堂事件继续运行，互动不计分、不作为推进条件，手机尚未加入交互。
- 暂停／设置／开发菜单及离开课堂时笔归位；暂停保留笔迹，重新开始课堂清空笔迹。掉出桌面范围的笔会自动归位。笔迹只存在于本次运行的内存中。安装入口为 **Prototype → 40 Install desk pen and writing**；鼠标输入、双手柄模拟抓取／写画／释放、追踪丢失、暂停、转场及重播测试见 `Tools/ExperienceFlow/VerifyDeskWriting.cs`，结果和预览见 `Builds/Verification/DeskWriting`。真实 Quest 上的握笔角度、伸手距离和书写手感待佩戴测试。
- 本轮体验微调：`Earlier that day` 显示 3.2 秒（含两侧各 0.45 秒淡变）；课堂收尾为 1.25 秒纸面停顿加 0.25 秒等待，再开始原有淡出转场。两位聊天同学平时面向讲台，对白播放时转向彼此，结束后约 0.75 秒转回，暂停与重播会正确冻结／重置姿态。
- 教室现为三列四排，列距 2.5 米、排距 1.8 米；保留 Aaron 的桌面与玩家座位，其他学生、桌椅及空间声源同步对齐。聊天、回答和喷嚏目标位于前方约 31°、50°、33°。布局预览和验证见 `Builds/Verification/FiveRefinements`。
- Scene 4 射线：用户确认延迟发生在选项卡已经显示之后。射线组件现保持初始化，只在可交互界面且手柄追踪有效时开放 UI 交互和显示；更新顺序位于对白及 VR 布局更新之后，避免切到选项时重新初始化射线采样和输入。模拟测试中双手射线与选项同帧出现，单手追踪丢失／静止恢复、另一手保持显示、实际点击及对白期间隐藏均通过。原报告 `PointerLatency.json` 与修改后 `PointerLatencyAfter.json` 保留在上述验证目录；入口为 `VerifyExperienceFlow.PointerLatency`。真实 Quest 的数秒延迟未在模拟环境复现，仍需真机复测，不能据此判定已彻底修复。
- 设计依据为 `Open Tabs Narrative` 与 `Open Tabs User Experience`；以文档要求和用户后续明确决定为准。
- 课堂保留原有 10 个事件及顺序，背景讲课使用 Dylan 短版录音（155.18 秒），字幕资源为 52 段。旧报告中的 47 段不是当前完整覆盖结论。
- 逐字效果默认保留。显示窗口不超过 3 秒的短字幕，显现过程最多占 0.3 秒；录音、切句时码及事件节奏不变。设置页新增 `Instant subtitles`：On 时口头对白、课堂讲课、附近同学对白及内心文字立即显示全文。偏好在本次运行内保留，重启故事保留，退出 Play 后重置。
- Scene 3 暂停、反思第二题组合规则、分支测验适配、数据保存和导出继续按此前决定暂缓。
- 新字幕设置的增量接线入口为 **Prototype → 39 Apply subtitle accessibility**，重复执行保留现有布局调整。菜单 26 也包含这项接线。
- 当前验证入口：`Tools/ExperienceFlow/VerifyOptimizationReview.cs` 的 `Start`；在 Play 中启动后读取 `Builds/Verification/OptimizationReview/Progress.txt` 与 `Result.json`。本轮已通过自然完整路线、52/52 段字幕、10 个课堂事件、负面重试、首次支持性分支、测验答错重试、暂停恢复、章节重启、完整重启及偏好保留。
- `VerifyDocumentOptimizations.SubtitleSettings` 与 `.Reading` 已通过 Desktop / 模拟 VR 布局验证：新增设置无文字溢出，两轮最大字号卡片各不超过三行且不遮脸，内心文字能避让受保护目标。报告及预览在 `Builds/Verification/DesignOptimizations`。
- XR 显示失焦现在会调用现有暂停流程，恢复焦点不自动继续。`VerifyXRFocusPause.Run` 已通过回调注入验证，覆盖开场、课堂和测验；报告为 `Builds/Verification/OptimizationReview/FocusPause.json`。真实 Quest 系统菜单触发、摘戴、动态阅读、混音及帧稳定性仍需实际佩戴验收，模拟测试不替代这些结果。
- 迁移前源码基线为 Git 提交 `46d1195`（Version 2）。

以下各日期章节为实施历史；录音、字幕数量、流程和操作说明如与上面的当前状态不同，以当前状态为准。




## 字幕打字机预览（2026-11-18）

口头对白、课堂讲课、附近同学对白及 Aaron 想法已启用逐字显现；说话者、说明卡、选项仍立即完整显示。使用 TMP 的 maxVisibleCharacters 保持完整文本排版，切句不遗留上句字符，不改变音频或事件时机。

在 LectureSubtitlePresenter、ClassroomExperienceDirector、ClassroomConversationController 和 InnerThoughtPresentation 的 Inspector 中展开 Typewriter / Subtitle Typewriter 可调节：Enabled 为开关，Characters Per Second 默认 55，Maximum Reveal Fraction 默认 0.5，Full Text Hold Seconds 默认 0.75。显示窗口不足时自动加快，最多用前半段时间打字，并尽量留出至少 0.75 秒完整阅读；极短窗口直接显示全文。新增 Short Caption Seconds 默认 3、Short Caption Reveal Seconds 默认 0.3，短字幕最多用 0.3 秒显现。参与者可在设置中启用 Instant subtitles，开发者仍可用 Enabled 控制各呈现器。

编辑器验证覆盖逐字显示、固定换行、切句、暂停恢复、同学对白、提问、想法、普通会谈和 Timeline、关闭效果。报告：Builds/Verification/SubtitleTypewriter/Result.json。VR 模式已恢复，实际头显阅读节奏仍需试听。


## Scene 3 暂停使用（2026-11-18）

正常流程暂时跳过文档 Scene 3 的第一次对话、两条分支、说明页、重试和第一次测验。课堂结束直接进入 ReturnToMeeting（Scene 4 的回到原会谈过渡），随后继续第二次对话、第二次测验、反思和结束。原有内容、音频、场景对象及 GM 的 Conversation 1 / Quiz 1 入口均保留。

恢复方式：在 `Assets/Resources/ExperienceFlow.asset` 的 Inspector 中，将 `First After Classroom` 从 `ReturnToMeeting` 改回 `DialogueOne`。Scene 3 内部的 DialogueOne → QuizOne → ReturnToMeeting 连线没有修改，无需重新接入素材。


## 短版课堂配音与节奏（2026-11-18）

课堂讲课、提问和收尾已接入用户提供的 Dylan 短版录音；开场与会谈沿用现有音色。三位同学、Aaron 的九段想法和哼唱、喷嚏与其他音效保留现状。背景讲课为 155.18 秒，提问与结尾独立播放，讲课字幕已按自然分句优化为 52 段，每段最多 79 个字符；保留完整短语，避免单独出现 that page 或 them 等尾词。新的分句时码已逐词对齐并通过资源有效性检查。

事件仍为原有 10 个，顺序不变。各事件完成后至少留 3 秒等待，触发同时遵守讲课进度门槛；录音、想法和回看老师阶段不会被下一个事件打断。时码保存在 `Tools/PrototypeAudio/ShortTeacherVoiceMapping.json`，场景参数可在 Experience 的 ClassroomExperienceDirector 中调整，无新增运行时硬编码或强制相机移动。

编辑器 Desktop 模式不使用 GM 跳转的一轮自然播放实测为 171.16 秒（约 2 分 51 秒，不含开场会谈及课堂后的流程）。10 个节点从课堂开始起约在 6.4 / 23.6 / 42.5 / 63.0 / 84.4 / 103.4 / 118.4 / 132.4 / 143.9 / 161.6 秒触发。实际时长会随暂停与回看老师用时变化。47 段字幕、提问接同学回答、自然收尾验证通过，控制台无错误；真实 Quest Link 听感和舒适度仍需头显确认。验证报告位于 `Builds/Verification/ShortTeacherReview/Playback.json` 与 `Pacing.json`。

当前完整老师配音稿见 `Tools/PrototypeAudio/Teacher_RecordingText.txt`。`InstallShortTeacher.cs` 是本次素材接入用的临时工具，正常预览不需要运行。

## 无障碍设置与配音清单检查（2026-11-17）

字幕字号、对白音量、音效音量、低视觉强度、低声音强度、控制器偏好、重置坐姿和选择练习均已检查接线。音频实测覆盖独立静音与恢复：降低音效强度不会降低对白通道。控制器偏好会放大对应手的落点光标，两只手仍可操作；设置只在本次运行中保留。

修复自动缩字抵消字幕字号选择的问题，并让说话者与想法标签随字号变化。调整课堂字幕区域，给最大字号及说话者单独留出空间；在 Settings 中完成 Test selection 后也会显示确认。字幕版式迁移包含在菜单 34 的版本 12 中。

配音文本见项目根目录 `Tools/PrototypeAudio/TemporaryVoiceScript.txt`：A 为 15 条缺少音频的对白；B 为 6 条已有临时配音；C 为 7 条当前仅显示文字的可选旁白；D 为现有课堂录音的文字参考。每条包含说话者、场景、完整文本、录音状态与接入位置。

验证入口 `Tools/ExperienceFlow/VerifyAccessibilitySettings.cs` 的 `Run`，报告位于 `Builds/Verification/AccessibilitySettings/Functional.json`。最大字号另外覆盖全部想法、讲课字幕、附近对白、说明与反思的 Desktop / 模拟 VR 布局；实际头显的阅读舒适度和听感仍需佩戴确认。

## 已确定的文档优化（2026-11-17）

两轮对话采用左右选项卡，约 1.5 米处显示在 Aaron 脸下方。选择与解释分别读取 `ConversationPresentation.asset` 的 `choiceMin/Max` 和 `informationMin/Max`，最大字号的两轮卡片均控制在三行内。聊天目标调整到左前约 25°，喷嚏目标调整到右前约 26°，对应角色、桌椅和空间声源已一并调整。书包移到左前约 47°、下方约 28°。

讲课字幕仍为 57 段，保留全部文字，重新平衡长句末尾的短碎片，最短显示约 1.2 秒。来源脚本为 `Tools/PrototypeAudio/PrepareLectureSubtitles.py`，导入使用 `TeacherLectureSubtitles.asset` 的版本 2。笔尖音效使用新生成的 `PenScratch_TEMP.wav`，供原型验证。

手机使用单次通知，事件字段 `maximumSoundSeconds` 控制声音时限，`AttentionCues.asset` 的 `phoneScreenSeconds` 控制二级提示亮屏时间。注视同学后对白提高增益并放开低通滤波，低声音强度模式会进一步降低同学的重叠声音。参数位于 `AttentionCues.asset`。

VR 想法文字会根据角色头部和当前注意力目标，在配置的位置间缓慢避让。`VRInterfaceLayout.asset` 配置候选偏移，`VRClassroomUI` 保存关键目标引用。当前采用有限位置避让，完整物体遮挡和舒适度需要佩戴确认。内心文字增加短句长度校验。课堂结语之后增加约 3.5 秒的纸面引导，通过现有轻提示引导玩家自行看向纸面，再进入第一次对话。

恢复接线使用 **Prototype → 38 Apply confirmed document optimizations**，重复执行保留已迁移的场景和配置调整。专项验证入口为 `Tools/ExperienceFlow/VerifyDocumentOptimizations.cs` 的 `Authoring`、`Reading`、`Attention`，报告及桌面/模拟 VR 预览位于 `Builds/Verification/DesignOptimizations`。完整流程继续使用 `VerifyExperienceFlow.Desktop` / `.VR`。

反思第二题的组合规则及分支测验题适配按用户要求暂缓。数据保存和导出暂缓，过程状态继续在运行内存中支持重试与反馈。

## 按 Narrative / UX 文档修正体验（2026-11-12）

**当前预览入口：Play → Begin Experience → Get comfortable → Begin story。** 舒适度页可以调整字幕大小、对白音量、音效音量、视觉/声音低强度模式和控制器主手，支持重置坐姿与 Test selection 练习。练习可以自由尝试，Begin story 不要求先完成练习。设置在本次 Play 内保留，完整重启故事也保留；退出 Play 后不写入磁盘。

主手设置会放大所选手的落点光标，两只手都可以继续操作。

`ExperienceLearningSession` 为每轮体验生成匿名随机编号，并提供 `Capture()` 汇总该轮对话、测验、反思和完成状态。捕获结果与后续重试/重启独立，供后续确定报告规则时使用。当前汇总只在运行内存中保留。

故事开始后，缺交作业的短句自动淡入淡出，随后播放教师视角的线性会谈。在“Aaron?”及“Are you listening?”期间开始回忆过渡：边缘收暗、会谈淡出，课堂声音先行进入，再于遮盖下换到 Aaron 的座位并慢慢显现。短暂显示 Earlier that day 后自动继续；课堂录音在交接处连续播放。测验一后自动显示 Same moment. A different understanding.，再接第二轮会谈。第一次选择对话仍位于完整课堂段结束之后，沿用用户确认的安排。

- **开始与暂停菜单**提供 Settings、退出；暂停时另外提供 Reset seated view、Restart Scene。重启当前段与结束页的 Restart Experience 分别作用于当前章节和整轮故事。Quest 的 B / Y 在播放时打开暂停菜单，也用于关闭设置、返回回顾页、关闭 GM 和恢复；Desktop 保留 Esc 暂停与 R 回正。课堂、字幕和自动过场不显示常驻按钮。
- **持续讲课字幕**使用独立面板，附近同学的对白与 Aaron 的内心文字各自保留。`TeacherLectureSubtitles.asset` 包含 57 条连续字幕，长句分成较短片段，当前片段结束后不保留历史文本。时间点来自现有录音转写，句内分界使用估计，需要后续试听精调。源数据与重新整理入口为 `Tools/PrototypeAudio/PrepareLectureSubtitles.py`、`teacher-lecture-subtitles.json`。
- **对话与解释**使用各自的布局。选项卡位于约 1.5 米处；解释页提供更大的阅读区域，大字幕不会沿用紧凑对白框的高度。第二轮较长的支持性选项配置了短卡片文字 `Choice Text`，选择后仍播放完整 `Text`。所有台词、短卡片文字和分支标签都可在对白资源中修改。
- **重试**先显示解释，再显示明确的重试提示，随后回到选择前的状态。首次选择、重试次数与最终选择继续分别记录。自动对白期间隐藏逐句 Next；GM 的 Next dialogue line 继续可用。
- **角色后果**增加犹豫停顿、回到纸面及写字标记、两轮不同后果的停留，以及第二轮的占位离场。重播会恢复位置和可见性，暂停会冻结动作。`AaronConversationPose` 及离场路线、纸面标记仍为明确的临时几何表现。
- **注意力提示**从自然声音开始，约两秒未注意到才加入轻微视觉提示，之后再增强；看向目标后降低提示。声音增益保持在作者配置的最大值内。低声音强度会进一步降低干扰和重叠背景声音，低视觉强度降低粒子、暗化与手机亮屏的强度。返回老师时可显示延迟提示。所有阈值、强度与提示文字配置在 `AttentionCues.asset`。
- **交互反馈**为按钮增加独立悬停边框，支持双手同时指向。射线与 UI 射线交互器只在菜单、对话选项、解释页、测验及反思等交互界面启用；播放字幕、课堂和自动过场时关闭。
- **课堂结尾**已明确告诉学生开始写 essay，开发事件名称同步为 Begin essay。对应素材为 `Audio/Prototype/TemporaryNarrative/TeacherEssayClosing_TEMP.wav`，使用本机语音合成生成的临时配音，等待正式录音替换。开场与两轮会谈仍使用文字和动作占位。

运行配置入口为 `Resources/ExperienceComfort.asset`、`TeacherLectureSubtitles.asset`、`ConversationPresentation.asset`、`AttentionCues.asset`、`MemoryTransition.asset` 及原有对白/流程资源。播放代码读取配置，`Scripts/Editor` 中的初始文案和几何样式只用于临时搭建。恢复顺序为 **Prototype → 26 → 27 → 28 → 29 → 30 → 31 → 34 → 35**，每个菜单保存对应接线；重复运行保留已迁移的对白、流程和配置内容。

当前验证入口为 `Tools/ExperienceFlow/VerifyDesignCorrections.cs` 的 `Menus`、`Story`、`Dialogue`、`Cues`、`Typography`、`LearningData`，以及 `VerifyExperienceFlow.Desktop` / `.VR` 与 `VerifyEnding.Run`。报告和截图在 `Builds/Verification/DesignCorrections`、`ExperienceFlow`、`Ending`。完整 VR 回归需要更长超时，命令尾部使用 `-- --timeout 120`。这些验证覆盖状态、音频控制、界面布局、模拟双手柄与完整流程；真实 Quest 佩戴的舒适度和声音效果仍需验收。

仍待敲定的内容包括反思第二题的选项组合与互斥规则、最终台词与教育解释/答案审核、学习数据的保存和报告规则。当前反思第二题保留上一版多选配置，学习记录仍只保存在运行内存中。正式资产仍需角色模型、表情与口型、写字/离场动画、会谈与课堂环境美术、界面美术和教师/Aaron 的对白录音。

### Desktop 视角转换与过场实现状态

教师座位目前正对 Aaron，眼高比学生座位高 0.2 米，桌上增加 `TeacherContextProps` 缺交作业文件夹作为临时身份线索。课堂回忆仍从 Aaron 自己的课桌看向讲台；返回会谈时回到相同教师座位。教师座位、道具和临时几何造型可在场景中调整。

`ClassroomPerspectiveController` 的 `Animate Desktop Transitions`、`Desktop Travel Seconds`、`Desktop Travel Height` 继续控制普通桌面开发跳转。正式开场进入回忆改由 `ClassroomMemoryTransition` 处理，不使用穿过教室的位移/转向：Desktop 只有凝视 Aaron 的轻微靠近，Quest 保留自由头部追踪；换位在遮盖下完成。

恢复入口 **Prototype → 30 Prepare desktop perspective camera and teacher framing**。教师机位和时长只进行一次初始迁移，重复执行保留后续 Inspector 调整；道具仅在缺失时建立。

**开场会谈已接入 Timeline 样板（2026-11-14）。** `ExperienceFlowController` 和流程资源决定章节与交接，`ClassroomPerspectiveController` 控制视角与淡出。开场由 `ConversationSequencePlayer` 播放真正的 Timeline 片段；两轮选择对话继续由 `ClassroomConversationController` 播放，并使用 `AaronConversationPose` 的临时几何动作。

后续可按独立片段扩展 Timeline：到选择点交还互动，选定后播放对应的后果片段，外层流程继续处理重试、测验与 GM。当前样板完成后，通过原有章节回调进入 Classroom memory，视角移动仍由 `ClassroomPerspectiveController` 负责；样板中没有相机动画轨，也没有强制转动 Quest 头部。正式动作、表情/口型和新对白录音仍需替换 placeholder。

验证入口 `Tools/ExperienceFlow/VerifyPerspectiveMotion.cs` 的 `Run` 覆盖可见移动与转向、教师构图、暂停、GM、遮盖下切换、低视觉强度和中断恢复。截图和报告在 `Builds/Verification/PerspectiveMotion`。`VerifyTeacherPerspective.Run` 专门关闭桌面镜头以验证淡出换位回退；`RigMath` 检查实际 Quest 座位计算与头部姿态保留。完整流程继续使用 `VerifyExperienceFlow.Desktop` / `.VR`。

### 开场 Timeline 的预览与编辑

正常预览：**Play → Begin Experience → Get comfortable → Begin story**；直接预览：**Play → P → Opening meeting**。开场会自动播放全部五句对白，然后换到 Aaron 的课堂记忆。暂停、Settings、GM 会同步暂停时间轴、动作与声音；GM 的 Next dialogue line 跳到下一句在时间轴中的位置，Replay dialogue 从头重播；跳转或结束会销毁旧播放图并取消完成回调。

打开时间轴：**Prototype → 32 Open opening meeting Timeline**，自动选择场景中的 `OpeningMeetingSequence` 和对应的 `PlayableDirector`。在 Edit 模式可拖动时间轴预览角色动作；要同时查看会谈界面，先进入 Play 的 Opening meeting，可暂停体验后拖动时间轴检查不同位置。暂停期间主动拖动时间轴会改变预览位置，恢复体验后从该位置继续。

| 资产 / 轨道 | 编辑内容 |
| --- | --- |
| `Sequences/OpeningMeeting/OpeningMeeting_TEMP.playable` | 整段时间轴：对白开始、停顿、音频和动画的相对位置。移动片段后，同时调整相关音轨；延长片段后调整时间轴右侧结束标记。 |
| `Dialogue and subtitles` | 每个 `ConversationLineClip` 引用原对白资源和句子编号；文字在 `Resources/ClassroomOpeningMeeting.asset` 的 Introduction 中修改，无需重复粘贴。片段起止时间决定字幕显示。 |
| `Teacher voice` / `Aaron voice (spatial)` | 原生 AudioTrack：替换 AudioClip、调整开始/结束和音量。教师声音跟随玩家，Aaron 声音来自角色位置，继续遵循对白音量设置。 |
| `Aaron placeholder performance` | 原生 AnimationTrack，当前使用 `AaronOpeningPerformance_TEMP.anim`，包含倾听、犹豫及回避视线的几何动作。播放期间暂停旧姿态脚本的写入，结束后交回旧系统。 |
| `Aaron visible` | 原生 ActivationTrack，用于 Edit 模式预览。运行时角色可见性统一由视角控制器管理，避免时间轴停止时把 Aaron 的外部模型恢复到学生第一人称画面里。 |
| `Sequences/OpeningMeeting/OpeningMeetingSequence.asset` | 时间轴及各轨道的角色绑定配置；运行时按引用绑定，不依赖轨道名字。 |

`ClassroomOpeningMeeting.asset` 的 `Introduction Sequence` 选择该片段；留空则使用原有脚本播放线性对白。接入时间轴后，Introduction 中的 `Seconds`、停顿和 `Voice` 用于首次搭建参考，实际时序与声音以时间轴为准。当前仅接入线性开场，选择对话仍使用原有资源的时长和录音。

当前五句开场使用本机 System.Speech 生成的 TEMP 配音，放在 `Audio/Prototype/TemporaryNarrative/OpeningMeeting`，用于同步检查，不代表最终角色表演。重新生成入口：先在编辑器调用 `OpeningSequenceSetup.ExportNarration()` 导出当前对白，再运行 `Tools/PrototypeAudio/GenerateOpeningNarration.ps1`；脚本保留已有录音文件。录音替换后在 Timeline 对应音轨更新引用和时长。准备菜单 **Prototype → 31 Prepare opening meeting Timeline** 只在首次缺失时创建片段，后续执行保留手动修改。

验证入口 `Tools/ExperienceFlow/VerifyOpeningSequence.cs`：`Authoring` 检查时间轴、音轨、绑定及重复安装保留修改；`Run` 在 Play 中检查真实播放、字幕/动作/音频、音量、暂停、GM、自然完成、取消和已有选择对话衔接；`Preview` 在 Edit 模式检查时间轴预览以及关闭后的姿态/可见性/文字恢复。报告和截图在 `Builds/Verification/OpeningSequence`。开场专项、完整 Desktop 与模拟双手柄 VR 流程已通过；真实 Quest 佩戴的声音与舒适度仍需实机验收。

### 信息、字幕与回忆转场修正（2026-11-14）

信息 UI 与字幕 UI 使用不同的对象和版式：`InformationSurface` 居中显示选择、解释和重试；`SubtitleSurface` 位于下方，显示说话者和当前台词。VR 中字幕进入独立的字幕画布，信息卡保持在座位前方；课堂讲课、附近对白、内心文字的显示区域彼此错开。字号已增大，长正文开启换行；测验和反思保留必要的题目、反馈及选择，扩大阅读与答案区域。开场说明、操作提示、重试和设置提示压缩为短句，教育解释与叙事对白保留原文。

常驻 Pause/Recenter 已从课堂、对白、测验和反思移到统一暂停菜单。无交互内容时，不显示按钮、控制器射线及落点光标；需要做选择或继续阅读时才启用。Quest 使用 B/Y 打开暂停菜单，Desktop 使用 Esc；回正与重启在暂停菜单中可用。

回忆的声音桥接参考影视的 J-cut：下一场声音先于画面进入，例如《拯救大兵瑞恩》开场通过海浪声连接墓园与诺曼底的剪辑方式。这里只借用剪辑思路，场景与素材仍为项目 placeholder。[Artlist 的示例说明](https://artlist.io/blog/j-cut-vs-l-cut/)、[Adobe 的 J-cut/L-cut 说明](https://www.adobe.com/creativecloud/video/post-production/cuts-in-film/l-and-j-cut.html)。

时间轴新增 `Enter Aaron's memory` Signal 轨，初始标记位于“Aaron?”开始处。标记触发后，会谈在最后两句期间逐渐收暗；约 0.45 秒后课堂录音低音量进入；遮盖下换到学生座位，再用约 1.7 秒显现课堂，录音保持连续并恢复正常音量。低视觉强度关闭边缘效果与桌面靠近，只保留柔和淡出和声音桥接。没有载入新关卡、白色闪光、画面扭曲或强制转动头显。

`MemoryTransition.asset` 提供淡出/显现时间、声音提前量、预听音量、边缘强度、桌面靠近距离与 VR 遮盖尺寸。调整最后两句对白的位置后，也应移动时间轴中的 Signal 标记。暂停和 GM 冻结整段过渡；重播、跳转和结束会取消旧遮盖、声音与完成回调。恢复入口为 **Prototype → 34 Separate information and subtitle presentation → 35 Prepare memory sound bridge and veil**。

专项验证入口为 `Tools/ExperienceFlow/VerifyReadingMemory.cs` 的 `Run`、`CaptionGeometry`，报告与截图在 `Builds/Verification/ReadingMemory`。已通过大字号说明/选项/测验、57 条课堂字幕及显示区域、回忆音画顺序、暂停/重播/跳转清理、完整 Desktop 与模拟双手柄 VR 流程；退出 Play 后控制台错误为 0。完整流程使用 `VerifyExperienceFlow.Desktop` / `.VR`；旧的仅淡出/移动镜头测试代表历史样式，回忆效果以新专项验证为准。真实 Quest 的阅读位置、音量和舒适度仍需佩戴验收。

内心文字已进一步调整：VR 中卡片中心在自然视线下方约 12°，距离约 1.64 米，约 2° 的小幅转头即可触发平缓跟随。老师字幕放在更低处，附近对白另占一行，三个区域互不重叠。Desktop 同样使用中下方的想法区和更低的老师字幕区。想法保留紫色斜体和 `Aaron's thoughts` 标签；关闭自动缩字及省略号截断，当前每次只显示一个分句，录音结束后保留约 .35 秒再淡出，下一句或新想法会替换旧文字。

这些位置保证默认坐姿下想法不挡老师的脸，尚未实现对场景中所有角色/物体的动态避让。布局通过场景中的 `VRClassroomUI` 的 `Rect Layouts`、`Subtitle Follow Angle`，及其引用的 `VRInterfaceLayout` 资源调整；停留时间在 `InnerThoughtPresentation` 上调整。`Prototype → 34` 会首次安装此版布局，重复执行保留配置。新增验证 `Tools/ExperienceFlow/VerifyThoughtReadability.cs` 的 `Run`，覆盖 Desktop/模拟 VR 下现有 18 段想法与 57 条讲课字幕的大字号适配、区域间距、视线角度、缓慢跟随、字幕共存、替换/暂停/结束清理；报告和截图在 `Builds/Verification/ThoughtReadability`。台词大幅加长后应重新运行此检查，实际 Quest 佩戴效果仍需确认。

### 注意力分级与返回老师（2026-11-14）

注意力事件不会转动 Desktop 或 Quest 的摄像机。导演已删除自动转向分支，旧 `AttentionPullController.Begin` 和 `AddGuidedYaw/Pitch` 仅保留无动作的兼容入口；即使禁用全部视觉提示也不会启用自动转向。此前已接入的 Desktop 叙事过场镜头、玩家主动观察与回正操作继续保留。

提示从空间声音和自然动作开始。未注意到目标约两秒后，`AttentionTargetVisual` 平滑提亮配置的角色/物体，手机通知屏幕才开始亮起；约 4.5 秒后进一步增强局部视觉和声音，粒子仅作为较弱的第三级补充。看向目标约 18° 范围并停留 .4 秒后，额外视觉逐渐消退，非对白刺激声减弱。手机振动、普通角色动作和时钟走动属于自然事件，不必等待第二级。当前物体、材质变化仍为 TEMP placeholder，可直接替换渲染器绑定，不依赖运行时对象名字。

音频增益统一由 `AttentionCueController` / `ComfortAudioOutput` 应用，想法开始时不再直接压低刺激音源并破坏分级增强。老师录音保留原始音源音量，默认混音增益下限为参与者对白音量的 .85，刺激增益上限 .65；参与者的音量选择仍生效，低声音强度进一步减弱效果声。老师和刺激的实际清晰度仍需 Quest Link 试听；这些数值不是耳机声压保证。

`ReturningToTeacher` 是可复用的事件收尾：停止原事件声音/动作/想法，以老师为唯一提示目标并继续播放讲课。约三秒后仍未看回时显示右上方的小提示；已看回且最短 .75 秒结束，未看回最长约六秒也会继续。若下一段本身是已编排的返回老师事件，则保留那段而不重复插入。全局开关、持续时间、局部视觉/粒子强度、混音在 `Resources/AttentionCues.asset` 中配置；每个 `AttentionDistraction.Return To Teacher` 可单独关闭自动收尾。暂停/GM 冻结计时，跳转、重播和结束清理旧提示、音频与材质覆盖。

场景迁移入口 **Prototype → 36 Unify attention cues and teacher return**，在已有 29/34/35 接线之后执行；重复执行保留已配置的参数与渲染器。新专项验证入口 `Tools/ExperienceFlow/VerifyAttentionMechanics.cs` 的 `Run` 与 `Bindings`，报告/截图在 `Builds/Verification/AttentionMechanics`。绑定检查确认所有目标都有渲染器、老师对应老师模型、不同目标不同时覆盖同一渲染器；车辆和背包通过明确的物体引用提亮。完整流程继续使用 `VerifyExperienceFlow.Desktop` / `.VR`；旧的自动偏转检查代表历史行为，不再是本版验收标准。

本版已通过注意力专项、渲染器绑定检查、完整 Desktop 与模拟双手柄 VR 流程，包括旧转向接口禁用、关闭视觉后的镜头保护、两级额外提示、音量限制、注视减弱、暂停、返回老师的注视/超时/跳转/重启清理。真实 Quest 的音量、提示观感和舒适度仍需佩戴确认。

### 反思与说明页阅读布局（2026-11-14）

反思卡片改用纵向布局组安排进度、题目、选择提示、答案及底部按钮。选择提示位于答案上方，提示字号 24、答案字号 32；文字行按实际换行高度排布，答案区域使用剩余空间。移除了这些子节点的旧绝对 VR 布局，Desktop 和 VR 使用同一套排列规则，避免“Optional · Choose one”压进最后一项。迁移由 **Prototype → 34** 自动安装，重复执行保留已迁移设置。

四条对话后的教育说明正文分别为 50、48、51、50 词，均为一页，保留短标题、独立困难标签和 Continue。`ConversationResponse.Primary Difficulty Label` 用于显示简短主标签；首次迁移采用原分类列表中排在首位的概念，原完整分类及正文不变，之后可在对白资源中独立编辑。说明时场景保持可见，背景遮罩为 .18 alpha。说明页不自动跳过，也不强制锁定 Continue；按每分钟 120 词作为设计估算，正文约需 24–26 秒，真实阅读时间因人而异。

验证入口 `Tools/ExperienceFlow/VerifyInformationReading.cs` 的 `Run`，报告与截图在 `Builds/Verification/InformationReading`；检查普通/大字号、两题及选中状态、Desktop/模拟 VR 的区域互斥和文字适配，并以逻辑画布模拟 16:9、16:10、4:3、2:1 比例。四条说明另检查词数、单一主标签、标题/正文/标签/按钮间距、可用的 Continue 和轻度背景暗化。

本版已通过该阅读专项及完整模拟双手柄 VR 流程；反思选项、说明 Continue、暂停、模式还原及后续结束流程均可正常操作。退出 Play 后控制台错误为 0；真实阅读速度与头显佩戴效果仍需实际体验。

### 后续过场与 VR 坐姿连续性

课堂结束回到教师视角、第一次测验后的会谈重现，以及第二轮对话/测验、反思、结束界面已按 VR 舒适度复查。VR 不执行 Desktop 的插值移动和旋转；确实需要更换角色座位时，先完全遮盖，再一次性移动坐姿 rig 并淡入。切换同一座位的场景状态或界面不会重新校准朝向，也不会因为玩家正转头而产生额外的 Desktop 过场运动。第一次进入 Aaron 回忆的原有声音桥接、边缘效果和揭示时间继续保留。

`QuestPreviewViewController` 在首次连接、玩家主动回正和跨座位叙事切换时，按目标座位对齐 XR Origin 的水平朝向和眼睛位置：老师面对 Aaron，学生面对黑板，panel 位于目标座位前方。跨座位切换只在全遮盖下发生，保持追踪相机的 local position/rotation 不变，抬头低头和侧倾继续由玩家控制。同一座位内的对话、测验和场景重现不会自动回正。

暂停、GM 或设置打开时，过场时间和遮盖透明度冻结，遮盖移到菜单画布下方绘制，避免突然撤掉遮盖露出新场景；恢复后继续淡变。场景接线入口 **Prototype → 37 Prepare transition pause and seated VR continuity**，重复执行保留原有时间参数。

验证入口 `VerifyTransitionComfort.VR` 使用实际 Quest provider 与 XROrigin 的位置计算及模拟追踪，逐帧检查换位时遮盖、目标朝向、panel 在前方、同座位朝向保留、暂停和取消；`VerifyTeacherPerspective.RigMath` 检查跨座位朝向对齐、追踪姿态保留与显式回正。结果和截图在 `Builds/Verification/TransitionComfort`，首次回忆回归继续使用 `VerifyReadingMemory.Run`。实际头显的舒适度仍需 Quest Link 佩戴确认。

本轮已通过实际 Quest 视角脚本的 rig 计算、模拟 VR 过场专项、首次回忆 Desktop 回归及完整模拟双手柄 VR 流程。专项记录的未遮盖 rig 换位数与 Desktop 镜头 API 调用数均为 0，并检查了全遮盖截图的实际场景像素及暂停菜单的显示层级；退出 Play 后控制台错误为 0。

以下第 1–7 步为之前各阶段的实现记录；当前操作和验证入口以上述文档修正版为准。

## 完整体验第 7 步：教师身份开场、最初会谈与课堂回忆（历史阶段记录）

**预览：Play → Begin。** 玩家现在一开始就在课后教室的教师座位，面对 Aaron；其他同学隐藏，讲台老师的几何外观隐藏，黑板显示 AFTER CLASS / Missing assignment。开场卡片明确玩家是 Aaron 的老师 Mr. Jason，并说明 Aaron 再次缺交作业。开场可看到卡片外的会谈环境，不再从学生身份说明或全黑背景开始。

Begin 后先播放五句线性会谈：老师询问缺交作业、Aaron 道歉、老师表示不理解原因，再以“Aaron?”和“Are you listening?”尝试唤回他的注意。Aaron 使用犹豫、回避的占位坐姿。当前只有文字，没有新正式录音；可以自动播放或点 Next，暂停与 GM 会冻结计时、声音和姿态。该段没有选择题，不生成首次/最终选择或作答次数记录；对话结果保留完成状态及开发重播次数。

会谈结束后淡出，在全黑时恢复课堂同学和黑板原文、隐藏 Aaron 并切到学生座位，再淡入 **Earlier, in Aaron's classroom** 身份提示。提示页等待玩家点击 **Listen to the teacher**，之后才启动原有讲课、独白和十段分心流程。转场和提示期间讲课保持停止；再次跳转或结束会取消旧回调。课堂后的第一次对话仍安排在完整课堂结束之后。

测验一后的 Return to meeting 会回到与开场相同的教师座位、Aaron 和课后环境。结束页 Restart Experience、GM Return to start、以及中途结束后重新 Begin 都会回到教师身份；开始新一轮时清空上轮学习记录。GM 原有 Start / restart classroom 与事件按钮仍可直接绕过开场。

**修改内容：**`Resources/ClassroomOpeningMeeting.asset` 是可编辑的线性会谈资源，使用 `ClassroomConversation` 的 `Linear` 模式，支持每句文字、时长、姿态和可选 AudioClip。`Resources/ExperienceFlow.asset` 中的 `Opening Stage`、Opening meeting、Classroom memory 配置开场入口、身份提示和目的地。原有枚举编号保持不变，新阶段追加在末尾；历史阶段跳转不会错位。开场背景说明在 PrototypeSession 的 Introduction Title / Text，初始位置与环境由 ClassroomPerspectiveController 的 Start In Meeting 控制。

**GM 新入口：Opening meeting / Classroom memory**，位于阶段列表上方。Next dialogue line 和 Replay dialogue 同样支持开场；两轮评估对话的分支、题库和记录保持独立。安装已保存，恢复入口为 **Prototype → 25 Prepare teacher opening and classroom memory**；已有开场对白资源不会被重新创建。

验证入口 `Tools/ExperienceFlow/VerifyOpeningMeeting.cs` 的 `VerifyOpeningMeeting.Run` 检查教师开场、自动/手动对白、线性录音完整播放与路由、暂停/GM、遮盖切座位、讲课启动门槛、返回原会谈、完整后半段、重启和中途跳转取消；报告与四张预览在 `Builds/Verification/Opening`。`VerifyExperienceFlow.Desktop` / `.VR` 已适配自然开场并覆盖开场到结束，实际 Quest 座位计算另由 `VerifyTeacherPerspective.RigMath` 检查，模拟测试不代替真实佩戴验收。

目前叙事主线已闭合。后续主要是 Quest 实机阅读/声音/舒适度走查、节奏与内容调整、正式角色/会谈美术和新增对白录音替换；舒适度/无障碍独立设置页和工作坊数据持久化尚未接入。

## 完整体验第 6 步：测验二、可选反思与结束回顾（2026-11-12）

**快速预览：Play → P → Quiz 2。** 也可以正常完成第二次对话后进入；P → Reflection / Experience complete 可直接测试反思与结束页。当前后半段已接通：第二次对话 → 测验二 → 反思 → 结束页 → 可选概念回顾／结束／重新开始。仍通过 Quest Link 开发，继续使用现有几何教室、纯色面板与字体作为 placeholder，没有新增正式美术或录音。

- **测验二：**四道单选题，一次一题、无倒计时，每个答案都有反馈。答错点击 Try again 重试当前题，答对后继续。题目检查开始/组织任务的困难、task paralysis 与 time blindness、一个具体起点的作用，以及类似情境中的支持性回应。题库在 `Resources/ClassroomQuizTwo.asset`，流程中的两次测验通过各自章节的 `Quiz` 引用配置。
- **反思：**两道可跳过、不判分的选择题，不要求文字输入。第一题单选，第二题支持多选，可同时选择“询问困难”与“帮助确定一个起点”；再次点击已选卡片可以取消。可点击 Skip question，也可以不选答案直接 Continue / Finish reflection。无选择或主动跳过会明确记录为 Skipped，不会生成默认答案。单/多选和是否可跳过均由 `Resources/ClassroomReflection.asset` 控制。
- **结束页：**提供 End Experience、Review Key Ideas 和 Restart Experience，并展示一个可选的带领者讨论问题。回顾包含七张短卡，覆盖四个困难标签、询问障碍、一个可执行步骤和避免责备，可随时返回结束页。内容与按钮文案在 `Resources/ClassroomEnding.asset`。编辑器里的 End Experience 显示结束提示并保持 Play 方便测试；Windows 播放器里会退出应用。Restart Experience 回到当前教师身份开始页，并清空本轮对话、测验与反思记录。

**数据与状态：**`LearningQuizController.ResultsByQuiz` 按 `quizId` 分别保存两份测验的首次/最终答案、每次尝试、有效作答时间、正确状态和开发跳过标记；第二份测验不会覆盖第一份。`ExperienceEndingController.Results` 保存反思选项 ID、跳过标记和有效作答时间，反思不设正确答案。记录只在本次运行内存中保留，回顾概念时保留，完整重启时清空；没有磁盘保存或上传。暂停、GM、转场和阅读反馈不计入作答时间。

**交互与 GM：**测验与反思均支持暂停/恢复及回正；结束和回顾仍使用任一手柄射线＋扳机。结束页不会被 Space / Continue 意外重新启动。GM 的 Skip question 自动作用于当前测验，Reflection 和 Experience complete 阶段按钮可跳过后续流程；跳转后会关闭旧面板和取消待完成的转场回调。

接线已保存在主场景；恢复入口为 **Prototype → 24 Prepare quiz two reflection and ending**，重复运行保留已有题库和文案。`ExperienceEndingController` 管理反思和结束界面，`LearningQuizController` 由流程传入题库。后续需替换的资产：测验/反思/结束面板与按钮美术、可选题目和回顾旁白、正式会谈场景和角色动画；本步不依赖这些素材。

验证入口 `Tools/ExperienceFlow/VerifyEnding.cs` 的 `VerifyEnding.Run` 覆盖四题及所有反馈、重试、两份记录独立、反思单/多选/跳过、重复点击保护、结束/全部回顾/返回/重启、暂停与 GM、转场取消和配置不被修改；报告与五张预览在 `Builds/Verification/Ending`。`VerifyExperienceFlow.Desktop` / `.VR` 已覆盖完整后半段与模拟双手柄。真实 Quest 双眼可读性和舒适度仍需佩戴检查。

教师身份开场、最初会谈与进入 Aaron 课堂回忆的过渡已在第 7 步接入。

## 代码整理与当前维护入口（2026-11-12）

本次只整理已有功能，未新增剧情。流程、通用界面文本、角色音源路由和 VR 布局已从控制代码中拆开；课堂事件的录音引用、顺序和时间表保留。整理前的 Scripts、Resources、主场景、README 和流程验证工具备份在 `Builds/Verification/CodeMaintenance/BeforeRefactor.zip`。

| 代码职责 | 当前入口 | 修改位置 |
| --- | --- | --- |
| 会话、暂停、课堂开始/结束、菜单显示 | `PrototypeSession` | Inspector 引用、开场文案和提示时长；共享文案见下方配置 |
| 章节推进与转场调度 | `ExperienceFlowController` | `Resources/ExperienceFlow.asset`：章节类型、下一阶段、转场环境、卡片文字、两轮对话资源 |
| 课堂事件、讲课/独白/同学声音、音量压低 | `ClassroomExperienceDirector` | 场景中的事件数组、混音与阅读/等待时长参数 |
| 两轮对白、选择、后果、解释、局部重试和内存记录 | `ClassroomConversationController` | `ClassroomConversationOne.asset` / `ClassroomConversationTwo.asset`；角色字段与显示名字独立 |
| 测验作答、反馈、当前题重试与独立内存记录 | `LearningQuizController` | `ClassroomQuizOne.asset` / `ClassroomQuizTwo.asset` |
| 可选反思、结束页及概念回顾 | `ExperienceEndingController` | `ClassroomReflection.asset` / `ClassroomEnding.asset` |
| Desktop / Quest Link 生命周期及观察输入 | `ExperienceModeController`、Desktop / Quest view | 原有 Inspector 参数；不改变头显追踪生命周期 |
| 教师/学生座位、淡出和课后环境恢复 | `ClassroomPerspectiveController` | 座位/场景对象引用、转场时长、课后黑板文字 |
| VR 菜单、字幕布局与 Desktop 恢复 | `VRClassroomUI` | `VRInterfaceLayout.asset` 和组件上的目标引用、布局/字号数组、暂停 InputAction |
| 通用 UI 文案 | `ExperienceUIContent` | `Resources/ExperienceUI.asset`；按钮、反馈格式、设备说明、哼唱字幕等 |
| 开发跳转 | `DeveloperFlowPanel` | P / Esc 默认保持不变，可在 Inspector 改键；仅编辑器/Development Build 开放 |

清理内容：删除已失效的已实现场景占位说明、重复的章节分支与停止调用；移除控制器内的默认第一轮对话资源，统一由流程配置提供；合并三处 EventSystem 清除选择逻辑和两处占位按钮创建逻辑；VR 不再通过对象名称或层级路径查找控件。对话音源按 `ConversationSpeaker` 角色路由，因此可修改显示名字而不改变 2D 老师/3D Aaron 音源。保留原组件 GUID，旧 `conversationOne` 字段通过 `FormerlySerializedAs` 迁移。

**配置恢复/校验：Prototype → 23 Migrate runtime configuration and validate references。** 已应用并保存到主场景。迁移仅为缺失的配置创建初始资源，保留已有资产内容和 Inspector 调整；历史搭建菜单在保存前也会补上配置引用。对白角色进行一次有版本号的旧数据迁移，后续修改显示名字不会重新推断角色。章节配置检查重复 ID、缺失目标和环路。

**硬编码边界：**正式流程的文案、章节目的地、音源角色、场景对象和 VR 设计参数使用资源或序列化字段；调整这些内容不需要修改播放代码。0/1、角度转换、Unity shader 属性名、诊断信息等属于算法或 API 契约。`Scripts/Editor` 中的场景路径、初始台词和几何 UI 样式是明确的临时搭建/迁移模板，只在手动执行菜单时使用；运行时不调用这些模板。`AaronConversationPose`、`PlaceholderCharacterMotion`、`ClassroomPropMotion` 及提示图形是明确的临时几何表现，替换正式角色/美术时应改接动画和资产。

`PhoneLookController` 仍被历史手机搭建链引用；特写窗口、方向光和粒子群仍是可切换的注意力实验；旧阶段搭建菜单存在调用依赖。这些均保留，未按“当前场景未启用”误删。新剧情请沿用配置资源和现有播放控制器，不向播放代码添加场景名称判断或内容台词。

验证工具：`VerifyExperienceFlow.Desktop` / `.VR` 检查完整流程与双手柄；`VerifyConversationOne.Run`、`VerifyQuizOne.Run`、`VerifyMeeting.Run` 检查各分支；`VerifyConfiguration.Run` 实际修改运行时配置副本，验证显示名字与音源解耦、流程目的地可改、UI 重命名后引用有效及 VR 尺寸可改；停止 Play 后的 `VerifyConfiguration.Authoring` 检查迁移幂等性和配置引用保留。`VerifyRefactorBaseline.py` 比较整理前备份：613 个场景物体、467 个 Transform、2 个场景相机、14 个 AudioSource、全部分心事件数据和原脚本 GUID 保持一致。报告保存在 `Builds/Verification/CodeMaintenance` 及各功能目录，不等于真实 Quest 舒适度验收。

课堂录音回归使用 `Tools/PrototypeAudio/VerifyParticipantRecordings.cs`：九段独白、18 处分句、三位同学对白、笔→背包、完整汽车/喷嚏/哼唱、自然收尾和重新开始通过。验证只跳过讲课中的等待区段，不修改场景时间表；现有报告路径仍为 `Builds/Android/ParticipantRecordings-Verification.txt`，本次仅在 Desktop 编辑器播放，未生成 Android 包。

## 完整体验第 5 步：返回课后谈话与第二次对话（2026-11-11）

**预览：Play → P → Return to meeting → Continue。** 也可直接选择 **Conversation 2**，或正常完成 Quiz 1。测验一完成后，画面淡出，在全黑遮盖下隐藏其他同学、将黑板换为 AFTER CLASS / Missing assignment，再淡入原有教师座位。提示“Same moment. A different understanding.”，明确玩家回到本来与 Aaron 谈论缺交作业的时刻；点击 Continue 开始第二轮对话。转场可暂停，GM 跳转和结束会取消旧回调。

第二轮复用现有 Aaron 几何模型、教师座位、文字面板和音源。Aaron 说明难以开始、时间流失以及害怕老师失望，随后显示两个同样式的回应：

- **manage it better / start earlier**：Aaron 低头、回避，回答“I'll try harder next time”；解释页说明他仍缺少具体起点，点击 **Try again** 只重播本段。重复选择也可继续重试。
- **choose the first step together**：Aaron 姿态放松，提出读第一题并写下几个想法，老师确认并约定再检查；解释页点击 **Continue** 进入第 6 步的 Quiz 2。首次选中无需重试。

**修改内容：**`Assets/Resources/ClassroomConversationTwo.asset` 配置开场对白、回应、后续对白、姿态、解释、阅读时长和可选录音。没有接入新的正式录音。当前用坐姿变化表示后果，完整离场行走动画待角色素材到位后接入。两轮仍使用同一个 `ClassroomConversationController`，按不同 `conversationId` 保存独立的运行内存结果（`Results`），包含首次/最终选择、尝试次数、各次有效决策时间和完成状态；进入第二轮不会覆盖第一轮。GM 重新进入某一轮只重置该轮；回到开始或结束后重新开始课堂会清空整轮对话结果。无磁盘保存或上传。

**GM：**已有 Return to meeting / Conversation 2 阶段按钮现已接通；**Next dialogue line** 和 **Replay dialogue** 自动作用于当前轮次，状态显示当前章节、对白阶段和尝试次数。暂停、GM、录音和局部重试规则与第一次对话一致。跳回课堂、Conversation 1 或 Quiz 1 时，通过遮盖转场恢复其他同学原先的可见状态及黑板原文；恢复不会强制启用原本停用的同学。

接线已保存；恢复入口为 **Prototype → 22 Prepare return to meeting and second conversation**，重复运行保留已有第二轮对白资源。会议环境参数在 **Experience → Classroom Perspective Controller** 的 `Meeting Hidden Objects`、`Context Board`；当前复用课后空教室，后续可替换为独立会谈空间。待替换资产包括：课后会谈场景、Aaron 正式角色与犹豫/回避/放松/离场动画、老师与 Aaron 两轮对白录音、转场文字及对话界面美术；当前均使用 placeholder。

验证入口 `Tools/ExperienceFlow/VerifyMeeting.cs` 的 `VerifyMeeting.Run`，报告和四张预览在 `Builds/Verification/Meeting`；覆盖第一轮＋测验一交接、全黑时切换环境、暂停/GM、转场早期/后期取消、第二轮两分支与重复重试、两轮记录互不覆盖、可选录音和课堂恢复。完整流程与模拟双手柄入口仍为 `VerifyExperienceFlow.Desktop` / `.VR`。真实 Quest 双眼阅读与舒适度仍需佩戴确认。

测验二和反思/结束内容已在第 6 步接入，开场的教师身份介绍和最初会谈见第 7 步。

## 完整体验第 4 步：测验一、逐题反馈与重试（2026-11-11）

**预览：Play → P → Quiz 1。** 也可完成第一次对话的支持性回应，在解释页点击 Continue 自然进入。测验沿用教师座位，显示三道单选题，一次一题、每题四个选项，没有倒计时。背景教室保留并暗化，课堂讲解和分心流程停止；可用鼠标或任一手柄射线＋扳机作答，Recenter view / R 回正，Pause / stop 或 B / Y 暂停。

- 每次选择后显示所选答案和对应解释。答错点击 **Try again** 只重试当前题，答对点击 **Next question**；最后一题答对后点击 **Continue**，进入上方第 5 步的 Return to meeting。答案页与反馈页均等待操作，Continue / Space 不能绕过未答题目。
- 首次答案、最终答案、各次作答与有效决策时间保留在本次运行内存中；暂停、GM、转场与阅读反馈的时间不计入作答时间。重试保留首次答案，重新进入 GM 的 Quiz 1 则开始新一轮。未写入磁盘或上传。
- **GM 新按钮 Skip question** 跳过当前题，最后一题跳到下一阶段。跳过会单独标记为 DeveloperSkipped，不会生成答案或伪装为答对；正式发布包不可使用。GM 状态显示题号、答题/反馈状态及当前题作答次数。

**题库配置：**`Assets/Resources/ClassroomQuizOne.asset` 包含题目 ID、问题、答案 ID、答案内容、正确标记和每个选项的反馈。题目数量可改，每题支持 2–4 个选项且必须恰好一个正确答案；重新安装保留已有题库。当前三题基于 UX 文档，分别检查 Aaron 隐瞒困惑的原因、保持并返回指令的困难，以及一个当前步骤的作用。内容仍可调整。

本步继续使用现有字体、纯色卡片和几何教室，没有新增正式美术、音效或录音。未来可替换资产：测验面板及按钮样式、通用答题/反馈图标、可选题目旁白及对应文本。颜色不承担唯一的正确/错误提示，当前使用明确的文字标题和解释。

接线已保存到主场景；恢复入口为 **Prototype → 21 Prepare first learning quiz**。`LearningQuizController` 与 `ClassroomQuiz` 可复用于后续测验。验证入口 `Tools/ExperienceFlow/VerifyQuizOne.cs` 的 `VerifyQuizOne.Run`，结果及三张预览在 `Builds/Verification/QuizOne`；完整流程与模拟双手柄验证仍使用 `VerifyExperienceFlow.Desktop` / `.VR`。真实 Quest 阅读距离、双眼效果和舒适度仍需佩戴检查。

返回原始谈话及第二次对话已在第 5 步接入，测验二和反思见第 6 步，教师身份开场见第 7 步。

## 完整体验第 3 步：第一次对话分支、后果与局部重试（2026-11-11）

**预览：Play → P → Conversation 1。** 切到教师座位后，自动播放老师询问与 Aaron 回答的文字对白，随后显示两张回应卡片。两张卡片使用相同样式，选择前不标好坏，也没有倒计时。当前新增对白以文字和几何人物动作为 placeholder，没有接入新的正式录音。

- 选择“you need to pay attention / everyone else…”：老师说出所选回应，Aaron 低头、回避并说自己明白；随后显示解释页，点击 **Try again** 只重播本段对话，不重播课堂或重新切换座位。再次选择同一回应也可继续看到后果和解释，不会卡住。
- 选择“Would it help if I repeated the current step?”：Aaron 承认没跟上，老师提供一个当前步骤，Aaron 转向纸张并做开始书写的占位动作；解释页点击 **Continue** 进入上方第 4 步的 Quiz 1。首次就选择该回应时不要求重试。
- 普通对白会按文字长度自动推进，也可点击 **Next** 提前进入下一句；接入录音后会等待完整录音及短暂阅读时间。解释页和选择页始终等待操作，不能用 Continue / Space 跳过选择。
- 暂停与 GM 会同时冻结对白计时、录音和人物姿态，恢复后接着播放；退出、跳到其他阶段、返回课堂会清理录音、暗化层和人物姿态。

**修改内容：**`Assets/Resources/ClassroomConversationOne.asset` 是可编辑的对话配置，包含开场对白、两种回应、各自后续对白、结束姿态、解释和能否继续。所有台词、时长和可选 AudioClip 都在该资源中编辑；重新运行安装菜单会保留已有配置。老师录音从玩家位置播放（2D），Aaron 录音从头部位置播放（3D）。`Seconds = 0` 的无录音对白按文字长度估算，最少 3 秒；有录音时以录音长度为准。

首次选择、最终选择、每次选择对应的尝试次数和有效决策时间仅保存在本次运行内存中，重试不会覆盖首次选择；暂停时间不计入决策时间。没有写入磁盘、上传或接入工作坊评估存储。重新进入 Conversation 1 开始一轮新测试时清空这些记录。解释和台词当前是原型内容，后续仍可修改并按设计文档安排内容审阅。

**GM 新按钮：**`Next dialogue line` 立即跳过当前对白句；`Replay dialogue` 在当前教师座位重播对话并保留本轮首次选择。原有 `Conversation 1` 阶段按钮则开始一轮全新对话。面板状态显示当前对白阶段、尝试次数和首次选择 ID；下一句按钮在选择/解释页禁用，需要实际选择回应或使用已有阶段跳转按钮。

安装已保存到主场景；恢复入口为 **Prototype → 20 Prepare first conversation branches**。`ClassroomConversationController` 管理对话状态，`AaronConversationPose` 仅适用于现有几何模型的轴点，替换带骨骼角色时需改接自己的动画。第二轮在第 5 步复用该内容格式和控制逻辑；测验一见第 4 步。

验证入口 `Tools/ExperienceFlow/VerifyConversationOne.cs` 的 `VerifyConversationOne.Run` 覆盖两条分支、重复重试、首次选择保留、暂停/恢复、可选录音、GM 下一句/重播/离开和内容不被修改；结果与三张预览在 `Builds/Verification/ConversationOne`。原有流程和教师视角检查已适配完整对话，模拟双手柄验证了选择、重试、继续及 Desktop 恢复后的动态文字保留。编译和编辑器验证不代替真实 Quest 可读性、声音与舒适度测试。

## 完整体验第 2 步：教师视角与 Aaron 占位角色（2026-11-11）

课堂结束后，现在会通过柔和淡出切换到教师面对 Aaron 的座位。Aaron 坐在原来的玩家座位，复用现有学生的几何占位模型，使用深蓝衣服和 AARON 姓名牌。教师视角下隐藏原讲台老师的占位外观；返回学生视角时隐藏 Aaron、恢复讲台老师。仍使用原有活动相机和 AudioListener，VR 只移动/转动 XR Origin 来切换座位，不写入追踪相机的局部位置或旋转。

**快速预览：**Play → **P → Conversation 1**，等待约 1.2 秒的淡出/淡入，即可从教师座位看 Aaron；也可正常完成课堂，或使用 **Finish classroom > Conversation 1**。底部面板不遮挡 Aaron 的脸，Desktop 可以拖动观察；Recenter view / R 回到当前教师座位的正前方。Pause / stop 可暂停。本步骤最初的 Continue 占位入口已由上方第 3 步的对白、选择与解释流程替换。教师身份开场和最初会谈已在第 7 步接入。

**返回课堂：**GM 中选择 Start / restart classroom 或任一事件，会先淡出、恢复学生座位，再开始课堂或指定事件；转场期间不提前播放讲课。P / Esc / B / Y 与暂停菜单仍可使用。暂停或打开 GM 时转场计时冻结、黑幕隐藏以便操作；关闭后继续。再次跳转或结束会取消旧转场回调，避免稍后突然切回旧视角。回到开始会恢复第 7 步配置的教师座位与课后环境。

参数在 **Experience → Classroom Perspective Controller**：Fade Out Seconds = 0.45、Black Hold Seconds = 0.12、Fade In Seconds = 0.6。学生座位继续使用 `VRSeatAnchor`；教师座位在 `ExperienceSeats/TeacherConversationSeat`，当前 `(1.15, 1.22, 0.8)`，朝向 Aaron，两者水平距离约 2.26 米。Aaron 位于 `PlaceholderArt/People/AaronPlaceholder`，仅教师视角显示；替换美术时保留该根节点。教师观察点可以在停止 Play 后调整，重新运行安装菜单不会重置已存在的座位或模型。

接线已保存在主场景；恢复入口为 **Prototype → 19 Prepare teacher perspective and Aaron**。验证脚本为 `Tools/ExperienceFlow/VerifyTeacherPerspective.cs`：Play 后使用 Unity CLI 的 script run，入口 `VerifyTeacherPerspective.Run` 检查淡出切换、人物距离/可见范围、暂停、转场早期/后期取消、GM 跳回指定事件及重试；`VerifyTeacherPerspective.RigMath` 检查实际 Quest 控制器的 XR Origin 座位计算，确认追踪相机局部姿态不变。上一阶段的 Desktop / 模拟双手柄流程检查已适配转场，并验证教师小面板的真实 XR 射线点击路径。结果和预览在 `Builds/Verification/TeacherPerspective`，实际 Quest 双眼显示及舒适度仍需佩戴验收。

## 完整体验第 1 步：流程控制与 GM 面板（2026-11-11）

当前课堂完成后**不再直接结束整轮体验**，而是进入第一次对话阶段。后续顺序为第一次对话 → 测验一 → 返回课后谈话 → 第二次对话 → 测验二 → 反思 → 整轮结束。第一次对话见第 3 步，测验一见第 4 步，返回课后谈话与第二次对话见第 5 步；测验二、反思和结束/回顾见第 6 步。教师视角切换及 Aaron 占位角色见上方第 2 步；第 7 步已在课堂前补上教师开场、最初会谈和进入课堂回忆的转场。第一次对话安排在回忆中的课堂结束后，后续再回到开场的课后谈话；开发继续使用 Quest Link，暂不做一体机版。

`ExperienceFlowController` 管理外层阶段，`ClassroomExperienceDirector` 继续管理现有十段事件。课堂的自然结束通过 `PrototypeSession.ClassroomCompleted` 交给外层流程；`SessionEnded` 只表示结束或主动退出整轮体验。离开课堂会停止声音、字幕、提示和车辆，并复位人物及道具姿态。旧场景没有外层控制器时仍按原方式结束。下方旧记录中的“课堂自动结束”以本节为准。

**GM 使用：**打开 `Assets/Scenes/ClassroomPrototype.unity`，Play 后让 Game 窗口获得键盘焦点，按 **P** 打开或关闭面板，**Esc** 也可关闭。在 Quest Link 中可由电脑键盘按 P 打开，再用任意手柄射线＋扳机点击；B / Y 在 GM 打开时关闭面板。面板只在 Unity 编辑器和 Development Build 可用，普通发布包不可打开。

- **FLOW STAGES：**回到开始、开始/重播课堂、直接进入各后续阶段、跳到整轮完成页。
- **Skip event / next event：**清理当前事件并立即播放下一段；已在最后一段时直接进入第一次对话。
- **Play current event now：**跳过等待和讲课进度门槛，从头播放当前事件。正在事件中点击也会重播该事件；已在收尾等待时重播最后一段。
- **Finish classroom：**直接完成课堂，进入第一次对话。
- **JUMP TO EVENT：**直接播放任一事件；从开场、结束页或后续阶段也可使用。
- **Stop session：**结束当前整轮体验。所有跳转按钮点击后关闭 GM。

打开 GM 会暂停正在播放的内容，关闭时只恢复由 GM 发起的暂停；如果打开前已经手动暂停，关闭后仍保持暂停。在占位页打开/关闭 GM 不会推进阶段。GM 中不能用 Continue / Space 绕过暂停。跳转不会修改事件台词、音频引用、时间表或场景模式，也不会记录学习数据。重复跳到同一事件会重置注意力提示计时。

安装接线已保存在场景中，无需重复安装。需要重新接线时，停止 Play 后使用 **Prototype → 18 Prepare experience flow and GM panel**；它复用已有面板和组件。

验证入口：在工程根目录、Desktop 模式进入 Play 后运行 `unity command script run --caller plugin --skill unity-cli --file Tools/ExperienceFlow/VerifyExperienceFlow.cs --entry VerifyExperienceFlow.Desktop --format json`。模拟 VR 检查将 entry 改为 `VerifyExperienceFlow.VR`。结果位于 `Builds/Verification/ExperienceFlow`；覆盖 P 输入、按钮范围、开场/课堂/占位页暂停、十段跳转、音频/车辆/提示清理、真实结尾对白后的课堂完成事件、占位流程、结束和重试，以及模拟左右手柄射线点击和 Desktop 布局恢复。离屏截图只用于布局检查，不代替真实 Quest 双眼显示与舒适度验收。

2026-11-10 当前实验：**松散的方向性粒子群（PC）**。粒子形成大致的弯曲尖括号趋势，不再排列成两条清晰直线。通过错开的运动相位、宽粒子带、中央填充与轻微漂移打散轮廓，避免形成明确箭头或尖端；保持向目标方向流动、前端淡出后端淡入。保留48个小光点，尺寸0.011。强制转向、方向光和特写窗口停用；当前场景为Desktop。已通过编译和运行截图检查：Builds/Verification/SwarmHint/LooseSwarm.png。

2026-11-09 粒子群实验基础说明：**声音＋运动粒子群**。参考 [HiveFive 作者演示](https://uwe-gruenefeld.de/pub/hivefive-video.mp4) 的运动粒子群表现，自行实现教室适配版；不使用作者的生物运动数据，不宣称复现论文算法或研究效果。

48 个暖金色光点以不同轨迹持续运动。目标不在视野内时，粒子群从靠近视野中央的侧边向外移动；玩家转头让目标进入视野后，粒子群逐渐移到目标前方聚集。只移动粒子，不转动主摄像机；Desktop 鼠标拖动和 VR 头部追踪共用同一实现。笔→背包沿用现有分句切换。现有声音、菜单位置和剧情顺序保持原配置。

**当前参数：Experience → Attention Swarm Hint**：`Particle Count = 48`；`Particle Size = 0.011`（随距离缩放）；`Angular Radius = 0.15`（粒子群范围）；`Motion Speed = 1.4`；`Peripheral Angle = 27°`；面向目标 `15°` 范围内持续 `1.2s` 后确认，至少显示 `2s`；`Maximum Seconds = 12s`；淡入淡出 `0.65s`。暂停隐藏并冻结运动，结束清理，未转头不阻塞剧情。采用单个动态网格及支持双眼实例化的 URP shader，不增加摄像机、AudioListener 或 UI 射线拦截层。实际头显视觉强度和舒适度仍需 Quest 测试。

**切换对比：**停止 Play 后，仅启用 `Attention Swarm Hint`、`Attention Direction Hint`、`Attention Closeup Window` 中的一个。现在场景选择 Desktop，可直接 Play → Begin 测试；头显测试前改 Requested Mode 为 VR。安装/验证脚本在工程根目录 `Tools/VRMigration/InstallSwarmHint.cs`、`VerifySwarmHint.cs`。

以下为上一版方向光提示说明（组件现已停用）：现有事件声音播放时，视野侧边出现暖黄色光晕和小方向标记；玩家朝目标方向观察后淡出。

**参数：**在 Experience 的 `Attention Direction Hint` 组件调整。默认侧边角度 `Peripheral Angle = 32°`（VR），目标朝向范围 `Acquired Angle = 18°`，持续朝向目标 `Acquired Seconds = 0.3s` 后消失，最多显示 `Maximum Seconds = 8s`，淡入淡出 `Fade Seconds = 0.35s`。一次目标确认后不会因再次转开而反复提示；没转向时剧情照常继续。暂停隐藏并冻结提示计时，继续后恢复，结束清除；提示不阻挡手柄/鼠标点击。现有录音、空间音源及音量保持原配置。

**切换实验：**停止 Play 后停用 `Attention Direction Hint`；若要回看特写窗口，再启用 `Attention Closeup Window`，不要同时启用两者。两者均停用时 Desktop 恢复原有自动转向、VR 恢复自由转头和旧提示。当前场景选择 Desktop，直接 Play → Begin 后拖动鼠标可试；头显测试前将 Requested Mode 改为 VR。

已通过编辑器运行检查：帧推进、背后左侧目标方向、摄像机不被转动、暂停/继续、VR 空间层位置、不拦截 UI、朝向目标后淡出且不重复出现、更换目标后重置、超时与结束清理。验证脚本位于工程根目录 `Tools/VRMigration/VerifyDirectionHint.cs`；VR 空间分支使用模拟头部提供器检查，实际双眼显示、声音方向感和舒适度仍需 Quest 实测。

## Desktop / VR 模式使用

打开 `Assets/Scenes/ClassroomPrototype.unity`，选中 Hierarchy 的 **Experience → Experience Mode Controller → Requested Mode**，在进入 Play **之前**选择模式：

- **Desktop**：无需头显，Play → Begin。按住鼠标左键拖动观察，R / Face teacher 回正，Esc / Pause 暂停，Continue 继续。不会启动 OpenXR。
- **VR**：先在头显中进入 Quest Link，再按 Unity Play；连接成功后由头显控制观察。未连接或未获得追踪时，Console 会说明原因并回退到 Desktop。重新连好后停止 Play 再运行。
- 暂停、结束和开场只控制剧情交互，不停用相机或追踪组件。Desktop 暂停时停止拖动以便操作菜单；头部追踪接口独立于剧情状态。
- 当前特写实验暂时代替 Desktop 的自动视线引导；十段事件、录音、分句、时间门槛和混音参数保留。窗口在 Cue 阶段出现，随后直接进入内容，不再等待原有转头耗时。

`ClassroomViewController` 是剧情使用的统一观察接口；`ExperienceModeController` 负责选择控制器并转发事件。`StudentSeat/AttentionOffset/Main Camera` 上的 `DesktopLookController` 负责鼠标观察。`PhoneLookController` 仅保留给历史场景，当前主场景已移除该组件。开场的背景说明保存在 `PrototypeSession > Introduction Text`，操作说明按实际运行模式追加；结束页也使用对应设备的说明。

菜单 **Prototype → 14 Prepare Desktop and VR modes** 可重新接线，保留已存在的 Desktop 参数与模式设置。首次迁移已执行，无需重复安装。

## Quest Link 预览步骤

1. 在电脑打开 **Meta Horizon Link**，连接头显数据线。首次设置时，在 **Settings → General → OpenXR Runtime** 将运行时设为 Meta；本机已确认使用 `E:\Meta Horizon\Support\oculus-runtime\oculus_openxr_64.json`，以后通常不需要重复修改。
2. **先戴上头显并启动 Link，再启动 Unity Play。** 在头显按 Meta 键打开导航栏，进入快捷设置/快捷控制，选择 **Link / Quest Link → 这台电脑 → Launch / 启动**，进入电脑 Link 环境。仅插线或允许 USB 文件访问还未完成此步骤。[Meta 官方连接说明](https://www.meta.com/help/quest/509273027107091/)。
3. 在 Unity 打开 `Assets/Scenes/ClassroomPrototype.unity`，确认当前平台为 **Windows**。本项目已配置 Windows OpenXR、Touch 手柄 Profile 和 Direct3D 11，无需安装 APK。**Initialize XR on Startup 不勾选是有意的**：模式控制器只在 VR 模式手动启动 XR。[Unity Link 说明](https://docs.unity.cn/Packages/com.unity.xr.meta-openxr@2.1/manual/get-started/link.html)。
4. 在停止 Play 的状态下，将 **Experience → Experience Mode Controller → Requested Mode** 设为 **VR**。坐好并看向希望作为正前方的方向，保持头显戴在头上，再按 **Play**。Console 出现 `Quest VR preview ready: ...` 表示真实追踪已就绪；启动时会校准到开场的教师座位。
5. 用任意手柄的食指扳机点击 **Begin Experience → Begin story**；中间的舒适度页面可以调整设置、练习选择。右手 **B** / 左手 **Y** 打开暂停或返回上一级，暂停页有 **Reset seated view**。电脑键盘 **R** 可回正，**P** 可打开开发者 GM 面板。
6. 结束测试时先停止 Unity Play，再退出 Link 或拔线。若出现 `Running Desktop preview` 或头显里没有项目画面，先确认已进入 Link 且头显有追踪，再停止 Play、重新 Play；连接完成后，已经回退到 Desktop 的那一轮不会自动变成 VR。

开场/暂停/结束菜单固定在当前座位正前方约 2 米，不随头部旋转、倾斜或移动；需要时通过暂停页或电脑 R 主动回正。菜单背景接受射线检测但不触发按钮，黄色光标表示背景，绿色光标表示可用按钮。射线只在菜单、选项、说明、测验、反思等交互页面启用，课堂和自动对白时关闭。当前故事入口、字幕、想法文字及 TEMP 配音以上方文档修正版为准：想法在视线下方约 12°，字幕距离约 1.6 米，约 2° 的转头开始平缓跟随。VR 不执行自动转向或开场抬头动画；摘下头显或丢失追踪会暂停剧情，重新戴好后手动继续。

布局参数在 **Experience → VR Classroom UI**：`Menu Distance`、`Menu Seat Anchor`、`Subtitle Distance` 和 `Subtitle Follow Angle`。它复用现有 UI 与剧情引用，运行时按模式切换；Desktop 仍保留原 Overlay 布局和鼠标操作。分心提示圈已使用空间面板坐标计算，避免继续套用手机屏幕尺寸。面板渲染在场景物体之上，以免桌椅挡住文字和按钮。

**BoardText** 是 `PlaceholderArt/Room/BoardText` 上的 TextMeshPro 3D 文字：已对齐实际黑板中心 `(0, 2.05, 5.64)`，与黑板表面相距 3 厘米；文字区为 4.8 × 1.4 米，自动字号范围 3.2–4，保持原文。它保留场景深度遮挡，不跟随头部。专用材质 `Art/Prototype/Materials/BoardTextVR.mat` 和 `Classroom/VR Text` shader 加入实例化双眼渲染支持，不修改默认字体材质。之后移动/替换黑板时，可以重新运行 **Prototype → 16 Prepare VR menus and subtitles** 对齐现有黑板；该菜单也可恢复手柄/UI 接线。

## 第 3 步验收与代码整理（2026-11-05）

用户已确认真实 Quest 手柄可以正常点击，黑板文字此前也已确认正常。主菜单固定于座位正前方；射线使用真实命中光标，黄色代表背景，绿色代表可用按钮。第 3 步交互基础已完成，完整剧情的 VR 注意力引导、舒适度和性能仍待下一步验收。

已移除临时输入记录器、一次性射线/按键探针，以及检查旧菜单跟随行为的重复测试；不会再自动写入输入诊断日志。旧日志和验证报告保留为历史证据。当前菜单回归入口为 `Tools/VRMigration/VerifyFixedMenu.cs`：`PrepareDesktop` 在 Edit 模式准备，进入 Play 后运行 `Run`，检查双手点击、固定菜单、真实落点光标、追踪丢失/恢复和 Desktop 布局恢复。运行结束后停止 Play，并用 `InspectQuestLink.Prepare` 恢复保存的 VR 模式。测试为模拟输入，不能代替真实头显舒适度和性能验收。

保留的工具入口：

- `InspectQuestLink`：设置 VR 模式、检查实际 Link 连接。
- `InstallAndVerifyDesktop` / `InstallAndVerifyVRUI`：安装接线及验证；日常运行不需要重复安装。
- `VerifyQuestPreviewSettings` / `VerifyQuestPreviewModes`：XR 配置和模式切换检查。
- `VerifyViewModes` / `VerifyVRDesktopRegression`：视角输入、暂停、回退与追踪保护检查。
- `InspectClassroomUI`：只读检查 UI 层级与布局。

旧 `PhoneLookController` 与分阶段搭建工具仍有明确引用关系，因此保留；它不挂在当前主场景上。不要单独删除它，否则旧场景生成流程会编译失败。

## 接下来的迁移顺序

1. **第 4 步：VR 自然注意力引导。** 逐个检查十段事件的声源位置、人物动作、提示和触发时机。声音与动作先吸引注意，玩家自行转头；该方案使用自由转头的 VR 模式。重点验证后排聊天、桌面笔→地面背包、手机、老师与同学问答、喷嚏、时钟及窗外汽车。为“玩家没看向目标”增加明确的等待上限和继续策略，避免卡住或跳过关键对白。
2. **完整流程与舒适度。** 戴头显从 Begin 到结束走完一轮，检查座位尺度、后排转头幅度、桌下目标可见性、字幕阅读、对白与内心声音的区分；覆盖暂停/继续、摘戴、重新开始。
3. **PC VR 性能与发布包。** 在目标电脑上测量帧率、CPU/GPU 帧耗时和内存，检查声音及双眼渲染，再制作 Windows PC VR 包，通过 Quest Link 运行。Quest 一体机独立运行属于另一个构建目标，后续需要时再配置。

美术可以在第 4 步确认后逐步替换：优先保证声源位置与可见角色/道具一致、人物动作清楚、教室尺度合理。先用现有占位素材验证体验。

Touch / Touch Plus 配置已保存；手动 OpenXR 初始化退出清理已验证，停止 Play 后释放 loader。此前短暂连接等待后，已再次确认实际 Link 的追踪及立体渲染正常。布局预览为 `VR-Introduction.png`、`VR-Captions-Board.png`。实现参考 [Unity 官方 XR UI 示例](https://github.com/Unity-Technologies/XR-Interaction-Toolkit-Examples/blob/main/Documentation/UI-2D.md)，具体 API 以本工程 XRI 3.7.0 包源码为准。

`StudentSeatVR/Camera Offset/Head Camera` 使用 Input System Tracked Pose Driver，`VRSeatAnchor` 定义座位位置；校准只移动和旋转 XR Origin，不覆盖头部追踪。菜单 **Prototype → 15 Prepare Quest Link preview** 可重建相关接线，保留现有剧情和模式选择。依赖版本：XR Management 4.6.1、OpenXR 1.19.0、XR Interaction Toolkit 3.7.0。

如果没有进入教室，先看电脑 Game 窗口是否显示 VR，或 Console 是否出现 `Quest VR preview ready`。若提示回退到 Desktop，请先检查头显是否真正进入 Link，再停止并重启 Play。此流程直接用编辑器运行，不需要打 APK。参考：[Meta 官方 Link 开发预览步骤](https://developers.meta.com/vr/documentation/unity/unity-link/)。

第 2 步验证结果保存在 `Builds/Verification/VRMigrationStep2`：Windows OpenXR 配置检查无问题；Desktop 模式未启动 XR，鼠标、暂停、继续、回退和模拟追踪保护检查通过。实际 Link 连接已返回 Oculus OpenXR 运行时、有效头显、佩戴/追踪状态为 true、1 个运行中的 XR 显示子系统、立体相机开启；场景只有 1 个活动相机和 AudioListener。初始眼睛位置为 `(0, 1.22, -1.15)`。头显中的视觉舒适度仍需佩戴者确认；尚未进行完整 VR 剧情与性能验收，也未生成 Windows 发布包。

以下为第 1 步的历史验证记录：

检查结果位于 `Builds/Verification/VRMigrationStep1`：`SceneMigration.txt` 校验十段事件配置未改变；`ViewModes.txt` 记录鼠标输入、UI 拖动排除、R/Esc、继续按钮、VR 未配置/不可用回退、单相机与监听器，以及模拟追踪对象在暂停/结束时继续更新的检查。模拟检查不代表已完成真实头显验证。

迁移后剧情回归检查已通过：跳过等待段后约 109 秒完成十段事件，覆盖九段完整独白、18 处分句、三位同学字幕、聊天暂停续播、笔到背包、汽车音乐、喷嚏、真人哼唱、自动结束和重试。输出峰值约 0.786，控制台无运行错误。详见同目录 `ParticipantRecordings-Verification.txt`；电脑开场截图为 `Desktop-Introduction.png`。这些是编辑器检查，本轮未生成 Windows 构建或连接真实头显。

## 已保存的手机版本（迁移前）

最新手机安装包仍为 `Builds/Android/ClassroomPrototype-Step13.apk`（39,102,430 字节，约 39.1 MB，versionCode 13，ARM64，Android 7.1 及以上），包含阶段 11–13 的真人录音、静音开场、新音效及最新汽车音乐音量调整。它不包含本次控制层迁移，仅作为历史对照保留；本轮不生成手机包。

APK SHA-256：`BA5D9751B01540649F6FC5926C3E45C8B38EAFC89D51DC85AF62EE8487D2C645`。构建日志：`Logs/Step13-Android-Build.log`。

在 Unity 中预览：打开 `Assets/Scenes/ClassroomPrototype.unity`，点击 **Play → Begin**。最新完整体验请使用本文顶部第 7 步说明；以下十段课堂、旧手机开场与阶段记录保留作历史对照，课堂录音和分心内容的编辑入口仍可参考。

## 当前流程

阶段 13 的三个新素材在 `Assets/Audio/SuppliedEffects`：`Emily Carr University of Art + Design 11.m4a` → `InnerHumming.wav`（7.339 秒），接在车辆事件的内心台词后；`cardriveby.mp3` → `CarMusic.wav`（10.240 秒），替换经过车辆的音乐，车辆经过时间也改为 10.240 秒；`SNEEZE - Sound Effect.mp3` → `Sneeze.wav`（2.554 秒），替换右后方学生喷嚏。全部保留完整长度、不循环；哼唱期间继续显示 Humming…。原始文件不修改，音量处理后的副本沿用本轮混音设置。可运行 `Tools/PrototypeAudio/PrepareSuppliedEffects.py` 重新转换，再用 Unity CLI 执行 `InstallSuppliedEffects.Run` 绑定场景。

阶段 12–13 编辑器联合验证已通过：九段独白完整播放、18 处分句、三位同学新字幕、聊天暂停续播、笔到背包转向、真人哼唱和两种新音效的完整播放、自然结束与重试；混音采样峰值约 0.770，未发现削波，控制台无运行错误。验证时只跳过等待段，场景原有时间表未改变。记录为 `Builds/Android/ParticipantRecordings-Verification.txt`，截图在 `Builds/Android/Previews/Participant-*.png`。手机上的听感仍需实际试听，本次未生成 APK。

开场说明页无语音。点击 Begin 后，说明页和遮罩一起在 0.35 秒内淡出，直接开始讲课与十段流程，不再等待问候、黑屏或抬头动画。最后播放真人老师“Please get your materials ready, and let's begin.”的结尾，停留 2 秒后显示结束页，不实际答题。

当前播放的真人录音副本统一位于 `Assets/Audio/RecordedVoices`，原始老师转换文件保留在 `Assets/Audio/TeacherRecordings`。老师无编号文件视为第 1 段，讲课按 **1 → 2 → 3 → 4 → 6 → 7 → 8 → 9 → 10** 顺序拼接成 `TeacherLecture.wav`（202.36 秒）。第 5 段单独放在第 4 段讲课结束后的师生问答中，仍使用原字幕“Does anyone have any questions so far?”；同学回答后从第 6 段继续。第 10 段的前 18 秒在讲课中播放，后 5.25 秒拆为 `TeacherEnding.wav`，由最后回看老师的事件播放一次。所有原始 M4A 文件均未修改。

阶段 12：三位同学和九段内心独白已替换为本次真人录音，字幕以新录音为准。`Student 1`、`Student 2` 拼接为聊天（中间间隔 0.3 秒，总长 7.681 秒）；`Student 3` 用于问答中的“Ah, no. Everything's clear!”。`Emily_Carr_University_of_Art_+_Design_2` 文件夹的 2–10 号文件依次对应下表九段独白，处理后命名为 `Thought01`–`Thought09`。哼唱、汽车音乐和喷嚏现使用阶段 13 新提供的素材。

人声工作副本已统一响度，目标约 -18 LUFS，处理后的峰值限制为 -5 dBTP，为混音留出余量；原始老师讲课约 -24.8 LUFS，处理后约 -18.6 LUFS。老师 AudioSource 音量由 0.66 提到 0.92，并减轻座位处的距离衰减；内心音源为 0.9，同学为 0.92，老师问答/结尾为 0.95。内心独白期间保留老师基础音量的 45%，同学聊天期间保留 55%，结束后恢复。手机/喷嚏/车内音乐音量分别为 0.8/0.9/0.8；时钟日常仍为 0.01，聚焦提高到 0.9。

调整入口：`Experience > ClassroomExperienceDirector > Teacher Instruction` 指向老师 AudioSource；其 `Volume` 是基础讲课音量。`Lecture Volume During Thoughts`、`Lecture Volume During Conversation` 是对应期间的乘数。内心音量在 `Experience/SequenceInnerVoice > AudioSource > Volume`。处理脚本 `Tools/PrototypeAudio/PrepareParticipantAudio.py` 只生成副本、不改原录音；场景安装脚本为 `InstallParticipantRecordings.cs`，映射、最新文本和分句时间在 `RecordedVoices/mapping.json`，响度报告在同目录 `levels-after.json`。若重新运行旧的老师安装脚本，之后应再运行本次安装脚本，以恢复响度处理后的引用。

混音余量：外部干扰出现时，老师暂时保留 45% 基础音量（`Lecture Volume During Stimulus`）；内心独白开始后，仍在播放的干扰音效降至其事件音量的 35%（`Stimulus Volume During Thoughts`），结束或停止时恢复。时钟独白期间由 0.9 降至约 0.315，仍明显高于日常 0.01。新哼唱/车声/喷嚏分别处理到约 -18/-22/-20 LUFS，峰值限制 -6 dBTP，避免和老师声音叠加时触及输出上限。

汽车音乐单独修正：原先叠加了较低录音响度、距离衰减及 35% 的独白降音，导致不明显。现在 `CarMusic > AudioSource` 的 Volume 为 1、Min Distance 为 10、Max Distance 为 28；保留 3D 方向和车辆移动。Element 8 的 `Override Thought Sound Volume` 开启，`Thought Sound Volume = 0.85`，所以内心独白与哼唱期间音乐保留 85% 基础音量，事件结束后恢复。其他事件仍使用原有 35% 设置，其他人声音量不变。`Tools/PrototypeAudio/RefineCarMusic.cs` 可重新应用这项修正。

汽车音乐第二次试听调整：单独将 CarMusic 的响度目标从 -22 提到 -18 LUFS，实测由 -22.01 提到 -18.57 LUFS（提高约 3.44 dB），仍限制峰值为 -6 dBTP。其他音频文件与场景混音参数不变。只重建车声可运行 `python Tools/PrototypeAudio/PrepareSuppliedEffects.py CarMusic`。

汽车音量专项检查通过：10.24 秒音乐和 7.339 秒哼唱均完整播放，暂停续播、85% 独白期间音量与结束后音量恢复正常；第二次提高响度后，该事件实测混音峰值约 0.573，未发现削波。记录在 `Builds/Android/CarMusic-Verification.json`。用户试听确认后，已将此修正打入 Step13 APK。

事件新增 `Minimum Lecture Seconds`：以实际讲课播放位置设置最早触发时间，暂停和问答不会让讲课计时跳过内容；同时保留 `Delay Before Cue`，每段结束后仍需等待原有的 5–8 秒（运行时下限 3 秒）。当前最早触发位置依次为 8、26.60、50.95、83.12、107.78、122.43、139.05、155.07、175.07、202.36 秒。讲课期间内心独白仍降低老师音量。最终事件会等讲课完整播完，再转向老师并播放结尾。

重复导入的方法：运行工程根目录的 `Tools/PrototypeAudio/ImportTeacherRecordings.py`（依赖 imageio-ffmpeg），再通过 Unity CLI 执行同目录 `InstallTeacherRecordings.cs` 的 `InstallTeacherRecordings.Run`。该安装脚本配置录音引用、事件时间和静音开场，会覆盖这些字段。拼接时间表在 `teacher-lecture-timeline.json`；本地机器转写参考在 `teacher-transcription.json`，仅用于核对内容，不作为精确字幕时间轴。

阶段 11 编辑器验证已通过：全程约 220 秒（含测试的短暂停顿及重试），10 个事件全部完成；检查了静音开场与淡出、淡出中暂停/结束、讲课暂停续播、问答中的暂停续播、完整讲课后才播放真人结尾、自然结束与重新开始。记录在 `Builds/Android/TeacherRecordings-Verification.txt`，预览截图在 `Builds/Android/Previews/TeacherRecordings-*.png`。本次尚未打包 APK 或验证 Android 真机。

阶段 10：教室向后加深 2 米，现有四排、每排三张学生桌。玩家位于教室中部，从前往后第二排中间，前方一排、后方两排均有同学；聊天的两人在左后方和正后方，喷嚏来自右后方，回答老师的同学仍在右前方。玩家课桌保留 `Desk_0_1` 名称以保留笔的引用；手机、背包和背包目标随座位同步移动。菜单 `Prototype > 10 Middle seat and faster turns` 可重新应用此布局与转向默认值。

同学外观：11 位同学使用赭黄、青绿、紫色、砖红、深蓝、鼠尾草绿和米色七种衣服配色；其中 5 位女同学使用短波波头、马尾或丸子头占位造型，分布在前排、玩家旁边和后排（包括聊天的 Student 2）。发型挂在 `PlaceholderVisual/UpperBodyPivot/HeadPivot/HairStyle` 下，会跟随头部动画。衣服材质为 `Art/Prototype/Materials/Student*.mat`，材质共享，同色角色会一起变化；若只改一个人可复制材质后赋给其 Torso 和两侧 Arm。菜单 `Prototype > Style classmates` 可应用这套外观。Step10 APK 已包含这些外观修改。

短发修正：`FrontLeftStudent` 和 `BackStudent1` 的波波头已改为连续网格 `Art/Prototype/BobHair.asset`，挂在 `HairStyle/BobShell`；旧 Hair 顶盖及 Back/Left/Right 分块已隐藏，避免头顶与后脑之间露出肤色缝隙。可用 `Prototype > Refine bob hairstyles` 重新应用。已检查正面、背面和侧面近景。

编辑器验证：依次检查了十个事件目标及笔→背包的转向，转向用时约 0.7–1.9 秒，静止目标对准误差均小于 1°；后排转向超过 120°，暂停/回看老师正常。已预览前方、后排、桌面和车辆事件。记录：`Builds/Android/Step10-LayoutVerification.txt`；截图：`Builds/Android/Previews/Step10-*.png`。已打包 Step10 APK，尚未进行本次 Android 真机验证。

| 顺序 / Inspector 下标 | 动作及对白 | MY THOUGHTS 文字和语音 |
|---|---|---|
| 1 / 0 | 后排两位同学聊即将举行的游戏活动 | I forgot that it was happening. I should maybe sign up for that! |
| 2 / 1 | 先看桌上的笔，录音 2.16 秒处第二句独白时转向背包 | My pen is out of ink. Maybe I should look for a different one inside my bag. |
| 3 / 2 | 桌面手机振动 | Oh shoot, I should respond to my mom. I forgot about it this morning. |
| 4 / 3 | 回到老师 | Ah, I got distracted and I need to pay attention, but I feel kinda lost. |
| 5 / 4 | 老师先提问，Student 3 回答，再拉向回答的学生 | How is everything clear to them? I don't understand what's going on. |
| 6 / 5 | 右后方学生打喷嚏 | Oh, it must be the weather. I think I should get my flu shot soon. |
| 7 / 6 | 回到老师 | I need to get back on track, but I'm feeling very lost on today's lesson. |
| 8 / 7 | 看向滴答作响的时钟 | The clock seems to be going super slow. I feel like the class is taking a lot of time. |
| 9 / 8 | 窗外车辆播放音乐驶过 | The music is so loud, but I really like this song! 随后约 7.34 秒真人内心哼唱，卡片显示斜体 Humming... |
| 10 / 9 | 回到老师，宣布准备材料并开始 | 无内心独白；真人老师声音＋独立 TEACHER 对白字幕 |

第 5 段顺序为 **TeacherQuestion → StudentAnswer → 圆圈提示 → 视线引导 → Thought05**。老师问答和最终宣布期间暂停持续讲课，避免两段老师声音重叠。其他分心期间继续讲课，内心声音出现时降低讲课音量。第 1 段等待同学对话播放完，再播放内心独白。

段间间隔从上一段完全结束后计时：第一个事件前等待 8 秒，之后依次至少等待 **5 / 5 / 6 / 7 / 5 / 6 / 5 / 5 / 5 秒**。还需达到上方的讲课进度门槛，因此实际间隔可能更长。自动播放最低等待 3 秒；编辑器 T 可提前结束等待，但仍需满足讲课进度。持续讲课使用真人 `RecordedVoices/TeacherLecture.wav`。

老师、学生对白显示在画面偏上的位置（顶部任务提示下方），使用半透明深色字幕底板、白色正文＋黑色描边/阴影和小号暖黄色说话者标签。底板提高复杂场景中的可读性，不拦截触摸。MY THOUGHTS 继续使用下方的紫灰色卡片和斜体，二者外观和位置不同。

同学聊天有两段字幕，按 `GameConversation.wav` 的播放位置切换：**Student 1**：“Yo bro, are you still signing up for the game this Friday?”；**Student 2**：“Uh, yeah! And there's still spots. You should join us.”。Student 2 在 3.543 秒处接入；字幕覆盖声音和视线拉动阶段，独白开始前清理，暂停后从同一处继续。

所有内心语音及真人哼唱为非空间声音，角色对白、手机、时钟、汽车为来自场景位置的空间声音。哼唱使用用户提供的第 11 号录音，不朗读动作说明；车内音乐使用用户提供的 cardriveby.mp3。

时钟从正式课堂开始持续运转：秒针每秒跳 6°，分针和时针按正常比例缓慢转动，暂停时冻结，结束/重试时复位。`ClockTick.wav` 全程循环，平时音量为 0.01；进入时钟分心事件时用 0.8 秒渐变到 0.9，事件结束或按 Face teacher 后降回 0.01。音源仍位于墙上时钟，保留空间方向；最小距离设为 10 米，避免聚焦时被距离衰减掩盖。实际听感需结合手机音量/耳机试听。

电脑按住鼠标左键拖动观察；**R / Face teacher** 取消当前自动视线引导并回到老师，保留该段内心语音和关键对白，不再跳过整段。**T** 只在等待下一段时提前触发。暂停、继续、手机切后台、结束、重试沿用现有按钮；暂停时字幕、声音、视线和物件动作一同冻结。现在视线可以轻微向上或向下引导，以便看见背包、手机和时钟，过程中仍保留主动观察。

## 当前编辑方法

阴影与灯光：`Settings/Mobile_RPAsset` 现启用软阴影，主光阴影分辨率 2048、距离 20 米、2 级级联（分界 0.35），Depth Bias 0.6、Normal Bias 0.4。`Daylight` 的强度为 0.9、阴影强度 0.65、旋转 (55, -65, 0)，稍微偏暖；环境光调亮，`ClassroomFill` 移到教室中部 (0, 2.9, -1)，强度 4.5、范围 16，仍不投射额外阴影。已比较讲台与玩家座位视角，预览在 `Builds/Android/Previews/Shadows-After-*.png`。已包含在 Step10 APK 中，手机性能仍需实测。

选择 **Experience → ClassroomExperienceDirector → Distractions**，Element 0–9 对应上表：

- `Target`：视线目标；`Sound`：外部音效的 AudioSource；`Inner Thought`：内心文字；`Inner Voice`：对应 AudioClip。修改内心声音请改事件的 **Inner Voice**，不要只改共享声音源上运行时显示的片段。
- 时钟事件（Element 7）启用 `Continuous Ambient`；`Ambient Volume`、`Focused Volume` 和 `Sound Fade Seconds` 控制平时/聚焦音量及淡入淡出时间。这里的“聚焦”指剧情中的时钟事件，手动随意看向时钟不会额外触发。调整音量请改这几个字段，运行时会覆盖 AudioSource 的 Volume。三个指针在 `Clock/SecondHand`、`Clock/MinutePivot`、`Clock/HourPivot`；各自 ClassroomPropMotion 的 `Clock Degrees Per Second` 控制速度，秒针启用 `Ticking Hand`。菜单 `Prototype > Refine clock motion and sound` 可重新应用默认配置。
- 背包事件（Element 1）的 `Target` 指向桌上现有的 `Pencil` 占位模型；`Follow Up Target` 指向 `BackpackTarget`，`Follow Up Thought Sentence = 1` 表示第二句独白出现时开始转向背包（句子从 0 编号）。两次转向均沿用本事件的速度和时长；按 Face teacher 会取消本次事件剩余的视线引导。更换笔的美术时保留此目标引用。菜单 `Prototype > Refine pen to backpack sequence` 可重新绑定这两个目标。
- `Before Dialogue` / `After Dialogue`：分别在视线引导前后播放的角色对白，每句有 Speaker、Text、Source、Clip。第 5 段有两句 Before Dialogue；第 10 段有一句 After Dialogue。
- `Stimulus Subtitles`：与本段 Sound 同步的字幕时间段，每条有 Speaker、Text、Start Seconds、End Seconds。当前 Element 0 使用两段，起止时间为 0–ChatA 长度、ChatA 长度加 0.3 秒–整段聊天长度。换聊天录音时请同步修改时间和文字。
- `Humming Clip`：独白后追加的哼唱，当前仅 Element 8 使用。
- **自动转向速度**：在 `Experience > ClassroomExperienceDirector > Distractions > Element 0–9 > Maximum Degrees Per Second` 修改，当前从 26 提高到 **120°/秒**，可调范围 1–180。每个事件分别设置。`Pull Seconds` 当前为 **2.5 秒**，表示最长引导时间；视线到达目标后提前停止，接近目标会减速。`Maximum Pull Angle` 当前为 **180°**，支持转向后排；若降低速度但仍需转向后排，应相应增加 Pull Seconds。垂直引导保留俯仰限制且无翻滚。
- **电脑拖动观察**：由 `StudentSeat/AttentionOffset/Main Camera > DesktopLookController` 控制。`Responsiveness` 控制跟随平滑度（越大越跟手），`Drag Degrees Per Pixel` 控制拖动灵敏度。迁移时沿用了原有参数。
- `Delay Before Cue`：上段结束后到本段开始的间隔，最低 3 秒，当前通常为 5–7 秒；`Cue Seconds` 默认 0.8。
- `Guide Vertically`：是否同时引导俯仰角。新流程中全部打开，使回到老师时能从低头视角恢复。
- `Linger Seconds` 是独白阶段的最短停留。实际阶段会至少容纳整段内心录音和末尾阅读时间；带哼唱时再容纳完整哼唱。角色对白也按片段长度推进。换录音会顺延后续事件，不需要按旧版规则手工延长到音频长度。
- `Inner Thought Sentence Starts` 为每句开始秒数，当前九段均已按本次录音填写；第一句从 0 开始，第二句依次为 2.88、2.16、3.02、3.30、2.42、2.58、2.60、3.70、2.52 秒。文本使用换行指定分句。更换录音时应同步修改这组时间，避免字幕和背包转向仍沿用旧时间。

当前所有人声在 **Assets/Audio/RecordedVoices**；Sequence8 中保留干扰音效、哼唱和旧人声素材，TeacherRecordings 保留老师未经响度调整的转换文件。开场已停用 `TeacherGreetingContext.wav`，不播放语音。开场标题仍为 “Classroom Experience - Context”，背景说明保留用户最终的 “get ready to listen carefully” 版本，不包含 @R；可在 `PrototypeUI > PrototypeSession > Introduction Title / Introduction Text` 修改。操作说明由当前观察模式追加，不再写入 Introduction Text。`Experience > ClassroomOpeningSequence > Direct Fade To Lesson` 当前开启，`Cover Seconds` 控制直接淡出时间。内心声音播放器为 `Experience/SequenceInnerVoice`。对白框在 `PrototypeUI/SafeArea/HUD/SpokenDialogue`；内心卡片仍在 `.../InnerThoughtPanel`，保持 MY THOUGHTS 标签、紫灰色背景和斜体正文。

SpokenDialogue 下的 `Speaker` 修改说话者标签样式，`Dialogue` 修改正文样式；父节点 Image 控制深色背景和透明度（当前 0.84），RectTransform 从安全区域顶部向下偏移 130、面板高度 126。描边和阴影材质为 `Assets/Art/Prototype/Materials/SpokenSubtitle.mat`，不影响其他 UI 字体。`Prototype > Refresh spoken subtitle style` 可恢复这套样式，不修改事件时间或台词。

新增美术：`PlaceholderArt/SequenceProps/Backpack`、`Phone`、`Clock`；新增人物 `PlaceholderArt/People/SneezingStudent`。替换时保留根节点和音效引用，可隐藏几何体子节点，再放入美术模型。时钟的 `SecondHand` 和手机根节点使用 ClassroomPropMotion；喷嚏动作使用 PlaceholderCharacterMotion。车辆的音乐源为 `PlaceholderArt/Outdoors/Car/CarMusic`，路径仍由 Experience/PassingCarStimulus 控制，当前行驶 10.24 秒、在第 9 段出现。

**台词来源：** 老师、三位同学、九段内心独白和哼唱均使用用户提供的真人录音；本次字幕通过本地语音识别对照最新录音校订，保留口语表达。老师讲课内容为论文任务、材料、格式和评分要求，提问与结尾沿用阶段 11 的录音。汽车音乐和喷嚏现为用户提供的音效，手机与时钟仍为合成占位素材。旧脚本在 `Tools/PrototypeAudio/step8-lines.json`，仅作历史对照；当前文本以 `RecordedVoices/mapping.json` 和场景字段为准。

`Prototype > 08 Install ten-part classroom sequence` 已执行；再次执行会保留现有十段配置，不重复添加物体。直接编辑当前场景即可预览。

`Prototype > 09 Refine pacing and spoken subtitles` 也已执行；再次执行保留当前字幕和节奏。新增讲课占位段落在工程根目录 `Tools/PrototypeAudio/lesson-continuation.txt`，由 `GenerateStep9Lesson.ps1` 接在原讲课后生成加长录音；九段内心台词未修改。

阶段 9 编辑器验证：两位同学字幕与声音切换、暂停/继续、对白到内心字幕的清理、老师提问和学生回答、长结尾字幕排版、结束清理均通过；实测常规段间间隔约 5.01 秒，并验证自动播放的 3 秒下限。结果在 `Builds/Android/Step9-SubtitleVerification.json`，截图在 `Builds/Android/Previews/Step9-*.png`。这些修改已包含在最新 Step10 APK 中。

阶段 8 的编辑器整轮验证已通过：约 **177 秒**（含验证中的三次短暂停顿），10 段事件与 9 段内心录音按顺序完成，师生问答先于第 5 段引导，车内音乐后接内心哼唱，最终对白后正常结束。历史结果在 `Builds/Android/Step8-SequenceVerification.json`，截图在 `Builds/Android/Previews/Step8-*.png`。阶段 9 另增加约 19 秒间隔；这些修改已包含在最新 Step10 APK 中，真机效果尚待验证。

额外控制验证在 `Builds/Android/Step8-ControlsVerification.json`：后台暂停、手动继续、Face teacher 保留问答和结尾、结束与重试、车辆和哼唱暂停/清理均通过。

---

# 历史记录：阶段 1–7

以下三事件时间表、声音替换入口及 Face teacher 行为是旧版本记录。当前十段流程请使用上方说明。人物模型的一般替换方法仍可参考下方“替换美术素材”。

场景：`Assets/Scenes/ClassroomPrototype.unity`。

## 现在可以测试

1. 打开场景，点击 Unity 的 Play，再点击画面中的 **Begin**。
2. 电脑：按住鼠标左键拖动画面看四周；按 **R** 或点击 **Face teacher** 回到正前方。
3. Android：横向握持。开场老师说完话，黑屏后从课桌前睁眼、轻轻抬头。抬头结束时会把当前握持方向校准为正前方，此时可以转动手机查看四周。没有可用姿态传感器时，画面会提示使用拖动。
4. 点击 **Pause / stop** 暂停，**Continue** 继续，**End session** 结束。切到手机后台也会暂停。
5. Begin 后先播放约 5.4 秒的老师开场语音，说明卡用 0.35 秒淡出，黑屏停留 0.3 秒，用 0.8 秒从课桌前睁眼，再用 0.6 秒抬头 8°。随后老师开始讲课，依次发生同学聊天、自我怀疑、窗外车辆三个事件。默认整轮约 **74 秒**，随后自动结束；点击 **Start again** 会从开场重新体验。

开场期间可点击 **Pause** 暂停、**End session** 结束；进入教室后使用 HUD 上的 **Pause / stop**。暂停后需要手动 Continue，回到前台不会自行继续。开场说明卡是当前低保真叙事占位，之后可替换为设计师的正式开场素材。

这对应 brief 的“先由老师说话，再进入学生视角”：开场说明页完全遮住教室，老师说完后黑屏，再揭示自己的课桌、纸张和铅笔，轻轻抬头看老师。相机位置保持在学生座位，只改变俯仰角；抬头结束后开放控制，并显示 2.5 秒的身份/任务提示。具体台词仍是待团队确认的占位文案。brief 中主持人朗读或发打印卡属于开场画面未准备好时的现场备用方案；当前没有单独制作打印卡。

在 **Experience > Classroom Opening Sequence** 可以调整 `Black Hold Seconds`（黑屏）、`Reveal Seconds`（睁眼）、`Look Up Seconds`（抬头）和 `Initial Downward Pitch`（初始低头角度，设为 0 可取消抬头动作）。`Cover Seconds` 控制说明卡淡出的时间。提示文字位于 `PrototypeUI/SafeArea/HUD/ArrivalHint/Text`；铅笔位于 `PlaceholderArt/Furniture/Desk_0_1/Pencil`，可以直接隐藏或替换。阶段 7 已在工程场景中安装，点击 Play、Begin 即可预览；对应 Android 安装包为 `Builds/Android/ClassroomPrototype-Step7.apk`。

编辑器修复：运行中重新加载脚本或重新启用 `PrototypeSession` 时，会结束当前体验并回到 **Begin**，重新绑定按钮，避免开场回调丢失后一直显示说明卡。实际脚本重载、重新开始、完整开场和暂停/继续已通过编辑器验证，结果在 `Builds/Android/OpeningLifecycleVerification.json`。此修复已写入工程源码，并包含在 Step7 APK 中。

拉动只改变水平朝向，过程中仍能转动手机观察。每次分心结束后保留当前朝向，可以自己转回老师。**Face teacher / R** 会立即取消当前事件并面向老师，后续事件仍按顺序继续。

以下时间均从开场结束、正式讲课开始计时：

| 顺序 | 默认开始时间 | 内容 |
|---|---|---|
| 1 | 第 8 秒 | 左侧同学聊天，圆圈提示后拉向聊天者 |
| 2 | 约第 28 秒 | 看向专注同学，同时出现内心声音和字幕 |
| 3 | 约第 52 秒 | 窗外车辆经过，伴随移动的空间音效，视角转向窗户 |

最后一次分心结束后留 3 秒，再显示结束页。取消事件或用 T 跳过等待会缩短整轮时间。

## 调整分心效果

在 Hierarchy 选择 **Experience**，查看 `ClassroomExperienceDirector > Distractions`。Element 0 / 1 / 2 对应聊天、专注同学、车辆：

| 参数 | 聊天 | 专注同学 | 车辆 |
|---|---|---|---|
| Delay Before Cue | 8 秒 | 12 秒 | 12 秒 |
| Cue Seconds | 1.2 秒 | 1.4 秒 | 1.4 秒 |
| Pull Seconds | 4 秒 | 4.8 秒 | 5 秒 |
| Maximum Degrees Per Second | 24 度/秒 | 22 度/秒 | 22 度/秒 |
| Maximum Pull Angle | 55 度 | 75 度 | 65 度 |
| Linger Seconds | 3.2 秒 | 5 秒 | 5.6 秒 |

`Delay Before Cue` 从上一个事件结束开始计算，留给参与者自行回到老师。`Recovery Seconds` 默认为 3 秒，控制最后一个事件结束后多久显示结束页。

第二个事件的 `Inner Thought` 可修改字幕；同时替换对应的声音，保持音频和文字一致。内心声音为非空间音效，避免听起来像专注同学在说话。

## 内心独白卡片

内心独白固定在玩家屏幕下方，使用紫灰色卡片、常驻 **MY THOUGHTS** 标签和斜体正文。它不跟随同学的位置，也没有指向同学的气泡尖角。琥珀色分心圆圈仍表示外部刺激，内心卡片表示玩家自己的想法。

三句话按现有录音依次显示，切换时只淡出淡入正文，来源标签保持可见。录音结束后留约 1 秒阅读时间，再淡出卡片。暂停会冻结声音和字幕进度；继续后从原处接上；Face teacher、结束和重试会清理旧字幕。

- **改文字：** `Experience > ClassroomExperienceDirector > Distractions > Element 1 > Inner Thought`。可每行写一句，明确控制分句；没有换行时，按句号、问号、感叹号自动分句。
- **调语音对应时间：** 同一事件的 **Inner Thought Sentence Starts**，每句填一个开始时间（相对于独白音频开始的秒数）。第一项必须为 0，后续递增。当前占位录音为 **0 / 2.85 / 5.12**。换录音后请重新对齐；清空数组则按文字长度估算，估算不保证与实际台词精确同步。
- **调淡入淡出和末尾停留：** `Experience > InnerThoughtPresentation > Fade Seconds / Hold After Speech`，默认 **0.2 / 1 秒**。事件结束仍会立即关闭卡片；录音变长时，也要延长该事件的 Linger Seconds。
- **改外观和标签：** `PrototypeUI/SafeArea/HUD/InnerThoughtPanel` 下的 `SourceLabel` 是标题，`Thought` 是正文，`ThoughtAccent` 是侧边色条。布局保留底部操作按钮空间，卡片不拦截触摸。

这里仅调整呈现方式，原有内心台词和录音没有改写。

编辑器已验证三句顺序、正文独立淡入淡出、暂停和后台暂停、屏幕固定位置、播完自动隐藏、取消清理与重新开始；聊天和车辆事件不会显示内心卡片。结果在 `Builds/Android/Step6-ThoughtVerification.json`，预览图在 `Builds/Android/Previews/Step6-Thought1.png` 等文件中。

电脑调试时可在进入学生视角后按 **T**，或使用 **Prototype > Preview distraction now** 跳过等待。快捷预览不出现在手机界面中。

圆圈的 `Pulse Seconds` 可在 `PrototypeUI/SafeArea/HUD/DistractionCue` 上调整。目标在画面外时，圆圈会停留在屏幕边缘并显示方向提示。

## 替换占位语音

`Assets/Audio/Prototype` 中的 `TeacherGreeting.wav`、`TeacherInstructionFull.wav`、`ClassmateConversation.wav`、`InnerThought.wav` 是英文合成语音。`PassingCar.wav` 是生成的占位发动机与路噪。均可替换为团队素材；旧的短讲课文件仍保留。

**台词来源：** brief 指定了老师讲话、同学聊天和自我怀疑等情境，没有提供逐字语音稿。当前具体台词由开发辅助过程补写，属于待团队确认的占位设计，不是来自访谈或研究的真实陈述。

1. 退出 Unity 的 Play 模式。打开 `ClassroomPrototype` 场景，先保存备份。
2. 在 Project 窗口创建 `Assets/Audio/Final` 文件夹，把新 WAV 文件拖进去，等待导入。文件名可以不同，不需要覆盖旧音频。
3. 在 Hierarchy 按下表展开并选中对象；在 Inspector 的 **Audio Source 顶部声音资源槽**（显示旧音频文件名的那一栏），把 Project 中的新音频拖进去。它接受 AudioClip；Unity 6 不同版本可能显示为 Audio Resource / Audio Generator 等名称，参见 [Unity Audio Source 说明](https://docs.unity3d.com/6000.3/Documentation/Manual/AudioSource-reference.html)。
4. 保留原来的 AudioSource 组件，保持 **Play On Awake** 和 **Loop** 关闭；先保留现有 Spatial Blend、距离参数，试听后调整 **Volume**。替换 AudioClip 后，人物的讲话动作会自动使用新声音的播放状态。
5. 按下面的时长说明调整事件参数，更新对应文字，按 Ctrl+S 保存场景。Play 验证后，重新 Build 才会进入手机 APK；手机里已安装的旧包不会随电脑场景修改自动更新。

| 用途 | Hierarchy 中的对象路径 | 声音设置 / 配套文字 |
|---|---|---|
| 开场 | `DistractionTargets/TeacherTarget/TeacherGreeting` | 2D；文字在 `PrototypeUI > PrototypeSession > Introduction Text` |
| 持续讲课 | `DistractionTargets/TeacherTarget/TeacherInstruction` | 3D，声音来自老师位置 |
| 同学聊天 | `DistractionTargets/TalkingTarget/ClassmateConversation` | 3D，声音来自聊天同学位置；当前是一条包含两人对话的音轨 |
| 内心独白 | `Experience/InnerThought` | 2D；字幕在 `Experience > ClassroomExperienceDirector > Distractions > Element 1 > Inner Thought` |
| 车辆声音 | `PlaceholderArt/Outdoors/Car/PassingCarAudio` | 3D，声音随车移动 |

**时长规则：** 开场会自动等待新 TeacherGreeting 音频播完，再淡出淡入。在 **Experience > ClassroomOpeningSequence** 调整 `Cover Seconds / Reveal Seconds`；`PrototypeUI/OpeningCurtain` 是过渡遮罩。

其他事件的计时独立于音频长度，换录音不会自动延长事件。当前聊天可播放约 **8.4 秒**，内心独白事件约 **11.2 秒**，车辆事件约 **12 秒**。这三个时间分别是该事件的 `Cue Seconds + Pull Seconds + Linger Seconds`。若录音更长，优先增加对应事件的 **Linger Seconds**，否则事件结束会截断声音。更改这些参数会顺延后续事件及整轮时长。

老师讲课目前约持续 67 秒的课堂流程：音频短了会提前安静，长了会在体验结束时停止。需要整段听完时，应同时调整事件间隔与结尾等待。老师在分心事件期间仍继续讲课；暂停会同时冻结声音、事件计时、人物动作和镜头偏转。

开场和独白的文字请与新录音一致。开场的 **Introduction Text** 是整个说明卡正文，修改老师台词时请保留任务目标和操作说明。当前字体为英文准备；替换为中文时需要另行配置包含中文字形的 TMP 字体。

## 人物基础动作

老师有轻微呼吸、点头和讲课手势；两位聊天同学在聊天声音播放时点头、摆手；专注同学会轻微低头并做手部动作。它们是低保真占位动作，没有口型同步。

在 `PlaceholderArt/People/角色名/PlaceholderVisual` 的 **PlaceholderCharacterMotion** 组件中调 **Motion Amount**：默认 1，0 为静止，较小值动作更轻。体验开始前静止；开场仅老师活动；课堂中按各自状态播放；暂停冻结当前姿势，结束恢复初始姿势。

这些动作直接控制占位人物的头部和肩部轴点，后续带骨骼角色应使用自己的 Animator 和动画，不能把这个组件直接拖给任意 FBX 就获得相同动作。

已在编辑器验证四个人物的动作变化、语音联动、暂停与恢复、后台暂停、取消聊天后收回手势、结束复位，以及隐藏占位模型后其余人物仍正常运行。结果在 `Builds/Android/Step5-MotionVerification.json`；新版 APK 的实际流畅度仍需在手机上确认。

## 车辆路径

选择 **Experience > PassingCarStimulus**：`Car` 指向车的根节点，`Local Start / Local End` 定义相对于 Outdoors 的移动路径，`Travel Seconds` 默认为 12 秒。车辆仅在第三个事件开始时出现；结束、取消或重试时隐藏并复位。

修改车速或路径时，也检查第三个事件的总持续时间，以及车声长度，确保车辆在事件结束前经过窗户。

## 替换美术素材

### 准备素材

1. 退出 Play 模式，在 Project 中右键 `ClassroomPrototype` 场景选择 Duplicate，留一份备份，再继续编辑原场景。
2. 在 `Assets/Art/Final` 下建 `Models`、`Materials`、`Textures`，导入 FBX、材质和贴图；已有 Unity Prefab 可直接使用。坐姿角色最好自带坐姿模型或坐姿动画。
3. 先替换一个对象并验证，再替换下一个。初期通过取消勾选 GameObject 隐藏占位物，方便对照和恢复。

### 换一个人物：以老师为例

1. Hierarchy 展开 `PlaceholderArt > People > Teacher`，保留 **Teacher** 这个定位根节点。
2. 选中其子节点 **PlaceholderVisual**，取消 Inspector 顶部名称左侧的勾选。这会同时隐藏旧网格并关闭占位动作。
3. 从 Project 把新的老师 Prefab / FBX 拖到 **Teacher** 下，作为与 PlaceholderVisual 平级的子节点，可命名为 `TeacherModel`。
4. 在新模型子节点的 Transform 中先设 Local Position 为 `(0,0,0)`，再调整它的 Rotation、Scale 和高度，使脚落在地面，面向学生。不要 Reset 外层 Teacher 根节点；不同模型的原点和朝向不同，可能需要在子节点上转 180° 或调整高度。
5. 若有现成 Animator Controller，将其赋给新模型的 Animator；原型中的人物站位固定，**Apply Root Motion** 通常应关闭。新模型的 Animator 还需要与体验暂停/结束接线，才会像当前占位动作一样暂停。只有模型、没有骨骼或动画时，替换后会是静态角色。
6. 如果新头部高度或位置不同，调整 `DistractionTargets/TeacherTarget` 到附近。聊天人物对应 `TalkingTarget`，专注同学对应 `FocusedTarget`；这些目标不会自动跟随新模型骨骼。
7. Ctrl+S 保存，Play 检查比例、朝向、遮挡、视线拉动和声音位置。

学生分别位于 **TalkingStudent / TalkingFriend / FocusedStudent**，用相同步骤替换。当前占位人物的脸朝自身局部 **-Z**；许多导入模型朝 +Z，换入后请以 Scene 视图中实际脸部朝向为准。

```text
Teacher                         保留：人物所在位置
├─ PlaceholderVisual            取消勾选：旧网格和占位动作
└─ TeacherModel                 新模型，调整它的局部 Transform
```

### 换教室、桌椅和车

| 对象 | 位置 | 替换方法 |
|---|---|---|
| 教室 | `PlaceholderArt/Room` | 隐藏相应墙面/窗框/地板网格，放入新教室；核对窗户能看见道路，老师和学生不被挡住 |
| 桌椅 | `PlaceholderArt/Furniture` | 可逐个替换 Desk 下的网格，也可隐藏旧 Desk 并放入新桌椅；对齐坐姿和桌面高度 |
| 车 | `PlaceholderArt/Outdoors/Car` | 保留 **Car 根节点与 PassingCarAudio**，隐藏 Body、Cabin、Wheel 网格，将新车作为 Car 子节点 |

占位车的根节点 Scale 为 **1.6**；若新模型已按米建模，可把 Car 的 Scale 调回 1，再调整新模型子节点，检查道路和车声的位置。进入 Play 后车会在第三个事件前隐藏，属于正常行为。车头应沿路线方向行驶，不对时只旋转新模型子节点。

务必保留 `StudentSeat`（包括相机和 AttentionOffset）、`DistractionTargets`、`Experience`、`PrototypeUI`、`EventSystem`。导入整套场景时停用素材自带的额外 Camera / AudioListener，保持当前学生相机生效。项目使用 URP，若导入素材呈粉色，需要改用兼容的材质，例如 `Universal Render Pipeline/Lit` 并重新指定贴图。

`DistractionTargets` 中的空物体是吸引视线的目标位置。换模型时，把对应的 Target 移动到人物头部或窗口附近即可。三个事件分别使用 `TalkingTarget`、`FocusedTarget`、`WindowTarget`。

## 相机结构

```text
StudentSeat                     固定学生眼睛的位置
└─ AttentionOffset              AttentionPullController 控制自动偏转
   └─ Main Camera               PhoneLookController 控制手机转动
```

`PhoneLookController` 的 Inspector 可调：

- Responsiveness：视角跟随速度，默认 20。
- Pitch Limit：上下看的角度限制，默认 75 度。
- Drag Degrees Per Pixel：电脑和无传感器设备的拖动灵敏度，默认 0.12。

`PrototypeSession` 控制开场、暂停、结束和手机安全区域。按钮文字使用英文，方便 brief 中的测试参与者。

## Android

工程已设置横屏，Android 应用 ID 为 `com.artistsv2.classroomprototype`。场景已放在 Build 场景列表首位。

当前电脑的全局 Gradle 配置强制指定 Java 8。Unity 的 **Preferences > External Tools > Gradle User Home** 已单独设置到 `%LOCALAPPDATA%/Unity/GradleHome`，从而使用 Unity 自带的 Java 17。

该目录的 `gradle.properties` 限制构建并发并关闭文件监视，以规避 Windows 下的 Gradle 缓存重命名错误。

在 **File > Build Profiles > Android** 中，确认场景为 `ClassroomPrototype`，使用 **Build And Run**，或安装工程 `Builds/Android` 里的 APK。

也可使用 **Prototype > Build Android APK**，只打包教室场景，默认输出 `Builds/Android/ClassroomPrototype.apk`。后台构建入口为 `ClassroomPrototypeBuild.BuildAndroid`。

历史阶段 7 安装包为 `Builds/Android/ClassroomPrototype-Step7.apk`（最新包见本文顶部），ARM64，versionCode 为 7，约 35.9 MB，包含睁眼、抬头开场和此前修复。已通过 Android 构建（0 errors）与 APK 签名检查，包名及签名与 Step6 相同，可以覆盖安装。把 APK 传到手机后打开安装；若系统询问，允许当前文件管理器安装此应用。旧安装包保留在同一目录作对照。此包尚未进行本轮真机运行验证，安装后请横屏点击 Begin 检查完整体验。

基础手机观察已由你完成实机测试。最新版仍需在 IT 借来的测试手机上完整运行：开场是否清楚、三个事件是否能区分、自我怀疑字幕是否易读、车辆是否能看清、声音是否合适、拉动是否舒适，以及暂停、切后台、取消、重试。电脑里的模拟检查不能替代这些实机检查。

## 对照 brief 的开发项

| 项目 | 当前状态 |
|---|---|
| Android 手机、固定学生座位、转动手机查看 360° 教室 | 已实现；无传感器时可拖动 |
| 老师开场、进入学生视角、明确“听老师讲课”的目标 | 已实现占位说明、语音和画面过渡 |
| 自动轻柔偏转、动态圆圈提示、保留主动观察 | 已实现；速度和角度可调 |
| 同学聊天、专注同学引起自我怀疑、窗外车辆及声音 | 已实现，按顺序运行 |
| 最后事件后自动结束，随时暂停、结束、重新开始 | 已实现 |
| 低保真场景，可随后替换美术与录音 | 已实现；当前无须等待美术即可测试流程 |

核心开发项已覆盖。接下来优先用真实测试手机跑完整轮，并让团队在正式测试前排练一次；至少实际体验一次自动偏转。与设计师确认开场和内心台词，然后按需要替换素材、调整强度。请保留可安装的同版 APK，便于现场重新安装。

此前阶段 4 的编辑器整轮验证：开场约 6.42 秒、讲课与事件约 66.66 秒，总计约 73.08 秒；三个提示按顺序出现在讲课开始后约 8.00 / 28.42 / 51.63 秒。已检查三个自动偏转、内心字幕与声音、车辆移动、结束清理，以及开场的暂停、后台暂停、退出取消、淡入淡出暂停和重试。历史结果保存在 `Builds/Android/Step4-OpeningVerification.json` 与 `Step4-FullVerification.json`。

阶段 7 延长了开场，讲课后的事件时间配置保持不变。本次编辑器验证覆盖老师开场、说明卡淡出、全黑停留、课桌揭示、抬头的顺序，每个开场阶段暂停/继续、输入交接、提示消失、抬头时取消和重新开始；结果在 `Builds/Android/Step7-ArrivalVerification.json`，截图在 `Builds/Android/Previews/Step7-*.png`。这些结果仅代表编辑器验证，仍需真机查看动作是否舒适。

本原型不收集参与者数据，也不录音或录像。测试主持、问卷与体验后的说明由团队按原测试安排执行。

## 场景生成工具

VR 课堂开始并关闭菜单后，手机和背包支持与笔相同的徒手捏合拿起、张开拇指和食指放下。沿用 30 cm 进入、35 cm 离开范围的坐姿辅助；物品已被一只手拿住时，另一只手不能抢走。松手后物品受重力影响，暂停、退出课堂或掉得过远时复位。手机首次拿起后停止原地震动位移动画，通知屏幕继续工作；复位后恢复原来的震动逻辑。

手部测试面板和范围圈默认不再创建，F9 仍可写诊断快照。日志保存在 `Application.persistentDataPath/HandDebug`，包含笔、手机、背包的距离及 XRI 悬停/持有状态。`Tools/ExperienceFlow/VerifyTrackedHands.cs` 使用模拟手部关节验证交互，不能代替头显手感测试。安装工具为 `Prototype > 44 Install phone and backpack pickup`。

`Prototype > 01 Create classroom` 用于首次创建场景，已有同名场景时会拒绝覆盖。之后使用 `Prototype > Open classroom` 打开并直接编辑场景。

`Prototype > 02 Add first distraction` 在现有教室上添加事件；已添加时只选中 Experience，不覆盖手动调整的参数或素材。

`Prototype > 03 Complete three distractions` 添加另外两个事件并保留第一个事件的参数；已存在三个事件时不会重置配置。

`Prototype > 04 Add contextual opening` 添加开场语音与过渡；已添加时只选中 Experience，不会重置现有配置。

`Prototype > 05 Animate placeholder characters` 为原始占位人物添加动作并整理到 PlaceholderVisual 下；已存在该节点时保留现有配置。工程中已经安装，无须反复点击这些菜单；替换素材直接编辑场景即可。

`Prototype > 06 Clarify inner thoughts` 升级已有内心字幕卡片并接入分句控制；已安装时保留现有样式与参数。

`Prototype > 07 Reveal the student's perspective` 添加课桌前睁眼、轻微抬头和入座提示；已安装时保留现有参数。
