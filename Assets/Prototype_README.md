# 手机教室原型：阶段 7 — 从课桌前进入学生视角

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

最新安装包为 `Builds/Android/ClassroomPrototype-Step7.apk`，ARM64，versionCode 为 7，约 35.9 MB，包含睁眼、抬头开场和此前修复。已通过 Android 构建（0 errors）与 APK 签名检查，包名及签名与 Step6 相同，可以覆盖安装。把 APK 传到手机后打开安装；若系统询问，允许当前文件管理器安装此应用。旧安装包保留在同一目录作对照。此包尚未进行本轮真机运行验证，安装后请横屏点击 Begin 检查完整体验。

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
