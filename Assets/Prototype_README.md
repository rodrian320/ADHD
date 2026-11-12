# 教室原型：VR 迁移第 3 步 — 空间界面、手柄和黑板文字

**当前工程支持 Quest Link 的头显预览、空间菜单/字幕和手柄射线，并保留 Desktop 模式。** 迁移前源码基线为 Git 提交 `46d1195`（Version 2）。第 3 步完成 UI 适配和 BoardText 修正；剧情、录音、音量和事件顺序不变。自然注意力引导、舒适度和性能验收仍需后续完善。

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

1. 保持数据线连接，在电脑 Meta Horizon Link 的 **Settings → General → OpenXR Runtime** 设为 Meta。系统当前确认使用 `E:\Meta Horizon\Support\oculus-runtime\oculus_openxr_64.json`。
2. 戴上头显，在头显设置中启动 **Quest Link**，选择电脑，进入 Link 环境。只插线、出现 USB 文件访问提示，不代表已进入 Link。
3. 打开 `ClassroomPrototype` 场景，确认平台为 **Windows**。本项目已配置 Windows OpenXR、Oculus Touch / Meta Quest Touch Plus 两种手柄 Profile 和 Direct3D 11。**Initialize XR on Startup 不勾选是有意的**：模式控制器只在 VR 模式手动启动 XR，便于无头显开发。
4. 将 **Experience → Experience Mode Controller → Requested Mode** 设为 **VR**。坐好、面向实际想作为正前方的方向，再按 **Play**。第一次获得追踪时会把当前位置校准到教室中间的学生座位。
5. 拿起任意手柄，将面板上的落点光标移到 **Begin**，扣下并松开食指扳机开始。命中可用按钮时射线和光标为绿色，命中卡片背景时为黄色，没有命中 UI 时射线为浅蓝色。两只手都可操作 **Pause / stop、Continue、End session、Start again**。按右手 **B** 或左手 **Y** 暂停/继续；开场和结束页仍保持菜单在座位正前方。
6. 座位或朝向不合适时，坐好、看向前方，点击 **Recenter seat**，或按电脑键盘 **R** 校准。键盘 Space 开始/继续、Esc 暂停仍保留。暂停和结束不会冻结头部追踪；检测到追踪丢失或摘下头显时会暂停剧情，恢复后手动继续。

开场/暂停/结束菜单固定在座位正前方约 2 米，中心与校准后的入座眼高一致，水平朝向黑板中心。位置由 `VRSeatAnchor` 决定，当前中心 `(0, 1.22, 0.85)`，不跟随头部旋转、倾斜或移动；暂停后仍在同一位置。菜单背景接受射线检测但不触发按钮，黄色光标表示背景，绿色光标表示可用按钮。光标位于实际 UI 命中点，并且不拦截点击；射线取消平滑延迟。Begin 之后卡片淡出，保持静音开场。电脑 R 仍可校准座位。对白字幕在视野偏上位置，MY THOUGHTS 在偏下位置，两者保留深色背景和各自标签/样式。字幕距离约 1.6 米，转头超过 20 度后平滑跟随，不随细微头动来回晃动。剧情中射线只在指到 UI 时出现，菜单打开时保持可见。VR 不执行自动转向或开场抬头动画。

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

在 Unity 中预览：打开 `Assets/Scenes/ClassroomPrototype.unity`，点击 **Play → Begin**。下面的“当前流程”和“当前编辑方法”适用于新版本；后半部分阶段 1–7 记录保留作历史对照。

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

`Prototype > 01 Create classroom` 用于首次创建场景，已有同名场景时会拒绝覆盖。之后使用 `Prototype > Open classroom` 打开并直接编辑场景。

`Prototype > 02 Add first distraction` 在现有教室上添加事件；已添加时只选中 Experience，不覆盖手动调整的参数或素材。

`Prototype > 03 Complete three distractions` 添加另外两个事件并保留第一个事件的参数；已存在三个事件时不会重置配置。

`Prototype > 04 Add contextual opening` 添加开场语音与过渡；已添加时只选中 Experience，不会重置现有配置。

`Prototype > 05 Animate placeholder characters` 为原始占位人物添加动作并整理到 PlaceholderVisual 下；已存在该节点时保留现有配置。工程中已经安装，无须反复点击这些菜单；替换素材直接编辑场景即可。

`Prototype > 06 Clarify inner thoughts` 升级已有内心字幕卡片并接入分句控制；已安装时保留现有样式与参数。

`Prototype > 07 Reveal the student's perspective` 添加课桌前睁眼、轻微抬头和入座提示；已安装时保留现有参数。
