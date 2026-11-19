# Open Tabs 文档与当前实现对照

核对日期：2026-11-15。项目：`E:/Unity Projects/ADHD`。

2026-11-17 规则确认。用户决定暂缓数据保存和导出。已有明确文档规定的内容按文档执行，选择卡片采用左右并排，题目、答案和教育解释采用文档现有版本。专家审核按 UX 要求安排在发布前。待决定的交互细节为反思第二题的多选及互斥规则，以及首次支持性选择后测验如何适配未经历的负面情节。

当前体验已经覆盖开场、教师会谈、Aaron 的课堂回忆、两轮选择及后果、解释、重试、两份测验、反思和结束回顾。主要缺口集中在 VR 构图、字幕时序、少数提示的表现，以及测验与实际分支的对应关系；不需要重做整套流程。

## 2026-11-17 实施进度

F01 的聊天、喷嚏及书包目标已调整到前侧区域。F02 和 D01 已采用独立的左右选择卡片布局，F03 已重新平衡字幕切分。F05 已接入临时笔尖音效，F06 已实现单次通知和短时亮屏，F07 已增加注视后的对白清晰度变化与低强度混音。F08 已增加当前场景的有限位置避让和文本校验。F09 已补课堂结束后的纸面引导，正式的低声对白与角色表演继续使用占位资源推进。

用户已要求暂缓 D02 反思多选规则、D07 分支测验适配，以及数据保存与导出。下方逐条记录保留 2026-11-15 核对时的状态，当前实现进度以本节及项目 README 为准。

## 检查依据与判定范围

- Narrative：`E:/a_CDM/520 Project1/Project/Open Tabs Narrative - Google 文档.pdf`，9 页。
- UX：`E:/a_CDM/520 Project1/Project/Open Tabs User Experience - Google 文档.pdf`，24 页。
- 当前已保存场景：`Assets/Scenes/ClassroomPrototype.unity`；运行代码：`Assets/Scripts/Prototype`；内容与配置：`Assets/Resources`；既有验证记录：`Builds/Verification`。
- 本轮没有改运行代码、场景、资源或 PDF，也没有重跑 Play Mode。检查时 ADHD 工程没有连接的 Unity 编辑器；因此静态推算、以往自动验证与本轮真人佩戴结果明确区分。
- PDF 是设计依据。文中的专家审批、数据收集和外部评估不构成本轮执行这些操作的授权。
- 下文“已对齐”指已有对应实现和已保存接线，不表示真人 Quest 舒适度、医学表述、正式声音和最终美术已经验收。

以下先前确认的安排优先于旧稿，不作为缺陷：第一次选择在完整课堂段完成后；开场为教师身份，课堂是 Aaron 的回忆，之后回到教师身份；当前仅做 PC Quest Link；正式美术继续 placeholder；分心事件具体内容允许调整。

## 可以现在处理的差异

| 编号 | 优先级 | 文档要求与当前差异 | 建议改动及验收 |
| --- | --- | --- | --- |
| F01 | P1 | UX 第 6、23 页要求内容处于舒适范围，不必转到身后。以 StudentSeat 的保存朝向计算，同学聊天目标在左后方约 149°，打喷嚏目标在右后方约 130°。流程不要求必须看见才能继续，但想看声源仍需大幅转头。书包不是后方，而是左约 66°、向下约 39°，也应佩戴检查。 | 将聊天角色、喷嚏角色、声音和注视目标一起移到舒适的前侧区域；检查窗外目标和书包的颈部负担。保留自然转头，不增加自动转镜头。 |
| F02 | P1 | UX 第 14 页要求选项在 Aaron 脸的下方或旁边。当前选择和解释共用接近满幅、约 97% 不透明的 InformationSurface。按默认教师机位推算，Aaron 头部中心投影落在面板内部，有遮脸风险。 | 选择页与解释页分开定义背景和占位区域；选择时为脸留出可见区。先修遮挡，左右并排还是上下排列另见 D01。用两轮对话、最大字号和自然头部偏移实际验证。 |
| F03 | P1 | UX 第 8、23 页要求字幕可读。57 条讲课字幕中有 8 条不足 1 秒，约 0.28–0.65 秒，包含单独的 “begin.”、“range.”、“essay.” 等碎片。即使无历史字幕，也不能认为这种切分已达到阅读要求。 | 按完整短句或自然语义段合并，重新对齐录音；保持大字号，不用缩字解决。试听和佩戴核验最短停留、读速及换句点。 |
| F04 | P1 | UX 第 16 页允许首次选支持性回应后直接测验，但测验一第 1 题询问 Aaron 为什么说自己懂了，反馈依赖未必看过的负面后果；测验二第 1 题也以“让他管理好时间为什么没用”的已发生语气提问。这是文档内部也存在的分支语境问题，当前题库原样继承。 | 按实际经历选题，或把对应题目明确改为假设情境。不要为了配合题目强迫玩家观看负面分支。题目机制可现在调整，最终问法与答案仍需审核。 |
| F05 | P2 | UX 第 10 页写明能听到笔尖刮纸。当前 Backpack 事件的 sound 引用为空，已有笔和书包目标、高亮、内心声音与文字，但缺少这条自然事件声音。 | 增加临时刮纸/写不出墨的短音效及接线；不必实现抓笔或翻包。若以后换事件，仍保留“自然事件先发生”的原则。 |
| F06 | P2 | UX 第 11 页写明手机振动一次、短暂亮屏。当前 PhoneVibration 的 Loop 为真，手机位移随声音持续执行；亮屏跟随注意力级别，没有独立的短暂显示时限。 | 分开“单次通知表现”和“玩家未看过去后的轻提示”：振动设一次，亮屏有时限，升级可用微弱亮度/对比变化。用配置控制时长，暂停和重播正常恢复。 |
| F07 | P2 | UX 第 10 页要求看向同学后谈话更清楚，想法结束后安静。当前 GainFor 对 speech 在看过去后使用 naturalAudioGain：若先升到三级则从 1 回到 0.7，若未升级则维持 0.7；没有独立的“更清楚”处理。当前谈话播完才开始想法，之后事件结束停止声音。 | 为谈话配置独立的听清与收尾状态，采用温和混音/频率清晰度变化；不要通过压掉老师字幕实现。是否保留谈话和想法的轻微重叠可随内容调整，文档只是允许重叠。 |
| F08 | P2 | UX 第 8 页要求想法不挡老师、角色或重要物体。当前已经有下方约 12°、缓慢跟随及独立样式，既有测试检查默认教师脸，但没有针对全部关键物体的避让。另外目前内容合适，未来新增一行内多个长句时没有严格的短句上限校验。 | 给当前场景关键脸部/桌面目标做有限避让或候选位置选择，并增加内容长度/句数的编辑期检查。通用的全场景遮挡求解可以暂缓。 |
| F09 | P2 | UX 第 13 页描述教师在桌边低声交流，并在结课时让玩家感到 Aaron 面对纸面不知如何开始。当前有换到教师机位、对话、Aaron 的写字和低头占位；但缺少清楚的桌边交流铺垫和课堂结尾纸面停顿，负面/正面情绪主要靠字幕和几何姿态表达。 | 先增加简短的环境/动作/声音线索和纸面停顿，强化“讲课结束 → 私下问询”的关系。不能用强制低头、移动头显或长说明补叙事。正式教师靠近、脸部表演和低声录音见可暂缓项。 |

P1 应优先于替换美术。D01 按文档的左右并排执行。F04 的分支题目适配方式需要确定。

## 需要实际测试后决定是否改代码

| 编号 | 当前状态 | 需要验证的条件 |
| --- | --- | --- |
| V01 系统菜单与跟踪中断 | 已有 OnApplicationPause 暂停，以及头显失去跟踪/佩戴状态约 0.5 秒后暂停。尚未看到单独的 XR 会话焦点丢失处理，不能据此断言 Meta 系统菜单必然失效。 | 在 Quest Link 内打开系统面板、摘戴头显、短暂失去跟踪并恢复；核验台词、Timeline、转场、角色动作和答题计时都停止，恢复不跳句、不抢按键。 |
| V02 VR 阅读与遮挡 | 既有 Desktop/模拟 VR 验证覆盖多比例、最大字号、反思排版和三条阅读区域。F02 的构图风险是本轮静态推算，F03 的时长来自字幕资源。 | 两轮选项均能看到 Aaron；自然转头时信息卡和想法不妨碍关键内容；最大字号无需费力阅读；反思选中态不重叠；说明约 20–30 秒可以读完，但不增加强制等待。 |
| V03 声音强度与方向 | 当前声源已有 3D 空间设置，汽车音源确实是移动车体的子物体；老师最低增益、单强提示和低强度设置均存在。增益比例不能单独证明主观响度舒适。 | 用实际耳机试听，确认自然事件可定位、车声随车移动、老师始终可懂、音量没有不适跳变；测试低强度和音量设置。音乐是否有使用权另需确认。 |
| V04 过场舒适度与性能 | 既有验证覆盖真实 Quest rig 计算配合模拟跟踪：遮盖下换位、保留头部相对方向、没有可见插值或 Desktop 镜头调用。同座位重播不重复回正。实际头显连接记录只证明已跟踪和立体显示。 | 完整佩戴走通两轮重试、暂停和恢复，不只检查第一次进入记忆。确认没有突转、穿行、头锁死和不适淡变；同时观察 Quest Link 帧稳定性。 |

这些属于验收缺口，不全部是已确认的实现错误。

## 文档规则与待确认事项

| 编号 | 文档依据与状态 | 当前配置与处理 |
| --- | --- | --- |
| D01 选择排版 | UX 第 13 页明确是左右并排，当前是上下排列。 | 2026-11-17 已明确按文档执行左右并排，约 1.5 米、略低于眼高、每卡约 2–3 行，并为 Aaron 的脸保留可见区域。 |
| D02 反思多选 | UX 第 22 页要求团队决定前两个支持性选项能否同时选择。 | 当前第二题为任意多选，包括 “I am unsure” 可以和具体行动同选。需明确是仅前两个可并选、所有项可并选，还是单选；并确定 unsure 和其他答案是否互斥。 |
| D03 最终问法与教育措辞 | UX 提供题干、选项、正确答案和解释，第 21、24 页要求发布前专家审核。 | 当前采用文档已有文本和答案。专家审核按文档安排在发布前。F04 的分支题目适配方式仍需确定。 |
| D04 学习数据保存 | 2026-11-17 用户已决定暂缓保存。 | 数据保存、持久化、导出和报告开发暂缓。当前流程的运行内存状态支持选择、重试和反馈。 |
| D05 音乐和正式资产来源 | UX 第 13 页要求原创或可合法使用的音乐。 | 已接入现有 CarMusic 并随车移动，但工程内未找到足以确认使用权的说明；这不是断言素材侵权。最终替换或补来源记录。 |
| D06 控制说明 | 文档规定 B/Y 用于安全返回，系统按钮用于系统面板；当前 B/Y 还会打开和恢复游戏暂停。 | 这个映射便于测试，且不会直接跳过剧情。建议保留暂停能力，统一说明“返回/暂停”的行为；系统按钮另做 V01 验收，不把 B/Y 暂停误写成系统按钮功能。 |
| D07 分支题目适配 | UX 第 16 页允许首次支持性回应直接进入测验，第 17、20 页的部分题目预设负面情节已经发生。 | 文档未规定适配方式，需要决定采用明确的假设情境题干，还是根据玩家实际经历选择题目。对应 F04。 |

## 可以暂缓的工作及所需资产

| 工作 | 可以暂缓的原因 | 后续需要 |
| --- | --- | --- |
| 正式角色表演、脸部情绪、视线、口型、写字、起身离场及教师靠近 | 已有犹豫、回避、放松、纸面标记和离场的临时实现；正式表现依赖资产，当前可继续用 placeholder 验证时序和可理解性。 | Aaron/老师/同学角色与绑定，面部和目光系统，倾听/犹豫/低头/放松/写字/起身/离场动画，桌边交流和课堂动作。 |
| 两轮选择对白的正式配音 | 当前资源中这些 voice/teacherVoice 仍为空；开场 Timeline 与 essay 结语有 TEMP 配音，课堂和内心旁白也已有音频。其余自动字幕不等同已实现口头表演。 | Teacher/Aaron 两轮引入、四条回应及各分支后果的录音和字幕时码；先敲定文本再正式录制。必要时可先加明确标识的临时配音。 |
| 正式环境、道具、UI 皮肤 | 不阻止修复构图、交互和阅读问题。 | 会谈/课堂环境、桌面纸张与作业单、笔/包/手机/时钟/车、提示和界面视觉规范；保持字幕、想法和信息 UI 三种层次。 |
| 通用动态避让系统 | 当前只有一个受控课堂，可以先解决有限目标。 | 当前先做关键物体清单与可用文字位置；扩场景后再做通用求解。 |
| 原生 Quest 独立运行及 Android 构建优化 | 用户已明确当前沿用 PC Quest Link。 | 另立平台阶段；本轮不作为遗漏。 |
| 家庭作业、派对、更多情节与拉开测验间隔 | Narrative 第 8 页及 UX 第 24 页明确是完整游戏扩展。 | 新剧本、交互和场景资产；复用当前流程和学习机制。 |
| 工作坊持久化、汇总和报告 | 2026-11-17 用户已决定暂缓保存和导出。 | 恢复这项工作时再确定保存字段、期限、访问方式、报告模板和参与者说明。 |

## 已经基本符合的部分

- 主体验顺序、教师身份开场、最初五句会谈、Aaron 回忆、回到教师机位和课后私下会谈均有对应实现。
- 第一次回忆已使用台词触发的淡出、课堂声音先入和遮盖下换位；VR 不调用 Desktop 的可见移动或转向。其他换位也已有遮盖处理，具体舒适度见 V04。
- 信息 UI 和对白字幕使用独立对象；课堂没有常驻多余按钮，射线在需要交互的界面启用；P 键 GM 是开发专用路径。
- 想法有音频、独立样式与标签，位置约低于视线 12°、距离约 1.64 米，缓慢跟随并按段替换；当前 18 段文本符合短句方向，剩余问题见 F08。
- 老师字幕默认有说话者，只显示当前片段，无历史/逐字稿，不受分心模糊处理。时间切分仍有 F03。
- 三级提示约在 0/2/4.5 秒递进，注视后减弱；有单个强提示管理、老师声音保留、返回老师的小提示和超时继续，不通过自动转动摄像机完成引导。
- 两轮均有正负后果、解释、负面后重试、保留首次选择、首次支持性选择直接进入测验。
- 四份说明分别为 50、48、51、50 词，均为一页、短标题、一个主要困难标签、Continue；有背景轻暗化，无强制读秒。主标签简化符合 UX“一标签”的要求，完整多概念信息仍在其他内容和回顾中。
- 两份测验共 3+4 题，一次一题、每题 4 个选项、无倒计时、每次作答有解释、答错重试、正确才能正常继续；GM 跳题单独标记开发跳过。
- 两道可跳过反思和一个可选主持讨论提示，以及结束、概念回顾和重启都有对应实现；第二题的组合规则仍是 D02。

## 建议实施顺序

1. 先修 F01/F02：目标和界面构图，解决 VR 转头负担与看不到 Aaron 的问题。
2. 修 F03，并选定 F04 的处理方式：玩家能读懂，也只被问到有语境的内容。
3. 修 F05–F08：自然声音、单次通知、聊天清晰度、想法有限避让和内容校验。
4. 补 F09 的占位叙事铺垫，再做 V01–V04 的完整 Quest Link 佩戴验收。
5. 根据 D01–D06 定稿、做专家和外部审核，再替换正式录音/动画、接工作坊保存报告及扩展场景。

## 逐句与列表项对照

下方按 PDF 原有页码保留可独立判断的句子和列表项；纯标题和“如下”等引导语仅用于定位。跨页的半句并回原条目。对白按原文段落核对，允许已经采用的简洁改写；不把标点或具体分心措辞差异当作功能错误。重复要求保留，因此条目数量不等于独立缺陷数量。

### 关键实现定位

| 对照事项 | 当前文件位置 |
| --- | --- |
| F01/F05/F06 事件接线 | `Assets/Scenes/ClassroomPrototype.unity`：1638 行起为事件列表；1680 行为 Backpack；1714 行为 Phone notification；1824 行为 Sneeze。场景里的角色、目标与音源应一并调整。 |
| F02 选择页与解释页共用背景 | `Assets/Scripts/Prototype/ClassroomConversationController.cs` 的 Render/UpdateSurfaces；`Assets/Resources/ConversationPresentation.asset` 的 informationMin/Max；场景 80287 行起的 InformationSurface，背景 alpha 为 0.97。 |
| F03 极短字幕 | `Assets/Resources/TeacherLectureSubtitles.asset`：40、49、130 行等；来源整理脚本为 `Tools/PrototypeAudio/PrepareLectureSubtitles.py`，不能只临时改显示代码掩盖时码问题。 |
| F04 负面分支题干 | `Assets/Resources/ClassroomQuizOne.asset:19`、`Assets/Resources/ClassroomQuizTwo.asset:19`；`ClassroomConversationController.Advance` 在支持性解释后直接 Complete。 |
| F06 手机表现时限 | `Assets/Scripts/Prototype/ClassroomPropMotion.cs:29` 起；场景里的 PhoneVibration AudioSource 设置 Loop。 |
| F07 谈话听清 | `Assets/Scripts/Prototype/AttentionCueController.cs:55` 起的 GainFor；`ClassroomExperienceDirector.cs:280` 等待谈话结束后进入想法。 |
| F08 文本内容校验 | `Assets/Scripts/Prototype/InnerThoughtPresentation.cs:34` 分段；`VRClassroomUI` 处理世界空间阅读区跟随。 |
| D01 上下排列 | `Assets/Scripts/Editor/ReadablePresentationSetup.cs:82` 创建 VerticalLayoutGroup；当前保存场景也使用此布局。 |

### Narrative 逐条记录


#### PDF 第 1 页

| 定位 | 原句或列表项 | 判定 | 当前依据与处理 |
| --- | --- | --- | --- |
| N01-01 | This document outlines the current classroom narrative for Open Tabs. | 背景/范围 | 当前实现为课堂精简原型与完整学习闭环。 |
| N01-02 | It includes the introduction, the classroom sequence already prototyped, and two new dialogue scenes that teach and assess the player’s understanding of ADHD-related difficulties. | 背景/范围 | 当前实现为课堂精简原型与完整学习闭环。 |
| N01-03 | This is a condensed narrative for the current prototype. | 背景/范围 | 当前实现为课堂精简原型与完整学习闭环。 |
| N01-04 | The complete game is intended to be longer and may include more dialogue, interactions, classroom moments, reflection, and additional scenarios. | 可暂缓 | 完整游戏扩展；当前为精简课堂原型，家庭/派对/更多间隔不属于当前遗漏。 |
| N01-05 | This version establishes the central story and learning loop. | 背景/范围 | 当前实现为课堂精简原型与完整学习闭环。 |
| N01-06 | Executive dysfunction: Difficulty managing attention, holding instructions in mind, organizing steps, and deciding what to do next. | 内容已覆盖 | 两轮解释、题库和七条结束回顾覆盖四概念；准确性仍属 D03。 |
| N01-07 | Task paralysis: Wanting or intending to complete a task but feeling unable to begin. | 内容已覆盖 | 两轮解释、题库和七条结束回顾覆盖四概念；准确性仍属 D03。 |
| N01-08 | Time blindness: Difficulty sensing how much time has passed or estimating how long a task will take. | 内容已覆盖 | 两轮解释、题库和七条结束回顾覆盖四概念；准确性仍属 D03。 |
| N01-09 | Rejection sensitivity: A strong emotional response to perceived criticism, disappointment, or rejection that may cause Aaron to become ashamed or withdraw. | 内容已覆盖 | 两轮解释、题库和七条结束回顾覆盖四概念；准确性仍属 D03。 |
| N01-10 | Aaron represents one possible ADHD experience. | 已对齐 | ClassroomEnding.completedMessage 明确体验非普遍代表。 |
| N01-11 | The narrative should not suggest that every person with ADHD has the same experiences. | 已对齐 | ClassroomEnding.completedMessage 明确体验非普遍代表。 |
| N01-12 | Final dialogue and educational explanations should be reviewed by an ADHD expert. | 待审核 | D03：内容已有原型版本；不等同 ADHD 专家对措辞/答案的审核。 |
| N01-13 | The player begins as Aaron’s teacher and learns that he has missed another assignment. | 已对齐 | 体验流程、对白/题库/结束内容及既有流程验证。 |
| N01-14 | The player enters Aaron’s perspective during the class when the assignment was introduced. | 已对齐 | 体验流程、对白/题库/结束内容及既有流程验证。 |
| N01-15 | Ordinary classroom events compete for Aaron’s attention while the teacher gives detailed instructions. | 已对齐 | 体验流程、对白/题库/结束内容及既有流程验证。 |
| N01-16 | The teacher notices that Aaron is distracted. The first dialogue assessment begins. | 已对齐 | 体验流程、对白/题库/结束内容及既有流程验证。 |
| N01-17 | The player sees the consequence of their response, learns what Aaron is experiencing, retries if necessary, and answers a short quiz. | 已对齐 | 体验流程、对白/题库/结束内容及既有流程验证。 |

#### PDF 第 2 页

| 定位 | 原句或列表项 | 判定 | 当前依据与处理 |
| --- | --- | --- | --- |
| N02-01 | The player returns to the conversation about the missing assignment. The second dialogue assessment begins. | 已对齐 | ClassroomOpeningMeeting + OpeningMeeting_TEMP Timeline + ClassroomMemoryTransition；开场无选择，声先入后换位。 |
| N02-02 | The player sees how a supportive response helps Aaron identify a manageable first step, then completes a final quiz and reflection. | 已对齐 | ClassroomOpeningMeeting + OpeningMeeting_TEMP Timeline + ClassroomMemoryTransition；开场无选择，声先入后换位。 |
| N02-03 | The player begins in a quiet classroom or meeting space from the teacher’s point of view. | 已对齐 | ClassroomOpeningMeeting + OpeningMeeting_TEMP Timeline + ClassroomMemoryTransition；开场无选择，声先入后换位。 |
| N02-04 | Aaron is sitting across from them. | 已对齐 | ClassroomOpeningMeeting + OpeningMeeting_TEMP Timeline + ClassroomMemoryTransition；开场无选择，声先入后换位。 |
| N02-05 | The mood is serious but not hostile. | 占位已覆盖 | 开场 Timeline 的几何动作与教师机位已有；自然表演与低声录音需正式资产。 |
| N02-06 | On-screen text: “Aaron hasn’t handed in his assignment. Again.” | 已对齐 | ClassroomOpeningMeeting + OpeningMeeting_TEMP Timeline + ClassroomMemoryTransition；开场无选择，声先入后换位。 |
| N02-07 | Teacher: “Aaron, you’re the only one who hasn’t handed in the assignment. Can you tell me what happened?” | 已对齐 | ClassroomOpeningMeeting + OpeningMeeting_TEMP Timeline + ClassroomMemoryTransition；开场无选择，声先入后换位。 |
| N02-08 | Aaron: “I’m sorry, Mr. Jason. I was going to do it.” | 已对齐 | ClassroomOpeningMeeting + OpeningMeeting_TEMP Timeline + ClassroomMemoryTransition；开场无选择，声先入后换位。 |
| N02-09 | Teacher: “You seemed to understand it in class. I’m not sure what’s getting in the way.” | 已对齐 | ClassroomOpeningMeeting + OpeningMeeting_TEMP Timeline + ClassroomMemoryTransition；开场无选择，声先入后换位。 |
| N02-10 | Aaron looks away. | 占位已覆盖 | 开场 Timeline 的几何动作与教师机位已有；自然表演与低声录音需正式资产。 |
| N02-11 | His silence may appear like avoidance or a lack of interest. | 已对齐 | ClassroomOpeningMeeting + OpeningMeeting_TEMP Timeline + ClassroomMemoryTransition；开场无选择，声先入后换位。 |
| N02-12 | The teacher tries to regain his attention. | 已对齐 | ClassroomOpeningMeeting + OpeningMeeting_TEMP Timeline + ClassroomMemoryTransition；开场无选择，声先入后换位。 |
| N02-13 | Teacher: “Aaron?” | 已对齐 | ClassroomOpeningMeeting + OpeningMeeting_TEMP Timeline + ClassroomMemoryTransition；开场无选择，声先入后换位。 |
| N02-14 | Teacher: “Are you listening?” | 已对齐 | ClassroomOpeningMeeting + OpeningMeeting_TEMP Timeline + ClassroomMemoryTransition；开场无选择，声先入后换位。 |
| N02-15 | The meeting fades away. | 已对齐 | ClassroomOpeningMeeting + OpeningMeeting_TEMP Timeline + ClassroomMemoryTransition；开场无选择，声先入后换位。 |
| N02-16 | Sounds from the earlier classroom begin. | 已对齐 | ClassroomOpeningMeeting + OpeningMeeting_TEMP Timeline + ClassroomMemoryTransition；开场无选择，声先入后换位。 |
| N02-17 | The player shifts into Aaron’s seated perspective during the lesson when the assignment was introduced. | 已对齐 | ClassroomOpeningMeeting + OpeningMeeting_TEMP Timeline + ClassroomMemoryTransition；开场无选择，声先入后换位。 |

#### PDF 第 3 页

| 定位 | 原句或列表项 | 判定 | 当前依据与处理 |
| --- | --- | --- | --- |
| N03-01 | The teacher explains the essay assignment. | 已对齐 | ClassroomExperienceDirector 的 10 个事件、讲课录音/字幕和两轮学习内容；具体措辞允许调整。 |
| N03-02 | The instructions include the required materials, heading information, essay length, paragraph structure, use of sources, and how students should use their time. | 已对齐 | ClassroomExperienceDirector 的 10 个事件、讲课录音/字幕和两轮学习内容；具体措辞允许调整。 |
| N03-03 | The final teacher script must be checked so that every later quiz answer matches the information spoken during this scene. | 待内容联审 | 讲课包含六类说明，结语已改 essay；当前 7 题主要考概念，另有 F04 分支语境问题。 |
| N03-04 | While the teacher continues speaking, ordinary classroom events repeatedly compete for Aaron’s attention: | 已对齐 | ClassroomExperienceDirector 的 10 个事件、讲课录音/字幕和两轮学习内容；具体措辞允许调整。 |
| N03-05 | Students nearby discuss a Friday game. Aaron remembers that he wants to sign up. | 部分符合 | 事件及文本已接入；位置在后方见 F01，注视后听清见 F07。 |
| N03-06 | Aaron notices that his pen is out of ink and begins looking for another one. | 部分符合 | 笔/书包目标和想法已有；自然刮纸声音缺失见 F05。 |
| N03-07 | His phone vibrates. He remembers that he needs to reply to his mom. | 部分符合 | 事件/想法已有；单次振动与短亮屏见 F06。 |
| N03-08 | He tries to return to the teacher but realizes that he has missed part of the instructions. | 已对齐 | ClassroomExperienceDirector 的 10 个事件、讲课录音/字幕和两轮学习内容；具体措辞允许调整。 |
| N03-09 | The teacher asks whether everything is clear. Another student says yes. Aaron wonders how everyone else seems to understand. | 已对齐 | ClassroomExperienceDirector 的 10 个事件、讲课录音/字幕和两轮学习内容；具体措辞允许调整。 |
| N03-10 | A student sneezes, leading Aaron to think about the weather and whether he received his flu shot. | 部分符合 | 事件/想法已有；声源与角色在后方见 F01。 |
| N03-11 | Aaron tries to return again, but the instructions now feel even harder to follow. | 已对齐 | ClassroomExperienceDirector 的 10 个事件、讲课录音/字幕和两轮学习内容；具体措辞允许调整。 |
| N03-12 | The clock becomes noticeable. Time feels slow in the moment, even though Aaron is losing track of it. | 已对齐 | ClassroomExperienceDirector 的 10 个事件、讲课录音/字幕和两轮学习内容；具体措辞允许调整。 |
| N03-13 | A car passes outside playing music. Aaron recognizes the song and follows it in his head. | 已对齐 | ClassroomExperienceDirector 的 10 个事件、讲课录音/字幕和两轮学习内容；具体措辞允许调整。 |
| N03-14 | The teacher announces that the class can begin working on the essay. | 已对齐 | ClassroomExperienceDirector 的 10 个事件、讲课录音/字幕和两轮学习内容；具体措辞允许调整。 |
| N03-15 | Aaron is not choosing to ignore the teacher. | 已对齐 | ClassroomExperienceDirector 的 10 个事件、讲课录音/字幕和两轮学习内容；具体措辞允许调整。 |
| N03-16 | He repeatedly tries to return his attention to the lesson, but each return requires effort and he has already missed information. | 已对齐 | ClassroomExperienceDirector 的 10 个事件、讲课录音/字幕和两轮学习内容；具体措辞允许调整。 |
| N03-17 | This dialogue takes place during the classroom lesson. | 已确认取舍 | 用户已确认第一次选择在完整课堂段完成后；不恢复旧稿的课堂中途打断。 |
| N03-18 | It focuses on executive dysfunction and rejection sensitivity. | 已对齐 | ClassroomExperienceDirector 的 10 个事件、讲课录音/字幕和两轮学习内容；具体措辞允许调整。 |

#### PDF 第 4 页

| 定位 | 原句或列表项 | 判定 | 当前依据与处理 |
| --- | --- | --- | --- |
| N04-01 | The teacher notices that Aaron has been looking away and is not following the current instruction. | 已对齐 | ClassroomConversationOne 与 QuizOne：两回应、原意改写、后果、解释、负面重试和 3 题。 |
| N04-02 | Teacher: “Aaron, are you following along?” | 已对齐 | ClassroomConversationOne 与 QuizOne：两回应、原意改写、后果、解释、负面重试和 3 题。 |
| N04-03 | Aaron hesitates. | 占位已覆盖 | ClassroomConversationOne/AaronConversationPose；能表达基本后果，正式情绪/动作见暂缓资产。 |
| N04-04 | He knows that he missed part of the explanation and notices that the other students seem ready to begin. | 已对齐 | ClassroomConversationOne 与 QuizOne：两回应、原意改写、后果、解释、负面重试和 3 题。 |
| N04-05 | Aaron: “I think so.” | 已对齐 | ClassroomConversationOne 与 QuizOne：两回应、原意改写、后果、解释、负面重试和 3 题。 |
| N04-06 | Two believable responses appear. | 已对齐 | ClassroomConversationOne 与 QuizOne：两回应、原意改写、后果、解释、负面重试和 3 题。 |
| N04-07 | They are not labelled as supportive or unsupportive before the player chooses. | 已对齐 | ClassroomConversationOne 与 QuizOne：两回应、原意改写、后果、解释、负面重试和 3 题。 |
| N04-08 | Option A: “Aaron, you need to pay attention. Everyone else seems to understand.” | 已对齐 | ClassroomConversationOne 与 QuizOne：两回应、原意改写、后果、解释、负面重试和 3 题。 |
| N04-09 | Option B: “It looks like you may have lost track of where we are. Would it help if I repeated the current step?” | 已对齐 | ClassroomConversationOne 与 QuizOne：两回应、原意改写、后果、解释、负面重试和 3 题。 |
| N04-10 | Aaron becomes embarrassed. | 占位已覆盖 | ClassroomConversationOne/AaronConversationPose；能表达基本后果，正式情绪/动作见暂缓资产。 |
| N04-11 | He notices that other students may have heard the teacher. | 占位已覆盖 | ClassroomConversationOne/AaronConversationPose；能表达基本后果，正式情绪/动作见暂缓资产。 |
| N04-12 | He looks down and stops asking for clarification. | 占位已覆盖 | ClassroomConversationOne/AaronConversationPose；能表达基本后果，正式情绪/动作见暂缓资产。 |
| N04-13 | Aaron: “No, it’s okay. I understand.” | 已对齐 | ClassroomConversationOne 与 QuizOne：两回应、原意改写、后果、解释、负面重试和 3 题。 |
| N04-14 | Aaron still does not understand, but he hides his confusion because admitting it now feels more uncomfortable. | 已对齐 | ClassroomConversationOne 与 QuizOne：两回应、原意改写、后果、解释、负面重试和 3 题。 |
| N04-15 | Aaron was trying to follow the lesson, but competing information made it difficult to hold the instructions in mind. | 已对齐 | ClassroomConversationOne 与 QuizOne：两回应、原意改写、后果、解释、负面重试和 3 题。 |
| N04-16 | Telling him to pay attention treats the behaviour as a choice and compares him with other students. | 已对齐 | ClassroomConversationOne 与 QuizOne：两回应、原意改写、后果、解释、负面重试和 3 题。 |
| N04-17 | This can increase shame and make him less likely to ask for help. | 已对齐 | ClassroomConversationOne 与 QuizOne：两回应、原意改写、后果、解释、负面重试和 3 题。 |
| N04-18 | Difficulties shown: Executive dysfunction and rejection sensitivity. | 已对齐（简化显示） | 解释页只显示一个 primaryDifficultyLabel，符合 UX 第 16 页；完整概念由解释/题库/结束回顾覆盖。 |
| N04-19 | The player is prompted to replay the conversation and try the other response. | 已对齐 | ClassroomConversationOne 与 QuizOne：两回应、原意改写、后果、解释、负面重试和 3 题。 |

#### PDF 第 5 页

| 定位 | 原句或列表项 | 判定 | 当前依据与处理 |
| --- | --- | --- | --- |
| N05-01 | The teacher responds without calling attention to Aaron in front of the class. | 已对齐 | ClassroomConversationOne 与 QuizOne：两回应、原意改写、后果、解释、负面重试和 3 题。 |
| N05-02 | Aaron feels safer admitting that he lost track of the instructions. | 占位已覆盖 | ClassroomConversationOne/AaronConversationPose；能表达基本后果，正式情绪/动作见暂缓资产。 |
| N05-03 | Aaron: “I heard the part about the essay, but I missed what we’re supposed to do first.” | 已对齐 | ClassroomConversationOne 与 QuizOne：两回应、原意改写、后果、解释、负面重试和 3 题。 |
| N05-04 | Teacher: “Start by writing the heading and reading the first question. I can check back with you in a few minutes.” | 已对齐 | ClassroomConversationOne 与 QuizOne：两回应、原意改写、后果、解释、负面重试和 3 题。 |
| N05-05 | Aaron turns back to his page and begins with the current step. | 占位已覆盖 | ClassroomConversationOne/AaronConversationPose；能表达基本后果，正式情绪/动作见暂缓资产。 |
| N05-06 | The supportive response does not assume that Aaron was ignoring the lesson. | 已对齐 | ClassroomConversationOne 与 QuizOne：两回应、原意改写、后果、解释、负面重试和 3 题。 |
| N05-07 | It identifies the immediate problem and gives him one clear point of re-entry. | 已对齐 | ClassroomConversationOne 与 QuizOne：两回应、原意改写、后果、解释、负面重试和 3 题。 |
| N05-08 | This reduces embarrassment and supports the executive skills needed to continue. | 已对齐 | ClassroomConversationOne 与 QuizOne：两回应、原意改写、后果、解释、负面重试和 3 题。 |
| N05-09 | Difficulties shown: Executive dysfunction and rejection sensitivity. | 已对齐（简化显示） | 解释页只显示一个 primaryDifficultyLabel，符合 UX 第 16 页；完整概念由解释/题库/结束回顾覆盖。 |
| N05-10 | A short quiz checks whether the player understands the scene. | 已对齐 | ClassroomConversationOne 与 QuizOne：两回应、原意改写、后果、解释、负面重试和 3 题。 |
| N05-11 | Why did Aaron say that he understood even though he was still confused? | 需改 | F04：支持性分支首次通关时，没有看过本题依赖的负面后果。 |
| N05-12 | Which ADHD-related difficulty made it harder for Aaron to hold and return to the instructions? | 已对齐 | ClassroomConversationOne 与 QuizOne：两回应、原意改写、后果、解释、负面重试和 3 题。 |
| N05-13 | Why was offering one current step more supportive than telling Aaron to pay attention? | 已对齐 | ClassroomConversationOne 与 QuizOne：两回应、原意改写、后果、解释、负面重试和 3 题。 |
| N05-14 | After the quiz, the classroom sequence continues until the teacher tells the students to begin working on the essay. | 已确认取舍 | 用户已确认第一次选择在完整课堂段完成后；不恢复旧稿的课堂中途打断。 |
| N05-15 | The classroom fades out. | 已对齐 | ClassroomConversationOne 与 QuizOne：两回应、原意改写、后果、解释、负面重试和 3 题。 |
| N05-16 | The player returns to the original meeting with Aaron from the teacher’s point of view. | 已对齐 | ClassroomConversationOne 与 QuizOne：两回应、原意改写、后果、解释、负面重试和 3 题。 |

#### PDF 第 6 页

| 定位 | 原句或列表项 | 判定 | 当前依据与处理 |
| --- | --- | --- | --- |
| N06-01 | On-screen text: “The same moment. A different understanding.” | 已对齐 | ReturnToMeeting 字幕、教师座位、私下环境、ConversationTwo 两分支、解释和 QuizTwo。 |
| N06-02 | Teacher: “We don’t have to figure everything out right now. Which part feels hardest?” | 已对齐 | ReturnToMeeting 字幕、教师座位、私下环境、ConversationTwo 两分支、解释和 QuizTwo。 |
| N06-03 | Aaron: “I don’t really know where to start. I think about everything I have to do, and then I run out of time.” | 已对齐 | ReturnToMeeting 字幕、教师座位、私下环境、ConversationTwo 两分支、解释和 QuizTwo。 |
| N06-04 | Aaron pauses before adding more. | 占位已覆盖 | ClassroomConversationTwo/AaronConversationPose 的停顿、低头、放松和离场；正式表演待资产。 |
| N06-05 | Aaron: “Then I know you’ll be disappointed that it isn’t done, so I keep avoiding it.” | 已对齐 | ReturnToMeeting 字幕、教师座位、私下环境、ConversationTwo 两分支、解释和 QuizTwo。 |
| N06-06 | This dialogue focuses on task paralysis, time blindness, executive dysfunction, and the effect of shame on asking for help. | 已对齐 | ReturnToMeeting 字幕、教师座位、私下环境、ConversationTwo 两分支、解释和 QuizTwo。 |
| N06-07 | Two believable responses appear. | 已对齐 | ReturnToMeeting 字幕、教师座位、私下环境、ConversationTwo 两分支、解释和 QuizTwo。 |
| N06-08 | They are not labelled before the player chooses. | 已对齐 | ReturnToMeeting 字幕、教师座位、私下环境、ConversationTwo 两分支、解释和 QuizTwo。 |
| N06-09 | Option A: “You had enough time. You need to manage it better and make yourself start earlier.” | 已对齐 | ReturnToMeeting 字幕、教师座位、私下环境、ConversationTwo 两分支、解释和 QuizTwo。 |
| N06-10 | Option B: “It sounds like getting started and organizing the steps felt overwhelming. Would it help if we chose the first step together?” | 已对齐 | ReturnToMeeting 字幕、教师座位、私下环境、ConversationTwo 两分支、解释和 QuizTwo。 |
| N06-11 | Aaron becomes quieter. | 占位已覆盖 | ClassroomConversationTwo/AaronConversationPose 的停顿、低头、放松和离场；正式表演待资产。 |
| N06-12 | The response confirms his fear that the teacher sees the missing assignment as a lack of effort. | 占位已覆盖 | ClassroomConversationTwo/AaronConversationPose 的停顿、低头、放松和离场；正式表演待资产。 |
| N06-13 | Aaron: “I know. I’ll try harder next time.” | 已对齐 | ReturnToMeeting 字幕、教师座位、私下环境、ConversationTwo 两分支、解释和 QuizTwo。 |
| N06-14 | Aaron leaves without a clearer starting point. | 占位已覆盖 | ClassroomConversationTwo/AaronConversationPose 的停顿、低头、放松和离场；正式表演待资产。 |
| N06-15 | The assignment still feels overwhelming, and he is less likely to ask the teacher for help. | 已对齐 | ReturnToMeeting 字幕、教师座位、私下环境、ConversationTwo 两分支、解释和 QuizTwo。 |

#### PDF 第 7 页

| 定位 | 原句或列表项 | 判定 | 当前依据与处理 |
| --- | --- | --- | --- |
| N07-01 | Aaron already knew that the assignment mattered. | 已对齐 | ReturnToMeeting 字幕、教师座位、私下环境、ConversationTwo 两分支、解释和 QuizTwo。 |
| N07-02 | The problem was not a lack of concern. | 已对齐 | ReturnToMeeting 字幕、教师座位、私下环境、ConversationTwo 两分支、解释和 QuizTwo。 |
| N07-03 | Task paralysis made beginning feel overwhelming, while time blindness made it difficult to judge how much time remained. | 已对齐 | ReturnToMeeting 字幕、教师座位、私下环境、ConversationTwo 两分支、解释和 QuizTwo。 |
| N07-04 | General advice to try harder or manage time better does not provide the structure he needs. | 已对齐 | ReturnToMeeting 字幕、教师座位、私下环境、ConversationTwo 两分支、解释和 QuizTwo。 |
| N07-05 | Difficulties shown: Task paralysis, time blindness, and rejection sensitivity. | 已对齐（简化显示） | 解释页只显示一个 primaryDifficultyLabel，符合 UX 第 16 页；完整概念由解释/题库/结束回顾覆盖。 |
| N07-06 | The player is prompted to replay the conversation and try the other response. | 已对齐 | ReturnToMeeting 字幕、教师座位、私下环境、ConversationTwo 两分支、解释和 QuizTwo。 |
| N07-07 | Aaron is given a smaller and more manageable question. | 已对齐 | ReturnToMeeting 字幕、教师座位、私下环境、ConversationTwo 两分支、解释和 QuizTwo。 |
| N07-08 | Instead of defending himself, he begins identifying an action he can take. | 已对齐 | ReturnToMeeting 字幕、教师座位、私下环境、ConversationTwo 两分支、解释和 QuizTwo。 |
| N07-09 | Aaron: “I could read the first question and write down a few ideas.” | 已对齐 | ReturnToMeeting 字幕、教师座位、私下环境、ConversationTwo 两分支、解释和 QuizTwo。 |
| N07-10 | Teacher: “Sounds like a good starting point. Let’s check in again later.” | 已对齐 | ReturnToMeeting 字幕、教师座位、私下环境、ConversationTwo 两分支、解释和 QuizTwo。 |
| N07-11 | Aaron’s posture relaxes slightly. | 占位已覆盖 | ClassroomConversationTwo/AaronConversationPose 的停顿、低头、放松和离场；正式表演待资产。 |
| N07-12 | He leaves with a specific first step and a plan to reconnect with the teacher. | 占位已覆盖 | ClassroomConversationTwo/AaronConversationPose 的停顿、低头、放松和离场；正式表演待资产。 |
| N07-13 | The supportive response recognizes that wanting to complete a task and being able to begin it are not always the same. | 已对齐 | ReturnToMeeting 字幕、教师座位、私下环境、ConversationTwo 两分支、解释和 QuizTwo。 |
| N07-14 | Choosing one first step reduces the number of decisions Aaron must manage. | 已对齐 | ReturnToMeeting 字幕、教师座位、私下环境、ConversationTwo 两分支、解释和 QuizTwo。 |
| N07-15 | The response also avoids blame, making it easier for him to remain involved in solving the problem. | 已对齐 | ReturnToMeeting 字幕、教师座位、私下环境、ConversationTwo 两分支、解释和 QuizTwo。 |
| N07-16 | Difficulties shown: Task paralysis, time blindness, executive dysfunction, and rejection sensitivity. | 已对齐（简化显示） | 解释页只显示一个 primaryDifficultyLabel，符合 UX 第 16 页；完整概念由解释/题库/结束回顾覆盖。 |
| N07-17 | A short quiz checks whether the player can explain why the supportive response is more useful. | 已对齐 | ReturnToMeeting 字幕、教师座位、私下环境、ConversationTwo 两分支、解释和 QuizTwo。 |
| N07-18 | Why was telling Aaron to manage his time better not enough to help him? | 需改 | F04：先选支持性回应时，题干仍使用未见过的负面事件语境。 |
| N07-19 | Which ADHD-related difficulties contributed to the missing assignment? | 已对齐 | ReturnToMeeting 字幕、教师座位、私下环境、ConversationTwo 两分支、解释和 QuizTwo。 |

#### PDF 第 8 页

| 定位 | 原句或列表项 | 判定 | 当前依据与处理 |
| --- | --- | --- | --- |
| N08-01 | What did choosing one first step help Aaron do? | 已对齐 | 7 道概念题与反思覆盖原因和迁移，不仅记录是否选中预期回应。 |
| N08-02 | Which response could you use with a real student in a similar situation? | 已对齐（按 UX 细化） | 两道可跳过的封闭反思 + 可选主持讨论，不要求键入；多选规则见 D02。 |
| N08-03 | The experience ends with a short reflection. | 已对齐（按 UX 细化） | 两道可跳过的封闭反思 + 可选主持讨论，不要求键入；多选规则见 D02。 |
| N08-04 | The player may answer privately, discuss the questions with a workshop facilitator, or continue without typing. | 已对齐（按 UX 细化） | 两道可跳过的封闭反思 + 可选主持讨论，不要求键入；多选规则见 D02。 |
| N08-05 | What changed after seeing Aaron’s perspective? | 已对齐（按 UX 细化） | 两道可跳过的封闭反思 + 可选主持讨论，不要求键入；多选规则见 D02。 |
| N08-06 | Which response would you use with a real student, and why? | 已对齐（按 UX 细化） | 两道可跳过的封闭反思 + 可选主持讨论，不要求键入；多选规则见 D02。 |
| N08-07 | What could you ask before assuming that a student did not try? | 已对齐（按 UX 细化） | 两道可跳过的封闭反思 + 可选主持讨论，不要求键入；多选规则见 D02。 |
| N08-08 | The player’s first dialogue choice | 内存已实现 | ExperienceLearningSession.Capture 保留首次/最终回应、重试、答案和时间；不等于持久化/报告完成，见 D04。 |
| N08-09 | Whether they replayed the conversation | 内存已实现 | ExperienceLearningSession.Capture 保留首次/最终回应、重试、答案和时间；不等于持久化/报告完成，见 D04。 |
| N08-10 | Their quiz answers | 内存已实现 | ExperienceLearningSession.Capture 保留首次/最终回应、重试、答案和时间；不等于持久化/报告完成，见 D04。 |
| N08-11 | The number of attempts | 内存已实现 | ExperienceLearningSession.Capture 保留首次/最终回应、重试、答案和时间；不等于持久化/报告完成，见 D04。 |
| N08-12 | How long they took to respond | 内存已实现 | ExperienceLearningSession.Capture 保留首次/最终回应、重试、答案和时间；不等于持久化/报告完成，见 D04。 |
| N08-13 | These results can help the team evaluate whether players understand the ADHD-related difficulty and can identify a more supportive response. | 内存已实现 | ExperienceLearningSession.Capture 保留首次/最终回应、重试、答案和时间；不等于持久化/报告完成，见 D04。 |
| N08-14 | The assessment should not rely only on whether the player chooses the expected dialogue option. | 内存已实现 | ExperienceLearningSession.Capture 保留首次/最终回应、重试、答案和时间；不等于持久化/报告完成，见 D04。 |
| N08-15 | The quizzes and reflection ask the player to explain why the response is supportive and how it relates to the difficulty Aaron is experiencing. | 内存已实现 | ExperienceLearningSession.Capture 保留首次/最终回应、重试、答案和时间；不等于持久化/报告完成，见 D04。 |
| N08-16 | This prototype covers one shortened classroom narrative. | 可暂缓 | 完整游戏扩展；当前为精简课堂原型，家庭/派对/更多间隔不属于当前遗漏。 |
| N08-17 | The complete game could include more natural conversation, additional classroom interactions, quieter moments between assessments, and multiple examples of each ADHD-related difficulty. | 可暂缓 | 完整游戏扩展；当前为精简课堂原型，家庭/派对/更多间隔不属于当前遗漏。 |
| N08-18 | Future scenarios, including homework at home and a high-school party, could use the same structure while presenting different contexts and support strategies. | 可暂缓 | 完整游戏扩展；当前为精简课堂原型，家庭/派对/更多间隔不属于当前遗漏。 |
| N08-19 | The full game should not feel like a continuous series of quizzes. | 可暂缓 | 完整游戏扩展；当前为精简课堂原型，家庭/派对/更多间隔不属于当前遗漏。 |
| N08-20 | Assessment moments should be spaced between story and interaction so the player has time to experience Aaron’s perspective before being asked to explain what they learned. | 可暂缓 | 完整游戏扩展；当前为精简课堂原型，家庭/派对/更多间隔不属于当前遗漏。 |

#### PDF 第 9 页

| 定位 | 原句或列表项 | 判定 | 当前依据与处理 |
| --- | --- | --- | --- |
| N09-01 | Final dialogue wording | 待定稿 | D03/D04；当前资源为可修改的原型，不冒充已获最终审核。 |
| N09-02 | Whether the teacher addresses Aaron privately or in front of the class | 按 UX 细化 | UX 第 13、18 页规定低声/私下环境；当前第一轮的铺垫和正式表现仍见 F09。 |
| N09-03 | The exact quiz questions and answer options | 待定稿 | D03/D04；当前资源为可修改的原型，不冒充已获最终审核。 |
| N09-04 | Expert-approved explanations and correct answers | 待审核 | D03：内容已有原型版本；不等同 ADHD 专家对措辞/答案的审核。 |
| N09-05 | Whether players must answer correctly before continuing | 已对齐 | UX 第 17 页已明确要求答对继续，LearningQuizController 正常流程执行该规则。 |
| N09-06 | What assessment data can be collected and stored during workshops | 待敲定 | D04：当前只在内存中 Capture；保存、访问、报告和同意规则尚未确定。 |
| N09-07 | How rejection sensitivity should be described accurately and respectfully | 待审核 | D03：内容已有原型版本；不等同 ADHD 专家对措辞/答案的审核。 |

### UX 逐条记录


#### PDF 第 1 页

| 定位 | 原句或列表项 | 判定 | 当前依据与处理 |
| --- | --- | --- | --- |
| U01-01 | This document explains how the player moves through and interacts with the current Open Tabs classroom experience. | 背景/范围 | 此页介绍设计范围及旧 Android 原型；当前平台按用户指示使用 PC Quest Link。 |
| U01-02 | The complete user flow | 背景/范围 | 此页介绍设计范围及旧 Android 原型；当前平台按用户指示使用 PC Quest Link。 |
| U01-03 | What the player sees and hears | 背景/范围 | 此页介绍设计范围及旧 Android 原型；当前平台按用户指示使用 PC Quest Link。 |
| U01-04 | Camera behaviour | 背景/范围 | 此页介绍设计范围及旧 Android 原型；当前平台按用户指示使用 PC Quest Link。 |
| U01-05 | Meta Quest 2 controls | 背景/范围 | 此页介绍设计范围及旧 Android 原型；当前平台按用户指示使用 PC Quest Link。 |
| U01-06 | Attention cues | 背景/范围 | 此页介绍设计范围及旧 Android 原型；当前平台按用户指示使用 PC Quest Link。 |
| U01-07 | Dialogue choices and consequences | 背景/范围 | 此页介绍设计范围及旧 Android 原型；当前平台按用户指示使用 PC Quest Link。 |
| U01-08 | Information screens and quizzes | 背景/范围 | 此页介绍设计范围及旧 Android 原型；当前平台按用户指示使用 PC Quest Link。 |
| U01-09 | Accessibility requirements | 背景/范围 | 此页介绍设计范围及旧 Android 原型；当前平台按用户指示使用 PC Quest Link。 |
| U01-10 | Learning information recorded by the game | 背景/范围 | 此页介绍设计范围及旧 Android 原型；当前平台按用户指示使用 PC Quest Link。 |
| U01-11 | This is the proposed UX plan for the Meta Quest 2 MVP. | 背景/范围 | 此页介绍设计范围及旧 Android 原型；当前平台按用户指示使用 PC Quest Link。 |
| U01-12 | The Quest prototype is still in development, so the interface placement and comfort settings will be tested and adjusted during development. | 背景/范围 | 此页介绍设计范围及旧 Android 原型；当前平台按用户指示使用 PC Quest Link。 |
| U01-13 | This flow represents a condensed classroom prototype. | 背景/范围 | 此页介绍设计范围及旧 Android 原型；当前平台按用户指示使用 PC Quest Link。 |
| U01-14 | The complete game is intended to contain more story, dialogue, interactions, and time between assessment moments. | 可暂缓 | 完整游戏扩展；当前为精简课堂原型，家庭/派对/更多间隔不属于当前遗漏。 |
| U01-15 | The classroom environment | 背景/范围 | 此页介绍设计范围及旧 Android 原型；当前平台按用户指示使用 PC Quest Link。 |
| U01-16 | Aaron’s seated perspective | 背景/范围 | 此页介绍设计范围及旧 Android 原型；当前平台按用户指示使用 PC Quest Link。 |
| U01-17 | The order of the classroom distractions | 背景/范围 | 此页介绍设计范围及旧 Android 原型；当前平台按用户指示使用 PC Quest Link。 |
| U01-18 | Aaron’s internal thoughts | 背景/范围 | 此页介绍设计范围及旧 Android 原型；当前平台按用户指示使用 PC Quest Link。 |
| U01-19 | Looking around by physically rotating the phone | 背景/范围 | 此页介绍设计范围及旧 Android 原型；当前平台按用户指示使用 PC Quest Link。 |
| U01-20 | Returning attention to the teacher | 背景/范围 | 此页介绍设计范围及旧 Android 原型；当前平台按用户指示使用 PC Quest Link。 |
| U01-21 | The teacher’s instructions | 背景/范围 | 此页介绍设计范围及旧 Android 原型；当前平台按用户指示使用 PC Quest Link。 |

#### PDF 第 2 页

| 定位 | 原句或列表项 | 判定 | 当前依据与处理 |
| --- | --- | --- | --- |
| U02-01 | The Meta Quest 2 version will adapt the classroom sequence to seated VR. | 已对齐 | ExperienceFlow 全部阶段已接通；Quest Link 双手输入，完整流程报告已有。 |
| U02-02 | Natural head movement | 已对齐 | ExperienceFlow 全部阶段已接通；Quest Link 双手输入，完整流程报告已有。 |
| U02-03 | Meta Quest 2 controller input | 已对齐 | ExperienceFlow 全部阶段已接通；Quest Link 双手输入，完整流程报告已有。 |
| U02-04 | The introductory conversation with Aaron | 已对齐 | ExperienceFlow 全部阶段已接通；Quest Link 双手输入，完整流程报告已有。 |
| U02-05 | Dialogue choices | 已对齐 | ExperienceFlow 全部阶段已接通；Quest Link 双手输入，完整流程报告已有。 |
| U02-06 | Positive and negative consequences | 已对齐 | ExperienceFlow 全部阶段已接通；Quest Link 双手输入，完整流程报告已有。 |
| U02-07 | Information screens | 已对齐 | ExperienceFlow 全部阶段已接通；Quest Link 双手输入，完整流程报告已有。 |
| U02-08 | Conversation replays | 已对齐 | ExperienceFlow 全部阶段已接通；Quest Link 双手输入，完整流程报告已有。 |
| U02-09 | Learning quizzes | 已对齐 | ExperienceFlow 全部阶段已接通；Quest Link 双手输入，完整流程报告已有。 |
| U02-10 | Final reflection | 已对齐 | ExperienceFlow 全部阶段已接通；Quest Link 双手输入，完整流程报告已有。 |
| U02-11 | Assessment tracking | 已对齐 | ExperienceFlow 全部阶段已接通；Quest Link 双手输入，完整流程报告已有。 |
| U02-12 | Start screen | 已对齐 | ExperienceFlow 全部阶段已接通；Quest Link 双手输入，完整流程报告已有。 |
| U02-13 | Comfort and accessibility setup | 已对齐 | ExperienceFlow 全部阶段已接通；Quest Link 双手输入，完整流程报告已有。 |
| U02-14 | Introduction to Aaron | 已对齐 | ExperienceFlow 全部阶段已接通；Quest Link 双手输入，完整流程报告已有。 |
| U02-15 | Initial conversation about the missing assignment | 已对齐 | ExperienceFlow 全部阶段已接通；Quest Link 双手输入，完整流程报告已有。 |
| U02-16 | Transition into Aaron’s classroom experience | 已对齐 | ExperienceFlow 全部阶段已接通；Quest Link 双手输入，完整流程报告已有。 |
| U02-17 | Classroom distraction sequence | 已对齐 | ExperienceFlow 全部阶段已接通；Quest Link 双手输入，完整流程报告已有。 |
| U02-18 | First dialogue choice | 已对齐 | ExperienceFlow 全部阶段已接通；Quest Link 双手输入，完整流程报告已有。 |
| U02-19 | Aaron reacts to the player’s choice | 已对齐 | ExperienceFlow 全部阶段已接通；Quest Link 双手输入，完整流程报告已有。 |
| U02-20 | Information screen explains the consequence | 已对齐 | ExperienceFlow 全部阶段已接通；Quest Link 双手输入，完整流程报告已有。 |
| U02-21 | Conversation replay if the player chose the unsupportive response | 已对齐 | ExperienceFlow 全部阶段已接通；Quest Link 双手输入，完整流程报告已有。 |
| U02-22 | First learning quiz | 已对齐 | ExperienceFlow 全部阶段已接通；Quest Link 双手输入，完整流程报告已有。 |
| U02-23 | Return to the missing-assignment conversation | 已对齐 | ExperienceFlow 全部阶段已接通；Quest Link 双手输入，完整流程报告已有。 |
| U02-24 | Second dialogue choice | 已对齐 | ExperienceFlow 全部阶段已接通；Quest Link 双手输入，完整流程报告已有。 |
| U02-25 | Aaron reacts to the player’s choice | 已对齐 | ExperienceFlow 全部阶段已接通；Quest Link 双手输入，完整流程报告已有。 |
| U02-26 | Information screen explains the consequence | 已对齐 | ExperienceFlow 全部阶段已接通；Quest Link 双手输入，完整流程报告已有。 |
| U02-27 | Conversation replay if the player chose the unsupportive response | 已对齐 | ExperienceFlow 全部阶段已接通；Quest Link 双手输入，完整流程报告已有。 |
| U02-28 | Second learning quiz | 已对齐 | ExperienceFlow 全部阶段已接通；Quest Link 双手输入，完整流程报告已有。 |
| U02-29 | Final reflection | 已对齐 | ExperienceFlow 全部阶段已接通；Quest Link 双手输入，完整流程报告已有。 |
| U02-30 | End screen | 已对齐 | ExperienceFlow 全部阶段已接通；Quest Link 双手输入，完整流程报告已有。 |

#### PDF 第 3 页

| 定位 | 原句或列表项 | 判定 | 当前依据与处理 |
| --- | --- | --- | --- |
| U03-01 | The experience is played while seated. | 已对齐 | QuestUIPointer、UIInteraction、PrototypeSession：双手射线/扳机，选项无超时，交互页冻结故事并允许暂停退出。 |
| U03-02 | The player does not need to walk around. | 已对齐 | QuestUIPointer、UIInteraction、PrototypeSession：双手射线/扳机，选项无超时，交互页冻结故事并允许暂停退出。 |
| U03-03 | The player looks around by moving their head naturally. | 已对齐 | QuestUIPointer、UIInteraction、PrototypeSession：双手射线/扳机，选项无超时，交互页冻结故事并允许暂停退出。 |
| U03-04 | The game never forces the player’s head or camera to turn. | 已对齐 | QuestUIPointer、UIInteraction、PrototypeSession：双手射线/扳机，选项无超时，交互页冻结故事并允许暂停退出。 |
| U03-05 | Meta Quest 2 controllers are the main input method. | 已对齐 | QuestUIPointer、UIInteraction、PrototypeSession：双手射线/扳机，选项无超时，交互页冻结故事并允许暂停退出。 |
| U03-06 | Either controller can be used. | 已对齐 | QuestUIPointer、UIInteraction、PrototypeSession：双手射线/扳机，选项无超时，交互页冻结故事并允许暂停退出。 |
| U03-07 | The player points at an interface element using a controller ray. | 已对齐 | QuestUIPointer、UIInteraction、PrototypeSession：双手射线/扳机，选项无超时，交互页冻结故事并允许暂停退出。 |
| U03-08 | The player presses the index trigger to select. | 已对齐 | QuestUIPointer、UIInteraction、PrototypeSession：双手射线/扳机，选项无超时，交互页冻结故事并允许暂停退出。 |
| U03-09 | The player is not required to react quickly. | 已对齐 | QuestUIPointer、UIInteraction、PrototypeSession：双手射线/扳机，选项无超时，交互页冻结故事并允许暂停退出。 |
| U03-10 | Dialogue and quiz choices are not timed. | 已对齐 | QuestUIPointer、UIInteraction、PrototypeSession：双手射线/扳机，选项无超时，交互页冻结故事并允许暂停退出。 |
| U03-11 | If the game records decision time, the player is not told to hurry. | 已对齐 | QuestUIPointer、UIInteraction、PrototypeSession：双手射线/扳机，选项无超时，交互页冻结故事并允许暂停退出。 |
| U03-12 | The scene pauses while an information screen, dialogue choice, quiz, or menu is open. | 已对齐 | QuestUIPointer、UIInteraction、PrototypeSession：双手射线/扳机，选项无超时，交互页冻结故事并允许暂停退出。 |
| U03-13 | The player can pause or leave the experience at any time. | 已对齐 | QuestUIPointer、UIInteraction、PrototypeSession：双手射线/扳机，选项无超时，交互页冻结故事并允许暂停退出。 |
| U03-14 | The player points at a button, dialogue card, or quiz answer using a controller ray. | 已对齐 | QuestUIPointer、UIInteraction、PrototypeSession：双手射线/扳机，选项无超时，交互页冻结故事并允许暂停退出。 |
| U03-15 | The player presses the index trigger to select. | 已对齐 | QuestUIPointer、UIInteraction、PrototypeSession：双手射线/扳机，选项无超时，交互页冻结故事并允许暂停退出。 |
| U03-16 | A menu | 已对齐 | QuestUIPointer、UIInteraction、PrototypeSession：双手射线/扳机，选项无超时，交互页冻结故事并允许暂停退出。 |
| U03-17 | A dialogue option | 已对齐 | QuestUIPointer、UIInteraction、PrototypeSession：双手射线/扳机，选项无超时，交互页冻结故事并允许暂停退出。 |
| U03-18 | An information screen | 已对齐 | QuestUIPointer、UIInteraction、PrototypeSession：双手射线/扳机，选项无超时，交互页冻结故事并允许暂停退出。 |
| U03-19 | A quiz | 已对齐 | QuestUIPointer、UIInteraction、PrototypeSession：双手射线/扳机，选项无超时，交互页冻结故事并允许暂停退出。 |
| U03-20 | A reflection screen | 已对齐 | QuestUIPointer、UIInteraction、PrototypeSession：双手射线/扳机，选项无超时，交互页冻结故事并允许暂停退出。 |
| U03-21 | B on the right controller | 实现有扩展 | D06：B/Y 当前可返回可关闭的界面，也可暂停/恢复播放；不跳过剧情，说明需一致。 |
| U03-22 | Y on the left controller | 实现有扩展 | D06：B/Y 当前可返回可关闭的界面，也可暂停/恢复播放；不跳过剧情，说明需一致。 |
| U03-23 | Going back is only available when returning will not interrupt an important story event. | 实现有扩展 | D06：B/Y 当前可返回可关闭的界面，也可暂停/恢复播放；不跳过剧情，说明需一致。 |

#### PDF 第 4 页

| 定位 | 原句或列表项 | 判定 | 当前依据与处理 |
| --- | --- | --- | --- |
| U04-01 | The Meta Quest menu button opens the system pause or exit controls. | 待佩戴验收 | V01：已有应用暂停/跟踪丢失暂停，但需实际系统面板焦点丢失和恢复测试。 |
| U04-02 | Continue | 已对齐 | ExperienceMenuController、ExperienceComfort：开始/暂停/设置/回正/重启/退出、悬停边框与练习入口。 |
| U04-03 | Settings | 已对齐 | ExperienceMenuController、ExperienceComfort：开始/暂停/设置/回正/重启/退出、悬停边框与练习入口。 |
| U04-04 | Reset View | 已对齐 | ExperienceMenuController、ExperienceComfort：开始/暂停/设置/回正/重启/退出、悬停边框与练习入口。 |
| U04-05 | Restart Scene | 已对齐 | ExperienceMenuController、ExperienceComfort：开始/暂停/设置/回正/重启/退出、悬停边框与练习入口。 |
| U04-06 | Exit Experience | 已对齐 | ExperienceMenuController、ExperienceComfort：开始/暂停/设置/回正/重启/退出、悬停边框与练习入口。 |
| U04-07 | The thumbsticks are not used for walking or camera movement. | 已对齐 | ExperienceMenuController、ExperienceComfort：开始/暂停/设置/回正/重启/退出、悬停边框与练习入口。 |
| U04-08 | The player remains in a fixed seated position during each scene. | 已对齐 | ExperienceMenuController、ExperienceComfort：开始/暂停/设置/回正/重启/退出、悬停边框与练习入口。 |
| U04-09 | Open Tabs title | 已对齐 | ExperienceMenuController、ExperienceComfort：开始/暂停/设置/回正/重启/退出、悬停边框与练习入口。 |
| U04-10 | Begin Experience | 已对齐 | ExperienceMenuController、ExperienceComfort：开始/暂停/设置/回正/重启/退出、悬停边框与练习入口。 |
| U04-11 | Settings | 已对齐 | ExperienceMenuController、ExperienceComfort：开始/暂停/设置/回正/重启/退出、悬停边框与练习入口。 |
| U04-12 | Exit | 已对齐 | ExperienceMenuController、ExperienceComfort：开始/暂停/设置/回正/重启/退出、悬停边框与练习入口。 |
| U04-13 | When the player points at a button, the button becomes brighter and receives a visible outline. | 已对齐 | ExperienceMenuController、ExperienceComfort：开始/暂停/设置/回正/重启/退出、悬停边框与练习入口。 |
| U04-14 | The player presses the index trigger to activate the button. | 已对齐 | ExperienceMenuController、ExperienceComfort：开始/暂停/设置/回正/重启/退出、悬停边框与练习入口。 |
| U04-15 | Selecting Begin Experience opens the comfort and accessibility setup. | 已对齐 | ExperienceMenuController、ExperienceComfort：开始/暂停/设置/回正/重启/退出、悬停边框与练习入口。 |
| U04-16 | Before the story begins, the player sees a short setup screen. | 已对齐 | ExperienceMenuController、ExperienceComfort：开始/暂停/设置/回正/重启/退出、悬停边框与练习入口。 |
| U04-17 | Subtitle size | 已对齐 | ExperienceMenuController、ExperienceComfort：开始/暂停/设置/回正/重启/退出、悬停边框与练习入口。 |
| U04-18 | Dialogue volume | 已对齐 | ExperienceMenuController、ExperienceComfort：开始/暂停/设置/回正/重启/退出、悬停边框与练习入口。 |
| U04-19 | Sound-effects volume | 已对齐 | ExperienceMenuController、ExperienceComfort：开始/暂停/设置/回正/重启/退出、悬停边框与练习入口。 |
| U04-20 | Reduced visual intensity | 已对齐 | ExperienceMenuController、ExperienceComfort：开始/暂停/设置/回正/重启/退出、悬停边框与练习入口。 |
| U04-21 | Reduced audio intensity | 已对齐 | ExperienceMenuController、ExperienceComfort：开始/暂停/设置/回正/重启/退出、悬停边框与练习入口。 |

#### PDF 第 5 页

| 定位 | 原句或列表项 | 判定 | 当前依据与处理 |
| --- | --- | --- | --- |
| U05-01 | Dominant controller hand | 已对齐 | ExperienceComfort、QuestPreviewViewController、Perspective：设置/练习、教师与学生座位、玩家位置发出的教师对白。 |
| U05-02 | Reset seated position | 已对齐 | ExperienceComfort、QuestPreviewViewController、Perspective：设置/练习、教师与学生座位、玩家位置发出的教师对白。 |
| U05-03 | Subtitles are turned on by default. | 已对齐 | ExperienceComfort、QuestPreviewViewController、Perspective：设置/练习、教师与学生座位、玩家位置发出的教师对白。 |
| U05-04 | Blur | 已对齐 | ExperienceComfort、QuestPreviewViewController、Perspective：设置/练习、教师与学生座位、玩家位置发出的教师对白。 |
| U05-05 | Dimming | 已对齐 | ExperienceComfort、QuestPreviewViewController、Perspective：设置/练习、教师与学生座位、玩家位置发出的教师对白。 |
| U05-06 | Strong contrast | 已对齐 | ExperienceComfort、QuestPreviewViewController、Perspective：设置/练习、教师与学生座位、玩家位置发出的教师对白。 |
| U05-07 | Sudden lighting changes | 已对齐 | ExperienceComfort、QuestPreviewViewController、Perspective：设置/练习、教师与学生座位、玩家位置发出的教师对白。 |
| U05-08 | Overlapping sounds | 已对齐 | ExperienceComfort、QuestPreviewViewController、Perspective：设置/练习、教师与学生座位、玩家位置发出的教师对白。 |
| U05-09 | Sudden volume changes | 已对齐 | ExperienceComfort、QuestPreviewViewController、Perspective：设置/练习、教师与学生座位、玩家位置发出的教师对白。 |
| U05-10 | The maximum volume of attention cues | 已对齐 | ExperienceComfort、QuestPreviewViewController、Perspective：设置/练习、教师与学生座位、玩家位置发出的教师对白。 |
| U05-11 | The setup screen allows the player to test pointing and selecting before beginning the story. | 已对齐 | ExperienceComfort、QuestPreviewViewController、Perspective：设置/练习、教师与学生座位、玩家位置发出的教师对白。 |
| U05-12 | During conversations with Aaron, the player is seated in the teacher’s position. | 已对齐 | ExperienceComfort、QuestPreviewViewController、Perspective：设置/练习、教师与学生座位、玩家位置发出的教师对白。 |
| U05-13 | Aaron is placed in front of the player at a comfortable viewing distance. | 已对齐 | ExperienceComfort、QuestPreviewViewController、Perspective：设置/练习、教师与学生座位、玩家位置发出的教师对白。 |
| U05-14 | The player can look around but cannot move through the room. | 已对齐 | ExperienceComfort、QuestPreviewViewController、Perspective：设置/练习、教师与学生座位、玩家位置发出的教师对白。 |
| U05-15 | The teacher does not need a visible character model in the current prototype. | 已对齐 | ExperienceComfort、QuestPreviewViewController、Perspective：设置/练习、教师与学生座位、玩家位置发出的教师对白。 |
| U05-16 | The player hears the teacher’s dialogue from their own position. | 已对齐 | ExperienceComfort、QuestPreviewViewController、Perspective：设置/练习、教师与学生座位、玩家位置发出的教师对白。 |
| U05-17 | During the classroom experience, the player is seated at Aaron’s desk. | 已对齐 | ExperienceComfort、QuestPreviewViewController、Perspective：设置/练习、教师与学生座位、玩家位置发出的教师对白。 |
| U05-18 | The teacher is at the front of the classroom. | 已对齐 | ExperienceComfort、QuestPreviewViewController、Perspective：设置/练习、教师与学生座位、玩家位置发出的教师对白。 |
| U05-19 | Other students are positioned nearby. | 已对齐 | ExperienceComfort、QuestPreviewViewController、Perspective：设置/练习、教师与学生座位、玩家位置发出的教师对白。 |
| U05-20 | The player cannot stand, walk, or leave the desk. | 已对齐 | ExperienceComfort、QuestPreviewViewController、Perspective：设置/练习、教师与学生座位、玩家位置发出的教师对白。 |

#### PDF 第 6 页

| 定位 | 原句或列表项 | 判定 | 当前依据与处理 |
| --- | --- | --- | --- |
| U06-01 | Use a natural seated eye level. | 已对齐 | Perspective/MemoryTransition：座位追踪与遮盖下换位，Intro Timeline 自动播放；VR 不调用可见移动/强制旋转。 |
| U06-02 | Do not use forced camera rotation. | 已对齐 | Perspective/MemoryTransition：座位追踪与遮盖下换位，Intro Timeline 自动播放；VR 不调用可见移动/强制旋转。 |
| U06-03 | Do not use camera shaking. | 已对齐 | Perspective/MemoryTransition：座位追踪与遮盖下换位，Intro Timeline 自动播放；VR 不调用可见移动/强制旋转。 |
| U06-04 | Do not use artificial walking. | 已对齐 | Perspective/MemoryTransition：座位追踪与遮盖下换位，Intro Timeline 自动播放；VR 不调用可见移动/强制旋转。 |
| U06-05 | Do not move the player toward an object automatically. | 已对齐 | Perspective/MemoryTransition：座位追踪与遮盖下换位，Intro Timeline 自动播放；VR 不调用可见移动/强制旋转。 |
| U06-06 | Avoid sudden fades or scene changes. | 已对齐 | Perspective/MemoryTransition：座位追踪与遮盖下换位，Intro Timeline 自动播放；VR 不调用可见移动/强制旋转。 |
| U06-07 | Keep important content within a comfortable viewing range. | 需改 | F01：聊天约左后 149°、喷嚏约右后 130°；虽然不阻塞推进，观察来源仍需大幅转头。 |
| U06-08 | Do not require the player to turn completely behind themselves. | 需改 | F01：聊天约左后 149°、喷嚏约右后 130°；虽然不阻塞推进，观察来源仍需大幅转头。 |
| U06-09 | Allow the player to reset their forward direction from the pause menu. | 已对齐 | Perspective/MemoryTransition：座位追踪与遮盖下换位，Intro Timeline 自动播放；VR 不调用可见移动/强制旋转。 |
| U06-10 | The experience begins in a quiet classroom or meeting space. | 已对齐 | Perspective/MemoryTransition：座位追踪与遮盖下换位，Intro Timeline 自动播放；VR 不调用可见移动/强制旋转。 |
| U06-11 | Aaron is sitting across from the player. | 已对齐 | Perspective/MemoryTransition：座位追踪与遮盖下换位，Intro Timeline 自动播放；VR 不调用可见移动/强制旋转。 |
| U06-12 | “Aaron hasn’t handed in his assignment. Again.” | 已对齐 | Perspective/MemoryTransition：座位追踪与遮盖下换位，Intro Timeline 自动播放；VR 不调用可见移动/强制旋转。 |
| U06-13 | The text remains visible long enough to read and then fades out. | 已对齐 | Perspective/MemoryTransition：座位追踪与遮盖下换位，Intro Timeline 自动播放；VR 不调用可见移动/强制旋转。 |
| U06-14 | The conversation plays automatically. | 已对齐 | Perspective/MemoryTransition：座位追踪与遮盖下换位，Intro Timeline 自动播放；VR 不调用可见移动/强制旋转。 |
| U06-15 | Subtitles appear near the bottom of the player’s view. | 已对齐 | Perspective/MemoryTransition：座位追踪与遮盖下换位，Intro Timeline 自动播放；VR 不调用可见移动/强制旋转。 |
| U06-16 | Each subtitle includes the speaker’s name. | 已对齐 | Perspective/MemoryTransition：座位追踪与遮盖下换位，Intro Timeline 自动播放；VR 不调用可见移动/强制旋转。 |
| U06-17 | The player does not make a dialogue choice during the introduction. | 已对齐 | Perspective/MemoryTransition：座位追踪与遮盖下换位，Intro Timeline 自动播放；VR 不调用可见移动/强制旋转。 |
| U06-18 | When the teacher says, “Aaron? Are you listening?”, the meeting begins to fade. | 已对齐 | Perspective/MemoryTransition：座位追踪与遮盖下换位，Intro Timeline 自动播放；VR 不调用可见移动/强制旋转。 |
| U06-19 | Classroom audio begins before the classroom is fully visible. | 已对齐 | Perspective/MemoryTransition：座位追踪与遮盖下换位，Intro Timeline 自动播放；VR 不调用可见移动/强制旋转。 |
| U06-20 | The player transitions into Aaron’s seated perspective during the earlier lesson. | 已对齐 | Perspective/MemoryTransition：座位追踪与遮盖下换位，Intro Timeline 自动播放；VR 不调用可见移动/强制旋转。 |
| U06-21 | The transition should feel like entering Aaron’s memory rather than loading a separate level. | 已对齐 | Perspective/MemoryTransition：座位追踪与遮盖下换位，Intro Timeline 自动播放；VR 不调用可见移动/强制旋转。 |

#### PDF 第 7 页

| 定位 | 原句或列表项 | 判定 | 当前依据与处理 |
| --- | --- | --- | --- |
| U07-01 | The player is told to listen to the teacher and follow the assignment instructions. | 已对齐 | TeacherLectureSubtitles 含六类讲课说明；essay TEMP 结语；黑板有 Listen to the teacher，想法有文本和玩家位置音频。 |
| U07-02 | “Listen to the teacher.” | 已对齐 | TeacherLectureSubtitles 含六类讲课说明；essay TEMP 结语；黑板有 Listen to the teacher，想法有文本和玩家位置音频。 |
| U07-03 | The player soon experiences how difficult this becomes when different classroom events compete for Aaron’s attention. | 已对齐 | TeacherLectureSubtitles 含六类讲课说明；essay TEMP 结语；黑板有 Listen to the teacher，想法有文本和玩家位置音频。 |
| U07-04 | The teacher explains the essay assignment. | 已对齐 | TeacherLectureSubtitles 含六类讲课说明；essay TEMP 结语；黑板有 Listen to the teacher，想法有文本和玩家位置音频。 |
| U07-05 | Required materials | 已对齐 | TeacherLectureSubtitles 含六类讲课说明；essay TEMP 结语；黑板有 Listen to the teacher，想法有文本和玩家位置音频。 |
| U07-06 | Information to write at the top of the page | 已对齐 | TeacherLectureSubtitles 含六类讲课说明；essay TEMP 结语；黑板有 Listen to the teacher，想法有文本和玩家位置音频。 |
| U07-07 | Essay length | 已对齐 | TeacherLectureSubtitles 含六类讲课说明；essay TEMP 结语；黑板有 Listen to the teacher，想法有文本和玩家位置音频。 |
| U07-08 | Number of paragraphs | 已对齐 | TeacherLectureSubtitles 含六类讲课说明；essay TEMP 结语；黑板有 Listen to the teacher，想法有文本和玩家位置音频。 |
| U07-09 | Use of sources | 已对齐 | TeacherLectureSubtitles 含六类讲课说明；essay TEMP 结语；黑板有 Listen to the teacher，想法有文本和玩家位置音频。 |
| U07-10 | How students should use their time | 已对齐 | TeacherLectureSubtitles 含六类讲课说明；essay TEMP 结语；黑板有 Listen to the teacher，想法有文本和玩家位置音频。 |
| U07-11 | The final teacher script must match the later quiz questions. | 待内容联审 | 讲课六类内容及 essay 结语已存在；与测验联审包括 F04，最终内容仍需 D03。 |
| U07-12 | The current mobile prototype refers to a test at the end of the instructions. | 已对齐 | TeacherLectureSubtitles 含六类讲课说明；essay TEMP 结语；黑板有 Listen to the teacher，想法有文本和玩家位置音频。 |
| U07-13 | This should be changed so the teacher clearly tells the class to begin the essay. | 已对齐 | TeacherLectureSubtitles 含六类讲课说明；essay TEMP 结语；黑板有 Listen to the teacher，想法有文本和玩家位置音频。 |
| U07-14 | Aaron’s thoughts use both an internal voice and on-screen text. | 已对齐 | TeacherLectureSubtitles 含六类讲课说明；essay TEMP 结语；黑板有 Listen to the teacher，想法有文本和玩家位置音频。 |
| U07-15 | The internal voice plays from the player’s position. | 已对齐 | TeacherLectureSubtitles 含六类讲课说明；essay TEMP 结语；黑板有 Listen to the teacher，想法有文本和玩家位置音频。 |
| U07-16 | It does not sound like it is coming from an object or another character in the room. | 已对齐 | TeacherLectureSubtitles 含六类讲课说明；essay TEMP 结语；黑板有 Listen to the teacher，想法有文本和玩家位置音频。 |

#### PDF 第 8 页

| 定位 | 原句或列表项 | 判定 | 当前依据与处理 |
| --- | --- | --- | --- |
| U08-01 | Thought text appears near the lower centre of the player’s view. | 已对齐 | InnerThoughtPresentation、VRClassroomUI、LectureSubtitlePresenter：约 12°/1.64m、缓慢跟随、独立标签样式、无字幕历史。 |
| U08-02 | Appears approximately 10 to 15 degrees below the natural eye line | 已对齐 | InnerThoughtPresentation、VRClassroomUI、LectureSubtitlePresenter：约 12°/1.64m、缓慢跟随、独立标签样式、无字幕历史。 |
| U08-03 | Follows the player’s view slowly | 已对齐 | InnerThoughtPresentation、VRClassroomUI、LectureSubtitlePresenter：约 12°/1.64m、缓慢跟随、独立标签样式、无字幕历史。 |
| U08-04 | Remains readable without feeling attached directly to the player’s face | 已对齐 | InnerThoughtPresentation、VRClassroomUI、LectureSubtitlePresenter：约 12°/1.64m、缓慢跟随、独立标签样式、无字幕历史。 |
| U08-05 | Contains no more than two short sentences at once | 当前内容符合 | 当前分段显示一条短句；F08 建议为后续文本添加句数/长度校验。 |
| U08-06 | Disappears when the thought ends or the next thought begins | 已对齐 | InnerThoughtPresentation、VRClassroomUI、LectureSubtitlePresenter：约 12°/1.64m、缓慢跟随、独立标签样式、无字幕历史。 |
| U08-07 | Uses a different style from spoken-dialogue subtitles | 已对齐 | InnerThoughtPresentation、VRClassroomUI、LectureSubtitlePresenter：约 12°/1.64m、缓慢跟随、独立标签样式、无字幕历史。 |
| U08-08 | “Aaron’s thoughts” | 已对齐 | InnerThoughtPresentation、VRClassroomUI、LectureSubtitlePresenter：约 12°/1.64m、缓慢跟随、独立标签样式、无字幕历史。 |
| U08-09 | The thought interface should not block the teacher, other characters, or important objects. | 部分符合 | F08：已有固定下方阅读区与默认教师脸测试，没有覆盖全部重要物体的避让。 |
| U08-10 | Spoken-dialogue subtitles remain available and readable during distractions. | 部分符合 | 当前片段独立显示、无历史且不受分心效果破坏；F03 的 8 个极短碎片仍影响可读性。 |
| U08-11 | Teacher subtitles do not blur, disappear, or become distorted. | 已对齐 | InnerThoughtPresentation、VRClassroomUI、LectureSubtitlePresenter：约 12°/1.64m、缓慢跟随、独立标签样式、无字幕历史。 |
| U08-12 | Removing accessible information should not be used to simulate ADHD. | 已对齐 | InnerThoughtPresentation、VRClassroomUI、LectureSubtitlePresenter：约 12°/1.64m、缓慢跟随、独立标签样式、无字幕历史。 |
| U08-13 | Only the teacher’s current sentence is shown. | 部分符合 | 当前片段独立显示、无历史且不受分心效果破坏；F03 的 8 个极短碎片仍影响可读性。 |
| U08-14 | Previous sentences do not remain on screen. | 已对齐 | InnerThoughtPresentation、VRClassroomUI、LectureSubtitlePresenter：约 12°/1.64m、缓慢跟随、独立标签样式、无字幕历史。 |
| U08-15 | The player cannot open a complete transcript during the classroom sequence. | 已对齐 | InnerThoughtPresentation、VRClassroomUI、LectureSubtitlePresenter：约 12°/1.64m、缓慢跟随、独立标签样式、无字幕历史。 |
| U08-16 | Subtitles for Aaron’s thoughts and nearby conversations may temporarily compete for the player’s attention. | 已对齐 | InnerThoughtPresentation、VRClassroomUI、LectureSubtitlePresenter：约 12°/1.64m、缓慢跟随、独立标签样式、无字幕历史。 |
| U08-17 | Subtitle placement must be tested to prevent visual overload. | 待佩戴验收 | V02：既有自动布局检查通过；尚未测量真人阅读时间或所有头部姿态，不能强制等待读秒。 |
| U08-18 | Subtitles are turned on by default and include the speaker’s name. | 已对齐 | InnerThoughtPresentation、VRClassroomUI、LectureSubtitlePresenter：约 12°/1.64m、缓慢跟随、独立标签样式、无字幕历史。 |
| U08-19 | The game uses spatial audio, movement, lighting, and visual changes to guide the player’s attention. | 已对齐 | InnerThoughtPresentation、VRClassroomUI、LectureSubtitlePresenter：约 12°/1.64m、缓慢跟随、独立标签样式、无字幕历史。 |

#### PDF 第 9 页

| 定位 | 原句或列表项 | 判定 | 当前依据与处理 |
| --- | --- | --- | --- |
| U09-01 | The game never moves the player’s camera. | 已对齐 | AttentionCueController/Profile：0/2/4.5 秒升级，注视减弱，单强提示，不推动相机，超时继续。 |
| U09-02 | A phone vibration | 已对齐 | AttentionCueController/Profile：0/2/4.5 秒升级，注视减弱，单强提示，不推动相机，超时继续。 |
| U09-03 | A student speaking | 已对齐 | AttentionCueController/Profile：0/2/4.5 秒升级，注视减弱，单强提示，不推动相机，超时继续。 |
| U09-04 | A pen scratching | 已对齐 | AttentionCueController/Profile：0/2/4.5 秒升级，注视减弱，单强提示，不推动相机，超时继续。 |
| U09-05 | A clock ticking | 已对齐 | AttentionCueController/Profile：0/2/4.5 秒升级，注视减弱，单强提示，不推动相机，超时继续。 |
| U09-06 | Music outside | 已对齐 | AttentionCueController/Profile：0/2/4.5 秒升级，注视减弱，单强提示，不推动相机，超时继续。 |
| U09-07 | Small object movement | 已对齐 | AttentionCueController/Profile：0/2/4.5 秒升级，注视减弱，单强提示，不推动相机，超时继续。 |
| U09-08 | A screen lighting up | 已对齐 | AttentionCueController/Profile：0/2/4.5 秒升级，注视减弱，单强提示，不推动相机，超时继续。 |
| U09-09 | A slight brightness change | 已对齐 | AttentionCueController/Profile：0/2/4.5 秒升级，注视减弱，单强提示，不推动相机，超时继续。 |
| U09-10 | Character movement | 已对齐 | AttentionCueController/Profile：0/2/4.5 秒升级，注视减弱，单强提示，不推动相机，超时继续。 |
| U09-11 | A gentle contrast change | 已对齐 | AttentionCueController/Profile：0/2/4.5 秒升级，注视减弱，单强提示，不推动相机，超时继续。 |
| U09-12 | If the player still does not look, slightly increase the sound and visual cue. | 已对齐 | AttentionCueController/Profile：0/2/4.5 秒升级，注视减弱，单强提示，不推动相机，超时继续。 |
| U09-13 | Moves the camera | 已对齐 | AttentionCueController/Profile：0/2/4.5 秒升级，注视减弱，单强提示，不推动相机，超时继续。 |
| U09-14 | Flashes | 已对齐 | AttentionCueController/Profile：0/2/4.5 秒升级，注视减弱，单强提示，不推动相机，超时继续。 |
| U09-15 | Becomes painfully loud | 实现有限制/待试听 | AttentionCues 和 ComfortAudioOutput 限制/平滑增益且保留老师；是否主观舒适必须用实际耳机确认，见 V03。 |
| U09-16 | Completely removes the teacher’s voice | 已对齐 | AttentionCueController/Profile：0/2/4.5 秒升级，注视减弱，单强提示，不推动相机，超时继续。 |
| U09-17 | Prevents the player from continuing | 已对齐 | AttentionCueController/Profile：0/2/4.5 秒升级，注视减弱，单强提示，不推动相机，超时继续。 |
| U09-18 | When the player looks toward the source, the cue becomes quieter or less visually noticeable. | 已对齐 | AttentionCueController/Profile：0/2/4.5 秒升级，注视减弱，单强提示，不推动相机，超时继续。 |
| U09-19 | Only one strong attention cue should happen at a time. | 已对齐 | AttentionCueController/Profile：0/2/4.5 秒升级，注视减弱，单强提示，不推动相机，超时继续。 |
| U09-20 | After a distraction, the game helps the player return their attention to the teacher. | 已对齐 | AttentionCueController/Profile：0/2/4.5 秒升级，注视减弱，单强提示，不推动相机，超时继续。 |

#### PDF 第 10 页

| 定位 | 原句或列表项 | 判定 | 当前依据与处理 |
| --- | --- | --- | --- |
| U10-01 | Continue speaking | 已对齐 | 返回老师的空间声、微亮与延迟提示已有；笔/书包有目标和想法，不强制转头。 |
| U10-02 | Say Aaron’s name | 已对齐 | 返回老师的空间声、微亮与延迟提示已有；笔/书包有目标和想法，不强制转头。 |
| U10-03 | Move naturally | 已对齐 | 返回老师的空间声、微亮与延迟提示已有；笔/书包有目标和想法，不强制转头。 |
| U10-04 | Become slightly brighter or clearer | 已对齐 | 返回老师的空间声、微亮与延迟提示已有；笔/书包有目标和想法，不强制转头。 |
| U10-05 | Use spatial audio from the front of the room | 已对齐 | 返回老师的空间声、微亮与延迟提示已有；笔/书包有目标和想法，不强制转头。 |
| U10-06 | “Return to teacher.” | 已对齐 | 返回老师的空间声、微亮与延迟提示已有；笔/书包有目标和想法，不强制转头。 |
| U10-07 | The player looks toward the teacher naturally. | 已对齐 | 返回老师的空间声、微亮与延迟提示已有；笔/书包有目标和想法，不强制转头。 |
| U10-08 | The game does not automatically rotate the camera. | 已对齐 | 返回老师的空间声、微亮与延迟提示已有；笔/书包有目标和想法，不强制转头。 |
| U10-09 | The player hears nearby students discussing a Friday game. | 已对齐 | 返回老师的空间声、微亮与延迟提示已有；笔/书包有目标和想法，不强制转头。 |
| U10-10 | The conversation comes from one side of the classroom. | 部分符合 | 声源为 3D，但在左后 149°；位置见 F01。 |
| U10-11 | “I should maybe sign up for that.” | 已对齐 | 返回老师的空间声、微亮与延迟提示已有；笔/书包有目标和想法，不强制转头。 |
| U10-12 | When the player looks toward the students, the conversation becomes clearer. | 需改 | F07：没有独立的注视后谈话清晰状态；当前先播完谈话再进入想法。 |
| U10-13 | After the thought finishes, it becomes quieter. | 简化实现 | 谈话在想法开始前已经播完，所以之后确实安静；F07 待调整的是看过去听清及自然收尾节奏。 |
| U10-14 | Aaron’s pen stops working. | 已对齐 | 返回老师的空间声、微亮与延迟提示已有；笔/书包有目标和想法，不强制转头。 |
| U10-15 | The player hears the pen scratch against the page. | 缺少接线 | F05：Backpack 事件的 sound 为 null；可先补临时刮纸声。 |
| U10-16 | The pen, pencil case, or backpack receives a small visual highlight. | 已对齐 | 返回老师的空间声、微亮与延迟提示已有；笔/书包有目标和想法，不强制转头。 |
| U10-17 | “My pen is out of ink.” | 已对齐 | 返回老师的空间声、微亮与延迟提示已有；笔/书包有目标和想法，不强制转头。 |
| U10-18 | “Maybe I should look for a different one inside my bag.” | 已对齐 | 返回老师的空间声、微亮与延迟提示已有；笔/书包有目标和想法，不强制转头。 |

#### PDF 第 11 页

| 定位 | 原句或列表项 | 判定 | 当前依据与处理 |
| --- | --- | --- | --- |
| U11-01 | The player does not need to physically search through the backpack in the current MVP. | 已对齐 | 手机/返回老师/问答的事件和内心文本已接入；不要求翻包，不显示长短信。 |
| U11-02 | Aaron’s phone vibrates once. | 需改 | F06：保存的 PhoneVibration.loop 为 true，手机动作跟随播放持续。 |
| U11-03 | The sound and vibration come from the desk. | 已对齐 | 手机/返回老师/问答的事件和内心文本已接入；不要求翻包，不显示长短信。 |
| U11-04 | The phone screen lights up briefly. | 需改 | F06：屏幕由注意力级别和声音控制，没有单独短时点亮限制。 |
| U11-05 | “Oh shoot, I should respond to my mom.” | 已对齐 | 手机/返回老师/问答的事件和内心文本已接入；不要求翻包，不显示长短信。 |
| U11-06 | “I forgot about it this morning.” | 已对齐 | 手机/返回老师/问答的事件和内心文本已接入；不要求翻包，不显示长短信。 |
| U11-07 | The phone does not display a long message. | 已对齐 | 手机/返回老师/问答的事件和内心文本已接入；不要求翻包，不显示长短信。 |
| U11-08 | The teacher’s voice becomes clearer again. | 已对齐 | 手机/返回老师/问答的事件和内心文本已接入；不要求翻包，不显示长短信。 |
| U11-09 | Aaron realizes that he has missed part of the instructions. | 已对齐 | 手机/返回老师/问答的事件和内心文本已接入；不要求翻包，不显示长短信。 |
| U11-10 | “I got distracted and need to pay attention, but I feel lost.” | 已对齐 | 手机/返回老师/问答的事件和内心文本已接入；不要求翻包，不显示长短信。 |
| U11-11 | The teacher asks whether anyone has questions. | 已对齐 | 手机/返回老师/问答的事件和内心文本已接入；不要求翻包，不显示长短信。 |
| U11-12 | “No. Everything’s clear.” | 已对齐 | 手机/返回老师/问答的事件和内心文本已接入；不要求翻包，不显示长短信。 |
| U11-13 | “How is everything clear to them?” | 已对齐 | 手机/返回老师/问答的事件和内心文本已接入；不要求翻包，不显示长短信。 |
| U11-14 | “I don’t understand what’s going on.” | 已对齐 | 手机/返回老师/问答的事件和内心文本已接入；不要求翻包，不显示长短信。 |

#### PDF 第 12 页

| 定位 | 原句或列表项 | 判定 | 当前依据与处理 |
| --- | --- | --- | --- |
| U12-01 | A nearby student sneezes. | 部分符合 | 已有喷嚏声与想法，但目标在右后约 130°，见 F01。 |
| U12-02 | “Oh, it must be the weather.” | 已对齐 | 喷嚏/返回老师/时钟/车乐已接入；时钟渐强；车体与其子音源一起移动，字幕不被破坏。 |
| U12-03 | “I think I should get my flu shot soon.” | 已对齐 | 喷嚏/返回老师/时钟/车乐已接入；时钟渐强；车体与其子音源一起移动，字幕不被破坏。 |
| U12-04 | Aaron tries to listen again. | 已对齐 | 喷嚏/返回老师/时钟/车乐已接入；时钟渐强；车体与其子音源一起移动，字幕不被破坏。 |
| U12-05 | “I need to get back on track, but I’m feeling very lost.” | 已对齐 | 喷嚏/返回老师/时钟/车乐已接入；时钟渐强；车体与其子音源一起移动，字幕不被破坏。 |
| U12-06 | The teacher’s instructions may sound less clear because Aaron has already missed important information. | 已对齐 | 喷嚏/返回老师/时钟/车乐已接入；时钟渐强；车体与其子音源一起移动，字幕不被破坏。 |
| U12-07 | The effect should not make the dialogue painful or impossible to hear. | 实现有限制/待试听 | AttentionCues 和 ComfortAudioOutput 限制/平滑增益且保留老师；是否主观舒适必须用实际耳机确认，见 V03。 |
| U12-08 | The ticking clock slowly becomes more noticeable. | 已对齐 | 喷嚏/返回老师/时钟/车乐已接入；时钟渐强；车体与其子音源一起移动，字幕不被破坏。 |
| U12-09 | The sound comes from the clock’s location. | 已对齐 | 喷嚏/返回老师/时钟/车乐已接入；时钟渐强；车体与其子音源一起移动，字幕不被破坏。 |
| U12-10 | A small visual or lighting change helps the player locate it. | 已对齐 | 喷嚏/返回老师/时钟/车乐已接入；时钟渐强；车体与其子音源一起移动，字幕不被破坏。 |
| U12-11 | “The clock seems to be going really slowly.” | 已对齐 | 喷嚏/返回老师/时钟/车乐已接入；时钟渐强；车体与其子音源一起移动，字幕不被破坏。 |
| U12-12 | “This class feels like it’s taking forever.” | 已对齐 | 喷嚏/返回老师/时钟/车乐已接入；时钟渐强；车体与其子音源一起移动，字幕不被破坏。 |
| U12-13 | The effect represents Aaron’s changing perception of time. | 已对齐 | 喷嚏/返回老师/时钟/车乐已接入；时钟渐强；车体与其子音源一起移动，字幕不被破坏。 |
| U12-14 | A car passes outside while playing music. | 已对齐 | 喷嚏/返回老师/时钟/车乐已接入；时钟渐强；车体与其子音源一起移动，字幕不被破坏。 |
| U12-15 | The music moves from one side of the environment to the other. | 已对齐 | 喷嚏/返回老师/时钟/车乐已接入；时钟渐强；车体与其子音源一起移动，字幕不被破坏。 |
| U12-16 | Aaron recognizes the song and briefly follows it in his head. | 已对齐 | 喷嚏/返回老师/时钟/车乐已接入；时钟渐强；车体与其子音源一起移动，字幕不被破坏。 |

#### PDF 第 13 页

| 定位 | 原句或列表项 | 判定 | 当前依据与处理 |
| --- | --- | --- | --- |
| U13-01 | “The music is so loud, but I really like this song.” | 已对齐 | essay 结语、清理干扰、第一轮问询和选项已接入；对应具体不足另列 F01/F09/D01。 |
| U13-02 | The music must be original or copyright-safe. | 待确认来源 | D05：现有车声/音乐功能接入，但未发现使用权确认记录；不据此推断侵权。 |
| U13-03 | All strong distraction cues stop. | 已对齐 | essay 结语、清理干扰、第一轮问询和选项已接入；对应具体不足另列 F01/F09/D01。 |
| U13-04 | The teacher becomes the main source of audio again. | 已对齐 | essay 结语、清理干扰、第一轮问询和选项已接入；对应具体不足另列 F01/F09/D01。 |
| U13-05 | “I hope the instructions are clear. You can begin working on your essay now.” | 已对齐 | essay 结语、清理干扰、第一轮问询和选项已接入；对应具体不足另列 F01/F09/D01。 |
| U13-06 | Aaron looks at his page but does not know what to do first. | 部分符合 | F09：结课后很快转入教师问询，尚缺清楚的纸面停顿；不能强制移动头显视线。 |
| U13-07 | The teacher approaches Aaron’s desk and speaks quietly. | 占位不足 | F09：已有教师机位及不面向全班的对话设定，但靠近/低声的可感知线索不足；正式表现需录音和动画。 |
| U13-08 | Other students remain in the classroom but are not focused on the conversation. | 已对齐 | essay 结语、清理干扰、第一轮问询和选项已接入；对应具体不足另列 F01/F09/D01。 |
| U13-09 | The teacher does not announce Aaron’s difficulty to the entire class. | 已对齐 | essay 结语、清理干扰、第一轮问询和选项已接入；对应具体不足另列 F01/F09/D01。 |
| U13-10 | “Aaron, are you following along?” | 已对齐 | essay 结语、清理干扰、第一轮问询和选项已接入；对应具体不足另列 F01/F09/D01。 |
| U13-11 | “I think so.” | 已对齐 | essay 结语、清理干扰、第一轮问询和选项已接入；对应具体不足另列 F01/F09/D01。 |
| U13-12 | The scene pauses and two dialogue options appear. | 已对齐 | essay 结语、清理干扰、第一轮问询和选项已接入；对应具体不足另列 F01/F09/D01。 |
| U13-13 | Two dialogue cards appear side by side. | 按文档待改 | D01 已明确采用左右并排，并满足不挡脸、大字和短卡片要求。 |

#### PDF 第 14 页

| 定位 | 原句或列表项 | 判定 | 当前依据与处理 |
| --- | --- | --- | --- |
| U14-01 | Approximately 1.5 metres in front of the player | 已对齐 | ClassroomConversationController、UIButtonOutline：1.5m、短卡片、大字、选择后隐藏射线，首次和重试时间独立。 |
| U14-02 | Slightly below the player’s natural eye level | 已对齐 | ClassroomConversationController、UIButtonOutline：1.5m、短卡片、大字、选择后隐藏射线，首次和重试时间独立。 |
| U14-03 | Below or beside Aaron so that his face remains visible | 需改/待构图验证 | F02：面板默认投影包含 Aaron 头部中心；选择页需为脸留出可见区。 |
| U14-04 | Each card is large enough to display approximately two or three lines of text. | 已对齐 | ClassroomConversationController、UIButtonOutline：1.5m、短卡片、大字、选择后隐藏射线，首次和重试时间独立。 |
| U14-05 | If the dialogue does not fit, shorten the wording instead of making the text or cards smaller. | 已对齐 | ClassroomConversationController、UIButtonOutline：1.5m、短卡片、大字、选择后隐藏射线，首次和重试时间独立。 |
| U14-06 | Remain visible until the player chooses | 已对齐 | ClassroomConversationController、UIButtonOutline：1.5m、短卡片、大字、选择后隐藏射线，首次和重试时间独立。 |
| U14-07 | Become brighter when pointed at | 已对齐 | ClassroomConversationController、UIButtonOutline：1.5m、短卡片、大字、选择后隐藏射线，首次和重试时间独立。 |
| U14-08 | Receive a visible outline when pointed at | 已对齐 | ClassroomConversationController、UIButtonOutline：1.5m、短卡片、大字、选择后隐藏射线，首次和重试时间独立。 |
| U14-09 | Use large, readable text | 已对齐 | ClassroomConversationController、UIButtonOutline：1.5m、短卡片、大字、选择后隐藏射线，首次和重试时间独立。 |
| U14-10 | Require one index-trigger press to select | 已对齐 | ClassroomConversationController、UIButtonOutline：1.5m、短卡片、大字、选择后隐藏射线，首次和重试时间独立。 |
| U14-11 | The cards are not labelled supportive or unsupportive. | 已对齐 | ClassroomConversationController、UIButtonOutline：1.5m、短卡片、大字、选择后隐藏射线，首次和重试时间独立。 |
| U14-12 | The option selected | 已对齐 | ClassroomConversationController、UIButtonOutline：1.5m、短卡片、大字、选择后隐藏射线，首次和重试时间独立。 |
| U14-13 | Whether it was the first attempt or a replay | 已对齐 | ClassroomConversationController、UIButtonOutline：1.5m、短卡片、大字、选择后隐藏射线，首次和重试时间独立。 |
| U14-14 | How long the player took to choose | 已对齐 | ClassroomConversationController、UIButtonOutline：1.5m、短卡片、大字、选择后隐藏射线，首次和重试时间独立。 |
| U14-15 | The controller ray and dialogue cards disappear after the selection. | 已对齐 | ClassroomConversationController、UIButtonOutline：1.5m、短卡片、大字、选择后隐藏射线，首次和重试时间独立。 |
| U14-16 | Aaron then reacts to the selected response. | 占位已覆盖 | AaronConversationPose 与对白资源有基本后果和动作；正式情绪/声音/口型待资产，F09 先补语境。 |
| U14-17 | “Aaron, you need to pay attention. Everyone else seems to understand.” | 已对齐 | ClassroomConversationController、UIButtonOutline：1.5m、短卡片、大字、选择后隐藏射线，首次和重试时间独立。 |
| U14-18 | Aaron becomes embarrassed. | 占位已覆盖 | AaronConversationPose 与对白资源有基本后果和动作；正式情绪/声音/口型待资产，F09 先补语境。 |
| U14-19 | Aaron looks down or away. | 占位已覆盖 | AaronConversationPose 与对白资源有基本后果和动作；正式情绪/声音/口型待资产，F09 先补语境。 |
| U14-20 | Aaron says that he understands even though he is still confused. | 已对齐 | ClassroomConversationController、UIButtonOutline：1.5m、短卡片、大字、选择后隐藏射线，首次和重试时间独立。 |

#### PDF 第 15 页

| 定位 | 原句或列表项 | 判定 | 当前依据与处理 |
| --- | --- | --- | --- |
| U15-01 | The player sees that Aaron is less willing to ask for help. | 已对齐 | ConversationOne：负面解释后显式重试，保留首次选择；支持性回应允许直接进入测验。 |
| U15-02 | The scene pauses. | 已对齐 | ConversationOne：负面解释后显式重试，保留首次选择；支持性回应允许直接进入测验。 |
| U15-03 | An information screen appears. | 已对齐 | ConversationOne：负面解释后显式重试，保留首次选择；支持性回应允许直接进入测验。 |
| U15-04 | Even though the teacher speaks quietly, comparing Aaron with other students makes him feel exposed and criticized. | 占位不足 | F09：已有教师机位及不面向全班的对话设定，但靠近/低声的可感知线索不足；正式表现需录音和动画。 |
| U15-05 | The screen explains that Aaron was trying to follow the lesson, but competing information made it difficult to hold the instructions in mind. | 已对齐 | ConversationOne：负面解释后显式重试，保留首次选择；支持性回应允许直接进入测验。 |
| U15-06 | Telling him to pay attention treats the behaviour as a choice. | 已对齐 | ConversationOne：负面解释后显式重试，保留首次选择；支持性回应允许直接进入测验。 |
| U15-07 | Comparing him with other students can increase shame and make him less likely to ask for help. | 已对齐 | ConversationOne：负面解释后显式重试，保留首次选择；支持性回应允许直接进入测验。 |
| U15-08 | Difficulties shown: Executive dysfunction and rejection sensitivity. | 已对齐（简化显示） | 解释页一个主标签，其他概念由正文、题库、结束回顾表达，符合 UX 第 16 页。 |
| U15-09 | The player selects Continue. | 已对齐 | ConversationOne：负面解释后显式重试，保留首次选择；支持性回应允许直接进入测验。 |
| U15-10 | “Try the conversation again and see how a different response affects Aaron.” | 已对齐 | ConversationOne：负面解释后显式重试，保留首次选择；支持性回应允许直接进入测验。 |
| U15-11 | The scene returns to the moment before the dialogue choice. | 已对齐 | ConversationOne：负面解释后显式重试，保留首次选择；支持性回应允许直接进入测验。 |
| U15-12 | The player selects the supportive response and sees the different consequence. | 已对齐 | ConversationOne：负面解释后显式重试，保留首次选择；支持性回应允许直接进入测验。 |
| U15-13 | The original choice remains recorded for the assessment. | 已对齐 | ConversationOne：负面解释后显式重试，保留首次选择；支持性回应允许直接进入测验。 |
| U15-14 | “It looks like you may have lost track of where we are. Would it help if I repeated the current step?” | 已对齐 | ConversationOne：负面解释后显式重试，保留首次选择；支持性回应允许直接进入测验。 |
| U15-15 | Aaron admits that he missed the current step. | 已对齐 | ConversationOne：负面解释后显式重试，保留首次选择；支持性回应允许直接进入测验。 |

#### PDF 第 16 页

| 定位 | 原句或列表项 | 判定 | 当前依据与处理 |
| --- | --- | --- | --- |
| U16-01 | The teacher repeats one manageable step. | 已对齐 | ConversationOne 与解释页：单页 48–51 词、短标题、一个主标签、Continue 和轻暗化；支持性后进入 QuizOne。 |
| U16-02 | Aaron returns to his page. | 占位已覆盖 | AaronConversationPose 与对白资源有基本后果和动作；正式情绪/声音/口型待资产，F09 先补语境。 |
| U16-03 | An information screen explains why the response helped. | 已对齐 | ConversationOne 与解释页：单页 48–51 词、短标题、一个主标签、Continue 和轻暗化；支持性后进入 QuizOne。 |
| U16-04 | The first quiz begins. | 已对齐 | ConversationOne 与解释页：单页 48–51 词、短标题、一个主标签、Continue 和轻暗化；支持性后进入 QuizOne。 |
| U16-05 | If the player chooses the supportive response first, they do not need to replay the conversation. | 已对齐 | ConversationOne 与解释页：单页 48–51 词、短标题、一个主标签、Continue 和轻暗化；支持性后进入 QuizOne。 |
| U16-06 | The screen explains that the supportive response does not assume Aaron was ignoring the lesson. | 已对齐 | ConversationOne 与解释页：单页 48–51 词、短标题、一个主标签、Continue 和轻暗化；支持性后进入 QuizOne。 |
| U16-07 | It identifies the immediate problem and gives him one clear point of re-entry. | 已对齐 | ConversationOne 与解释页：单页 48–51 词、短标题、一个主标签、Continue 和轻暗化；支持性后进入 QuizOne。 |
| U16-08 | This reduces embarrassment and supports the executive skills needed to continue. | 已对齐 | ConversationOne 与解释页：单页 48–51 词、短标题、一个主标签、Continue 和轻暗化；支持性后进入 QuizOne。 |
| U16-09 | Difficulties shown: Executive dysfunction and rejection sensitivity. | 已对齐（简化显示） | 解释页一个主标签，其他概念由正文、题库、结束回顾表达，符合 UX 第 16 页。 |
| U16-10 | The player selects Continue. | 已对齐 | ConversationOne 与解释页：单页 48–51 词、短标题、一个主标签、Continue 和轻暗化；支持性后进入 QuizOne。 |
| U16-11 | One short heading | 已对齐 | ConversationOne 与解释页：单页 48–51 词、短标题、一个主标签、Continue 和轻暗化；支持性后进入 QuizOne。 |
| U16-12 | 40 to 60 words of explanation | 已对齐 | ConversationOne 与解释页：单页 48–51 词、短标题、一个主标签、Continue 和轻暗化；支持性后进入 QuizOne。 |
| U16-13 | One ADHD-related difficulty label | 已对齐 | ConversationOne 与解释页：单页 48–51 词、短标题、一个主标签、Continue 和轻暗化；支持性后进入 QuizOne。 |
| U16-14 | One Continue button | 已对齐 | ConversationOne 与解释页：单页 48–51 词、短标题、一个主标签、Continue 和轻暗化；支持性后进入 QuizOne。 |
| U16-15 | If more explanation is required, divide it into a maximum of two screens. | 已对齐 | ConversationOne 与解释页：单页 48–51 词、短标题、一个主标签、Continue 和轻暗化；支持性后进入 QuizOne。 |
| U16-16 | Each screen should take approximately 20 to 30 seconds to read. | 待佩戴验收 | V02：既有自动布局检查通过；尚未测量真人阅读时间或所有头部姿态，不能强制等待读秒。 |
| U16-17 | The current scene remains visible but slightly dimmed behind the information screen. | 已对齐 | ConversationOne 与解释页：单页 48–51 词、短标题、一个主标签、Continue 和轻暗化；支持性后进入 QuizOne。 |
| U16-18 | The screen should not contain a large wall of text. | 已对齐 | ConversationOne 与解释页：单页 48–51 词、短标题、一个主标签、Continue 和轻暗化；支持性后进入 QuizOne。 |
| U16-19 | The first quiz appears after the player sees the supportive consequence. | 已对齐 | ConversationOne 与解释页：单页 48–51 词、短标题、一个主标签、Continue 和轻暗化；支持性后进入 QuizOne。 |

#### PDF 第 17 页

| 定位 | 原句或列表项 | 判定 | 当前依据与处理 |
| --- | --- | --- | --- |
| U17-01 | Show one question at a time. | 已对齐 | LearningQuizController/QuizOne：单题 4 项、反馈、不计时、答错重试、正确才能继续，首次答案/尝试均保留。 |
| U17-02 | Use two to four answer options. | 已对齐 | LearningQuizController/QuizOne：单题 4 项、反馈、不计时、答错重试、正确才能继续，首次答案/尝试均保留。 |
| U17-03 | Use the same controller ray and trigger selection as the dialogue cards. | 已对齐 | LearningQuizController/QuizOne：单题 4 项、反馈、不计时、答错重试、正确才能继续，首次答案/尝试均保留。 |
| U17-04 | Do not use a countdown timer. | 已对齐 | LearningQuizController/QuizOne：单题 4 项、反馈、不计时、答错重试、正确才能继续，首次答案/尝试均保留。 |
| U17-05 | Allow the player to reread the question. | 已对齐 | LearningQuizController/QuizOne：单题 4 项、反馈、不计时、答错重试、正确才能继续，首次答案/尝试均保留。 |
| U17-06 | Give feedback after every answer. | 已对齐 | LearningQuizController/QuizOne：单题 4 项、反馈、不计时、答错重试、正确才能继续，首次答案/尝试均保留。 |
| U17-07 | Explain why an answer is correct or incorrect. | 已对齐 | LearningQuizController/QuizOne：单题 4 项、反馈、不计时、答错重试、正确才能继续，首次答案/尝试均保留。 |
| U17-08 | Allow another attempt after an incorrect answer. | 已对齐 | LearningQuizController/QuizOne：单题 4 项、反馈、不计时、答错重试、正确才能继续，首次答案/尝试均保留。 |
| U17-09 | Show a short explanation. | 已对齐 | LearningQuizController/QuizOne：单题 4 项、反馈、不计时、答错重试、正确才能继续，首次答案/尝试均保留。 |
| U17-10 | Allow the player to try again. | 已对齐 | LearningQuizController/QuizOne：单题 4 项、反馈、不计时、答错重试、正确才能继续，首次答案/尝试均保留。 |
| U17-11 | Require a correct answer before continuing. | 已对齐 | LearningQuizController/QuizOne：单题 4 项、反馈、不计时、答错重试、正确才能继续，首次答案/尝试均保留。 |
| U17-12 | Record the first answer and number of attempts. | 已对齐 | LearningQuizController/QuizOne：单题 4 项、反馈、不计时、答错重试、正确才能继续，首次答案/尝试均保留。 |
| U17-13 | The feedback should explain the concept without shaming the player. | 已对齐 | LearningQuizController/QuizOne：单题 4 项、反馈、不计时、答错重试、正确才能继续，首次答案/尝试均保留。 |
| U17-14 | Why did Aaron say that he understood even though he was still confused? | 题库接入但语境需改 | F04：题目和答案已写入资源；支持性回应首次通关时，不应默认玩家已看过负面后果。 |
| U17-15 | He no longer cared about the assignment. | 题库接入但语境需改 | F04：题目和答案已写入资源；支持性回应首次通关时，不应默认玩家已看过负面后果。 |
| U17-16 | He felt embarrassed and wanted to avoid more attention. Correct | 题库接入但语境需改 | F04：题目和答案已写入资源；支持性回应首次通关时，不应默认玩家已看过负面后果。 |
| U17-17 | He remembered all the instructions. | 题库接入但语境需改 | F04：题目和答案已写入资源；支持性回应首次通关时，不应默认玩家已看过负面后果。 |
| U17-18 | He wanted to leave the classroom. | 题库接入但语境需改 | F04：题目和答案已写入资源；支持性回应首次通关时，不应默认玩家已看过负面后果。 |
| U17-19 | Feedback: Aaron was still confused, but the teacher’s response made admitting that feel embarrassing. | 题库接入但语境需改 | F04：题目和答案已写入资源；支持性回应首次通关时，不应默认玩家已看过负面后果。 |
| U17-20 | Saying that he understood allowed him to avoid further attention. | 题库接入但语境需改 | F04：题目和答案已写入资源；支持性回应首次通关时，不应默认玩家已看过负面后果。 |
| U17-21 | Which ADHD-related difficulty made it harder for Aaron to hold and return to the instructions? | 已对齐 | LearningQuizController/QuizOne：单题 4 项、反馈、不计时、答错重试、正确才能继续，首次答案/尝试均保留。 |
| U17-22 | Time blindness | 已对齐 | LearningQuizController/QuizOne：单题 4 项、反馈、不计时、答错重试、正确才能继续，首次答案/尝试均保留。 |
| U17-23 | Executive dysfunction Correct | 已对齐 | LearningQuizController/QuizOne：单题 4 项、反馈、不计时、答错重试、正确才能继续，首次答案/尝试均保留。 |
| U17-24 | Physical tiredness | 已对齐 | LearningQuizController/QuizOne：单题 4 项、反馈、不计时、答错重试、正确才能继续，首次答案/尝试均保留。 |
| U17-25 | Lack of interest | 已对齐 | LearningQuizController/QuizOne：单题 4 项、反馈、不计时、答错重试、正确才能继续，首次答案/尝试均保留。 |

#### PDF 第 18 页

| 定位 | 原句或列表项 | 判定 | 当前依据与处理 |
| --- | --- | --- | --- |
| U18-01 | Feedback: Executive dysfunction can affect attention and working memory, making it difficult to hold instructions in mind and return after an interruption. | 已对齐 | QuizOne 第 3 题与反馈已接入；ReturnToMeeting 自动字幕淡变，私下环境、教师座位和相同选项组件。 |
| U18-02 | Why was offering Aaron one current step more supportive? | 已对齐 | QuizOne 第 3 题与反馈已接入；ReturnToMeeting 自动字幕淡变，私下环境、教师座位和相同选项组件。 |
| U18-03 | It completed the assignment for him. | 已对齐 | QuizOne 第 3 题与反馈已接入；ReturnToMeeting 自动字幕淡变，私下环境、教师座位和相同选项组件。 |
| U18-04 | It gave him a clear place to return without blaming him. Correct | 已对齐 | QuizOne 第 3 题与反馈已接入；ReturnToMeeting 自动字幕淡变，私下环境、教师座位和相同选项组件。 |
| U18-05 | It allowed him to ignore the rest of the lesson. | 已对齐 | QuizOne 第 3 题与反馈已接入；ReturnToMeeting 自动字幕淡变，私下环境、教师座位和相同选项组件。 |
| U18-06 | It removed all responsibility from him. | 已对齐 | QuizOne 第 3 题与反馈已接入；ReturnToMeeting 自动字幕淡变，私下环境、教师座位和相同选项组件。 |
| U18-07 | Feedback: The response gave Aaron one manageable point of re-entry while reducing embarrassment and blame. | 已对齐 | QuizOne 第 3 题与反馈已接入；ReturnToMeeting 自动字幕淡变，私下环境、教师座位和相同选项组件。 |
| U18-08 | The classroom slowly fades out. | 已对齐 | QuizOne 第 3 题与反馈已接入；ReturnToMeeting 自动字幕淡变，私下环境、教师座位和相同选项组件。 |
| U18-09 | The player returns to the original meeting with Aaron. | 已对齐 | QuizOne 第 3 题与反馈已接入；ReturnToMeeting 自动字幕淡变，私下环境、教师座位和相同选项组件。 |
| U18-10 | The second conversation happens privately after class or in a quiet meeting space. | 已对齐 | QuizOne 第 3 题与反馈已接入；ReturnToMeeting 自动字幕淡变，私下环境、教师座位和相同选项组件。 |
| U18-11 | “Same moment. A different understanding.” | 已对齐 | QuizOne 第 3 题与反馈已接入；ReturnToMeeting 自动字幕淡变，私下环境、教师座位和相同选项组件。 |
| U18-12 | The text fades and the conversation continues. | 已对齐 | QuizOne 第 3 题与反馈已接入；ReturnToMeeting 自动字幕淡变，私下环境、教师座位和相同选项组件。 |
| U18-13 | The player remains seated in the teacher’s position. | 已对齐 | QuizOne 第 3 题与反馈已接入；ReturnToMeeting 自动字幕淡变，私下环境、教师座位和相同选项组件。 |
| U18-14 | Aaron explains that he did not know how to start, lost track of time, and became afraid that the teacher would be disappointed. | 已对齐 | QuizOne 第 3 题与反馈已接入；ReturnToMeeting 自动字幕淡变，私下环境、教师座位和相同选项组件。 |
| U18-15 | Two dialogue cards appear. | 已对齐 | QuizOne 第 3 题与反馈已接入；ReturnToMeeting 自动字幕淡变，私下环境、教师座位和相同选项组件。 |
| U18-16 | The cards use the same position, size, and controls as the first dialogue choice. | 已对齐 | QuizOne 第 3 题与反馈已接入；ReturnToMeeting 自动字幕淡变，私下环境、教师座位和相同选项组件。 |

#### PDF 第 19 页

| 定位 | 原句或列表项 | 判定 | 当前依据与处理 |
| --- | --- | --- | --- |
| U19-01 | The game records the player’s first selection and decision time. | 已对齐 | ConversationTwo：两回应、计划/后果、解释和负面重试；保留首次回应和决策时间。 |
| U19-02 | “You had enough time. You need to manage it better and make yourself start earlier.” | 已对齐 | ConversationTwo：两回应、计划/后果、解释和负面重试；保留首次回应和决策时间。 |
| U19-03 | Aaron becomes quieter. | 占位已覆盖 | AaronConversationPose 与对白资源有基本后果和动作；正式情绪/声音/口型待资产，F09 先补语境。 |
| U19-04 | Aaron says that he will try harder next time. | 已对齐 | ConversationTwo：两回应、计划/后果、解释和负面重试；保留首次回应和决策时间。 |
| U19-05 | Aaron leaves without a clear starting point. | 占位已覆盖 | AaronConversationPose 与对白资源有基本后果和动作；正式情绪/声音/口型待资产，F09 先补语境。 |
| U19-06 | An information screen appears. | 已对齐 | ConversationTwo：两回应、计划/后果、解释和负面重试；保留首次回应和决策时间。 |
| U19-07 | The player is prompted to replay the conversation. | 已对齐 | ConversationTwo：两回应、计划/后果、解释和负面重试；保留首次回应和决策时间。 |
| U19-08 | The player selects the supportive response. | 已对齐 | ConversationTwo：两回应、计划/后果、解释和负面重试；保留首次回应和决策时间。 |
| U19-09 | The player sees how Aaron’s reaction changes. | 已对齐 | ConversationTwo：两回应、计划/后果、解释和负面重试；保留首次回应和决策时间。 |
| U19-10 | The screen explains that Aaron already knew the assignment mattered. | 已对齐 | ConversationTwo：两回应、计划/后果、解释和负面重试；保留首次回应和决策时间。 |
| U19-11 | Task paralysis made beginning feel overwhelming. | 已对齐 | ConversationTwo：两回应、计划/后果、解释和负面重试；保留首次回应和决策时间。 |
| U19-12 | Time blindness made it difficult to judge how much time remained. | 已对齐 | ConversationTwo：两回应、计划/后果、解释和负面重试；保留首次回应和决策时间。 |
| U19-13 | General advice to try harder or manage time better did not give Aaron the structure he needed. | 已对齐 | ConversationTwo：两回应、计划/后果、解释和负面重试；保留首次回应和决策时间。 |
| U19-14 | Difficulties shown: Task paralysis, time blindness, and rejection sensitivity. | 已对齐（简化显示） | 解释页一个主标签，其他概念由正文、题库、结束回顾表达，符合 UX 第 16 页。 |
| U19-15 | “It sounds like getting started and organizing the steps felt overwhelming. Would it help if we chose the first step together?” | 已对齐 | ConversationTwo：两回应、计划/后果、解释和负面重试；保留首次回应和决策时间。 |
| U19-16 | Aaron begins identifying an action he can take. | 已对齐 | ConversationTwo：两回应、计划/后果、解释和负面重试；保留首次回应和决策时间。 |
| U19-17 | Aaron suggests reading the first question and writing down a few ideas. | 已对齐 | ConversationTwo：两回应、计划/后果、解释和负面重试；保留首次回应和决策时间。 |
| U19-18 | The teacher confirms the plan. | 已对齐 | ConversationTwo：两回应、计划/后果、解释和负面重试；保留首次回应和决策时间。 |
| U19-19 | The teacher offers to check in later. | 已对齐 | ConversationTwo：两回应、计划/后果、解释和负面重试；保留首次回应和决策时间。 |

#### PDF 第 20 页

| 定位 | 原句或列表项 | 判定 | 当前依据与处理 |
| --- | --- | --- | --- |
| U20-01 | Aaron’s posture relaxes slightly. | 占位已覆盖 | AaronConversationPose 与对白资源有基本后果和动作；正式情绪/声音/口型待资产，F09 先补语境。 |
| U20-02 | An information screen explains why the response helped. | 已对齐 | ConversationTwo、QuizTwo：支持性后解释与测验，复用相同测验界面，题目和答案已有。 |
| U20-03 | The second quiz begins. | 已对齐 | ConversationTwo、QuizTwo：支持性后解释与测验，复用相同测验界面，题目和答案已有。 |
| U20-04 | The screen explains that wanting to complete a task and being able to begin it are not always the same. | 已对齐 | ConversationTwo、QuizTwo：支持性后解释与测验，复用相同测验界面，题目和答案已有。 |
| U20-05 | Choosing one first step reduces the number of decisions Aaron must manage. | 已对齐 | ConversationTwo、QuizTwo：支持性后解释与测验，复用相同测验界面，题目和答案已有。 |
| U20-06 | Avoiding blame also makes it easier for him to remain involved in solving the problem. | 已对齐 | ConversationTwo、QuizTwo：支持性后解释与测验，复用相同测验界面，题目和答案已有。 |
| U20-07 | Difficulties shown: Task paralysis, time blindness, executive dysfunction, and rejection sensitivity. | 已对齐（简化显示） | 解释页一个主标签，其他概念由正文、题库、结束回顾表达，符合 UX 第 16 页。 |
| U20-08 | The second quiz uses the same interface and controls as Assessment One. | 已对齐 | ConversationTwo、QuizTwo：支持性后解释与测验，复用相同测验界面，题目和答案已有。 |
| U20-09 | Why was telling Aaron to manage his time better not enough to help him? | 题库接入但语境需改 | F04：题目和答案已写入资源；支持性回应首次通关时，不应默认玩家已看过负面后果。 |
| U20-10 | Aaron did not know that the assignment was important. | 题库接入但语境需改 | F04：题目和答案已写入资源；支持性回应首次通关时，不应默认玩家已看过负面后果。 |
| U20-11 | The advice did not address his difficulty beginning and organizing the task. Correct | 题库接入但语境需改 | F04：题目和答案已写入资源；支持性回应首次通关时，不应默认玩家已看过负面后果。 |
| U20-12 | Aaron needed a longer deadline for every assignment. | 题库接入但语境需改 | F04：题目和答案已写入资源；支持性回应首次通关时，不应默认玩家已看过负面后果。 |
| U20-13 | The teacher needed to complete the first question for him. | 题库接入但语境需改 | F04：题目和答案已写入资源；支持性回应首次通关时，不应默认玩家已看过负面后果。 |
| U20-14 | Feedback: Aaron already understood that the assignment mattered. | 题库接入但语境需改 | F04：题目和答案已写入资源；支持性回应首次通关时，不应默认玩家已看过负面后果。 |
| U20-15 | He needed help identifying a manageable starting point. | 题库接入但语境需改 | F04：题目和答案已写入资源；支持性回应首次通关时，不应默认玩家已看过负面后果。 |
| U20-16 | Which difficulties contributed most directly to the missing assignment? | 已对齐 | ConversationTwo、QuizTwo：支持性后解释与测验，复用相同测验界面，题目和答案已有。 |
| U20-17 | Task paralysis and time blindness Correct | 已对齐 | ConversationTwo、QuizTwo：支持性后解释与测验，复用相同测验界面，题目和答案已有。 |
| U20-18 | Hearing loss and physical tiredness | 已对齐 | ConversationTwo、QuizTwo：支持性后解释与测验，复用相同测验界面，题目和答案已有。 |
| U20-19 | Lack of interest and defiance | 已对齐 | ConversationTwo、QuizTwo：支持性后解释与测验，复用相同测验界面，题目和答案已有。 |
| U20-20 | Reading difficulty and poor attendance | 已对齐 | ConversationTwo、QuizTwo：支持性后解释与测验，复用相同测验界面，题目和答案已有。 |

#### PDF 第 21 页

| 定位 | 原句或列表项 | 判定 | 当前依据与处理 |
| --- | --- | --- | --- |
| U21-01 | Feedback: Task paralysis made beginning feel overwhelming, while time blindness made it harder for Aaron to understand how much time had passed or remained. | 已对齐 | QuizTwo 第 3/4 题和反馈；Reflection 两题 + 可选主持提示；内容与资源一致。 |
| U21-02 | What did choosing one first step help Aaron do? | 已对齐 | QuizTwo 第 3/4 题和反馈；Reflection 两题 + 可选主持提示；内容与资源一致。 |
| U21-03 | Avoid the assignment | 已对齐 | QuizTwo 第 3/4 题和反馈；Reflection 两题 + 可选主持提示；内容与资源一致。 |
| U21-04 | Begin without organizing the entire task at once Correct | 已对齐 | QuizTwo 第 3/4 题和反馈；Reflection 两题 + 可选主持提示；内容与资源一致。 |
| U21-05 | Make the teacher responsible for the work | 已对齐 | QuizTwo 第 3/4 题和反馈；Reflection 两题 + 可选主持提示；内容与资源一致。 |
| U21-06 | Finish the complete assignment immediately | 已对齐 | QuizTwo 第 3/4 题和反馈；Reflection 两题 + 可选主持提示；内容与资源一致。 |
| U21-07 | Feedback: Choosing one step reduced the number of decisions Aaron needed to manage before beginning. | 已对齐 | QuizTwo 第 3/4 题和反馈；Reflection 两题 + 可选主持提示；内容与资源一致。 |
| U21-08 | What would be the most supportive response in a similar situation? | 已对齐 | QuizTwo 第 3/4 题和反馈；Reflection 两题 + 可选主持提示；内容与资源一致。 |
| U21-09 | “You need to try harder next time.” | 已对齐 | QuizTwo 第 3/4 题和反馈；Reflection 两题 + 可选主持提示；内容与资源一致。 |
| U21-10 | “Everyone else completed the assignment.” | 已对齐 | QuizTwo 第 3/4 题和反馈；Reflection 两题 + 可选主持提示；内容与资源一致。 |
| U21-11 | “What part feels difficult, and can we choose the first step together?” Correct | 已对齐 | QuizTwo 第 3/4 题和反馈；Reflection 两题 + 可选主持提示；内容与资源一致。 |
| U21-12 | “You should already understand what to do.” | 已对齐 | QuizTwo 第 3/4 题和反馈；Reflection 两题 + 可选主持提示；内容与资源一致。 |
| U21-13 | Feedback: Asking about the barrier and identifying one first step supports the student without assuming a lack of effort. | 已对齐 | QuizTwo 第 3/4 题和反馈；Reflection 两题 + 可选主持提示；内容与资源一致。 |
| U21-14 | The final educational wording and answer key will be reviewed by an ADHD expert before release. | 待审核 | D03：内容已有原型版本；不等同 ADHD 专家对措辞/答案的审核。 |
| U21-15 | The final reflection includes two in-game questions and one optional facilitator discussion question. | 已对齐 | QuizTwo 第 3/4 题和反馈；Reflection 两题 + 可选主持提示；内容与资源一致。 |
| U21-16 | What changed most after seeing Aaron’s perspective? | 已对齐 | QuizTwo 第 3/4 题和反馈；Reflection 两题 + 可选主持提示；内容与资源一致。 |
| U21-17 | I understood that his behaviour could involve difficulties that were not visible. | 已对齐 | QuizTwo 第 3/4 题和反馈；Reflection 两题 + 可选主持提示；内容与资源一致。 |
| U21-18 | I still believe he mainly needed to try harder. | 已对齐 | QuizTwo 第 3/4 题和反馈；Reflection 两题 + 可选主持提示；内容与资源一致。 |
| U21-19 | I did not notice a difference. | 已对齐 | QuizTwo 第 3/4 题和反馈；Reflection 两题 + 可选主持提示；内容与资源一致。 |

#### PDF 第 22 页

| 定位 | 原句或列表项 | 判定 | 当前依据与处理 |
| --- | --- | --- | --- |
| U22-01 | I am unsure. | 已对齐 | Reflection 两题可跳过；Ending 有结束/回顾/重启及七条关键概念，按钮标签采用已简化文字。 |
| U22-02 | What would you be most likely to do differently with a real student? | 已对齐 | Reflection 两题可跳过；Ending 有结束/回顾/重启及七条关键概念，按钮标签采用已简化文字。 |
| U22-03 | Ask what part feels difficult. | 已对齐 | Reflection 两题可跳过；Ending 有结束/回顾/重启及七条关键概念，按钮标签采用已简化文字。 |
| U22-04 | Help identify one manageable first step. | 已对齐 | Reflection 两题可跳过；Ending 有结束/回顾/重启及七条关键概念，按钮标签采用已简化文字。 |
| U22-05 | Repeat the original instruction more firmly. | 已对齐 | Reflection 两题可跳过；Ending 有结束/回顾/重启及七条关键概念，按钮标签采用已简化文字。 |
| U22-06 | Give an immediate consequence. | 已对齐 | Reflection 两题可跳过；Ending 有结束/回顾/重启及七条关键概念，按钮标签采用已简化文字。 |
| U22-07 | I am unsure. | 已对齐 | Reflection 两题可跳过；Ending 有结束/回顾/重启及七条关键概念，按钮标签采用已简化文字。 |
| U22-08 | The team should decide whether the first two options can both be selected, because both may represent supportive learning. | 待敲定 | D02：当前任意多选；尚无 unsure 与具体行动互斥或仅前两项可组合规则。 |
| U22-09 | “What could you ask before assuming that a student did not try?” | 已对齐 | Reflection 两题可跳过；Ending 有结束/回顾/重启及七条关键概念，按钮标签采用已简化文字。 |
| U22-10 | The facilitator may record general themes but does not connect comments to individual names. | 线下流程待组织 | 游戏提供可选讨论提示；主持记录主题属于工作坊安排，不由原型自动记录。 |
| U22-11 | End Experience | 已对齐 | Reflection 两题可跳过；Ending 有结束/回顾/重启及七条关键概念，按钮标签采用已简化文字。 |
| U22-12 | Review Key Ideas | 已对齐 | Reflection 两题可跳过；Ending 有结束/回顾/重启及七条关键概念，按钮标签采用已简化文字。 |
| U22-13 | Restart Experience | 已对齐 | Reflection 两题可跳过；Ending 有结束/回顾/重启及七条关键概念，按钮标签采用已简化文字。 |
| U22-14 | Executive dysfunction | 已对齐 | Reflection 两题可跳过；Ending 有结束/回顾/重启及七条关键概念，按钮标签采用已简化文字。 |
| U22-15 | Task paralysis | 已对齐 | Reflection 两题可跳过；Ending 有结束/回顾/重启及七条关键概念，按钮标签采用已简化文字。 |
| U22-16 | Time blindness | 已对齐 | Reflection 两题可跳过；Ending 有结束/回顾/重启及七条关键概念，按钮标签采用已简化文字。 |
| U22-17 | Rejection sensitivity | 已对齐 | Reflection 两题可跳过；Ending 有结束/回顾/重启及七条关键概念，按钮标签采用已简化文字。 |
| U22-18 | Asking about barriers | 已对齐 | Reflection 两题可跳过；Ending 有结束/回顾/重启及七条关键概念，按钮标签采用已简化文字。 |
| U22-19 | Identifying one manageable first step | 已对齐 | Reflection 两题可跳过；Ending 有结束/回顾/重启及七条关键概念，按钮标签采用已简化文字。 |
| U22-20 | Responding without blame | 已对齐 | Reflection 两题可跳过；Ending 有结束/回顾/重启及七条关键概念，按钮标签采用已简化文字。 |

#### PDF 第 23 页

| 定位 | 原句或列表项 | 判定 | 当前依据与处理 |
| --- | --- | --- | --- |
| U23-01 | Subtitles are on by default. | 已对齐 | PrototypeSession/Comfort/Pointer/Quiz：无计时压力、大按钮/明确选中态、可暂停回正、无强制移动；细节待 V01–V04。 |
| U23-02 | Speaker names appear with subtitles. | 已对齐 | PrototypeSession/Comfort/Pointer/Quiz：无计时压力、大按钮/明确选中态、可暂停回正、无强制移动；细节待 V01–V04。 |
| U23-03 | Aaron’s internal thoughts use audio and text. | 已对齐 | PrototypeSession/Comfort/Pointer/Quiz：无计时压力、大按钮/明确选中态、可暂停回正、无强制移动；细节待 V01–V04。 |
| U23-04 | Important sounds also use visual cues. | 已对齐 | PrototypeSession/Comfort/Pointer/Quiz：无计时压力、大按钮/明确选中态、可暂停回正、无强制移动；细节待 V01–V04。 |
| U23-05 | Colour is never the only way information is communicated. | 已有多通道反馈 | 选择/悬停有边框和文字，答题用文字解释，事件有声源/动作/文字；实际强度见 V02/V03。 |
| U23-06 | The player is never required to respond quickly. | 已对齐 | PrototypeSession/Comfort/Pointer/Quiz：无计时压力、大按钮/明确选中态、可暂停回正、无强制移动；细节待 V01–V04。 |
| U23-07 | Dialogue and quiz options remain visible until selected. | 已对齐 | PrototypeSession/Comfort/Pointer/Quiz：无计时压力、大按钮/明确选中态、可暂停回正、无强制移动；细节待 V01–V04。 |
| U23-08 | Buttons are large and have clear selected states. | 已对齐 | PrototypeSession/Comfort/Pointer/Quiz：无计时压力、大按钮/明确选中态、可暂停回正、无强制移动；细节待 V01–V04。 |
| U23-09 | The player can reduce audio and visual intensity. | 已对齐 | PrototypeSession/Comfort/Pointer/Quiz：无计时压力、大按钮/明确选中态、可暂停回正、无强制移动；细节待 V01–V04。 |
| U23-10 | The experience does not use forced camera rotation. | 已对齐 | PrototypeSession/Comfort/Pointer/Quiz：无计时压力、大按钮/明确选中态、可暂停回正、无强制移动；细节待 V01–V04。 |
| U23-11 | The experience does not require walking, throwing, or precise controller movement. | 已对齐 | PrototypeSession/Comfort/Pointer/Quiz：无计时压力、大按钮/明确选中态、可暂停回正、无强制移动；细节待 V01–V04。 |
| U23-12 | The player can pause or exit at any time. | 已对齐 | PrototypeSession/Comfort/Pointer/Quiz：无计时压力、大按钮/明确选中态、可暂停回正、无强制移动；细节待 V01–V04。 |
| U23-13 | The player can reset their seated forward direction. | 已对齐 | PrototypeSession/Comfort/Pointer/Quiz：无计时压力、大按钮/明确选中态、可暂停回正、无强制移动；细节待 V01–V04。 |
| U23-14 | Quiz feedback educates the player without shaming them. | 已对齐 | PrototypeSession/Comfort/Pointer/Quiz：无计时压力、大按钮/明确选中态、可暂停回正、无强制移动；细节待 V01–V04。 |
| U23-15 | Important text remains within a comfortable viewing area. | 待佩戴验收 | V02：既有自动布局检查通过；尚未测量真人阅读时间或所有头部姿态，不能强制等待读秒。 |
| U23-16 | No interaction requires a complete turn behind the player. | 需改 | F01：聊天约左后 149°、喷嚏约右后 130°；虽然不阻塞推进，观察来源仍需大幅转头。 |
| U23-17 | Anonymous session number | 内存已实现 | ExperienceLearningSession.Capture 有全部列出的匿名字段；运行流程不采集姓名、录音、录像、头手运动或开放文本，持久化见 D04。 |
| U23-18 | First dialogue choice | 内存已实现 | ExperienceLearningSession.Capture 有全部列出的匿名字段；运行流程不采集姓名、录音、录像、头手运动或开放文本，持久化见 D04。 |
| U23-19 | Final dialogue choice after replay | 内存已实现 | ExperienceLearningSession.Capture 有全部列出的匿名字段；运行流程不采集姓名、录音、录像、头手运动或开放文本，持久化见 D04。 |
| U23-20 | First quiz answer | 内存已实现 | ExperienceLearningSession.Capture 有全部列出的匿名字段；运行流程不采集姓名、录音、录像、头手运动或开放文本，持久化见 D04。 |
| U23-21 | Final quiz answer | 内存已实现 | ExperienceLearningSession.Capture 有全部列出的匿名字段；运行流程不采集姓名、录音、录像、头手运动或开放文本，持久化见 D04。 |
| U23-22 | Number of quiz attempts | 内存已实现 | ExperienceLearningSession.Capture 有全部列出的匿名字段；运行流程不采集姓名、录音、录像、头手运动或开放文本，持久化见 D04。 |
| U23-23 | Dialogue decision time | 内存已实现 | ExperienceLearningSession.Capture 有全部列出的匿名字段；运行流程不采集姓名、录音、录像、头手运动或开放文本，持久化见 D04。 |
| U23-24 | Quiz response time | 内存已实现 | ExperienceLearningSession.Capture 有全部列出的匿名字段；运行流程不采集姓名、录音、录像、头手运动或开放文本，持久化见 D04。 |
| U23-25 | Completion status | 内存已实现 | ExperienceLearningSession.Capture 有全部列出的匿名字段；运行流程不采集姓名、录音、录像、头手运动或开放文本，持久化见 D04。 |
| U23-26 | In-game reflection answers | 内存已实现 | ExperienceLearningSession.Capture 有全部列出的匿名字段；运行流程不采集姓名、录音、录像、头手运动或开放文本，持久化见 D04。 |
| U23-27 | Player name | 内存已实现 | ExperienceLearningSession.Capture 有全部列出的匿名字段；运行流程不采集姓名、录音、录像、头手运动或开放文本，持久化见 D04。 |
| U23-28 | Voice | 内存已实现 | ExperienceLearningSession.Capture 有全部列出的匿名字段；运行流程不采集姓名、录音、录像、头手运动或开放文本，持久化见 D04。 |
| U23-29 | Video | 内存已实现 | ExperienceLearningSession.Capture 有全部列出的匿名字段；运行流程不采集姓名、录音、录像、头手运动或开放文本，持久化见 D04。 |
| U23-30 | Head movement | 内存已实现 | ExperienceLearningSession.Capture 有全部列出的匿名字段；运行流程不采集姓名、录音、录像、头手运动或开放文本，持久化见 D04。 |
| U23-31 | Hand movement | 内存已实现 | ExperienceLearningSession.Capture 有全部列出的匿名字段；运行流程不采集姓名、录音、录像、头手运动或开放文本，持久化见 D04。 |
| U23-32 | Personally identifying information | 内存已实现 | ExperienceLearningSession.Capture 有全部列出的匿名字段；运行流程不采集姓名、录音、录像、头手运动或开放文本，持久化见 D04。 |
| U23-33 | Open-text responses | 内存已实现 | ExperienceLearningSession.Capture 有全部列出的匿名字段；运行流程不采集姓名、录音、录像、头手运动或开放文本，持久化见 D04。 |

#### PDF 第 24 页

| 定位 | 原句或列表项 | 判定 | 当前依据与处理 |
| --- | --- | --- | --- |
| U24-01 | How long anonymous results will be stored | 待敲定 | D04：当前只在内存中 Capture；保存、访问、报告和同意规则尚未确定。 |
| U24-02 | Who can access the results | 待敲定 | D04：当前只在内存中 Capture；保存、访问、报告和同意规则尚未确定。 |
| U24-03 | Whether the school district requires a specific report format | 待敲定 | D04：当前只在内存中 Capture；保存、访问、报告和同意规则尚未确定。 |
| U24-04 | What participant consent is required | 待敲定 | D04：当前只在内存中 Capture；保存、访问、报告和同意规则尚未确定。 |
| U24-05 | This UX flow represents a shortened classroom prototype. | 可暂缓 | 完整游戏扩展；当前为精简课堂原型，家庭/派对/更多间隔不属于当前遗漏。 |
| U24-06 | A longer introduction | 可暂缓 | 完整游戏扩展；当前为精简课堂原型，家庭/派对/更多间隔不属于当前遗漏。 |
| U24-07 | Additional classroom interactions | 可暂缓 | 完整游戏扩展；当前为精简课堂原型，家庭/派对/更多间隔不属于当前遗漏。 |
| U24-08 | More dialogue moments | 可暂缓 | 完整游戏扩展；当前为精简课堂原型，家庭/派对/更多间隔不属于当前遗漏。 |
| U24-09 | More examples of each ADHD-related difficulty | 可暂缓 | 完整游戏扩展；当前为精简课堂原型，家庭/派对/更多间隔不属于当前遗漏。 |
| U24-10 | More time between assessments | 可暂缓 | 完整游戏扩展；当前为精简课堂原型，家庭/派对/更多间隔不属于当前遗漏。 |
| U24-11 | A homework scenario | 可暂缓 | 完整游戏扩展；当前为精简课堂原型，家庭/派对/更多间隔不属于当前遗漏。 |
| U24-12 | A high-school party scenario | 可暂缓 | 完整游戏扩展；当前为精简课堂原型，家庭/派对/更多间隔不属于当前遗漏。 |
| U24-13 | Additional stories and inclusion needs | 可暂缓 | 完整游戏扩展；当前为精简课堂原型，家庭/派对/更多间隔不属于当前遗漏。 |
| U24-14 | The full experience should not feel like a continuous quiz. | 可暂缓 | 完整游戏扩展；当前为精简课堂原型，家庭/派对/更多间隔不属于当前遗漏。 |
| U24-15 | Story, interaction, dialogue, and reflection should be balanced so the player has time to experience Aaron’s perspective before being assessed. | 可暂缓 | 完整游戏扩展；当前为精简课堂原型，家庭/派对/更多间隔不属于当前遗漏。 |
| U24-16 | Most UX decisions are defined in this document. | 待外部验收 | D03/D04、V01–V04；当前实现不替代专家、客户或实际参与者审批。 |
| U24-17 | Expert review of ADHD explanations | 待审核 | D03：内容已有原型版本；不等同 ADHD 专家对措辞/答案的审核。 |
| U24-18 | Expert review of quiz questions and correct answers | 待审核 | D03：内容已有原型版本；不等同 ADHD 专家对措辞/答案的审核。 |
| U24-19 | Client approval of the learning data report | 待敲定 | D04：当前只在内存中 Capture；保存、访问、报告和同意规则尚未确定。 |
| U24-20 | Confirmation of data storage and access | 待敲定 | D04：当前只在内存中 Capture；保存、访问、报告和同意规则尚未确定。 |
| U24-21 | Confirmation of participant consent requirements | 待敲定 | D04：当前只在内存中 Capture；保存、访问、报告和同意规则尚未确定。 |
| U24-22 | Comfort and accessibility validation through Meta Quest user testing | 待佩戴验收 | V01–V04；现有数学/模拟检查不能代替真人 Quest 验收。 |

