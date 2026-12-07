# 内容源文件与工具

这些文件不参与 Unity 运行时代码编译。可播放内容以 `Assets` 中的场景和内容资产为准。

## Homework

- `LessonSource.json`、`AssessmentSource.json`：课程与评估源数据。
- `VoiceManifest.json`、`ConversationVoiceManifest.json`：带稳定 ID 的文案／语音映射。
- `AssetManifest.json`、`RoomColorAssignments.json`：素材来源、替换信息与视觉配置记录。
- `BuildLessonContent.py`、`BuildAssessmentContent.py`：生成源数据与语音清单；不会自动重新绑定现有 Unity 场景。
- `Synthesize*.ps1`、`BuildMemoryEcho.py`、`TrimVoiceSilence.py`：生成或处理当前占位音频，会写入素材文件。只有明确需要重建时才运行；正式录音接入后应先检查目标，避免覆盖。
- `RefreshAssetManifest.py`：重新记录素材哈希和替换说明。

已有课程与对话资产可直接在 Inspector 编辑，无需重新运行一次性场景安装程序。重新生成源数据后，需要将变更有选择地应用到内容资产，并核对时间、音频、事件与引用。

## PrototypeAudio

保留录音文本、转录、音频映射、裁剪来源记录及 `RecordedVoices/raw` 原始音频，以便追踪已有配音。部分 JSON 的文件名含 report、audit 或 install，但实际内容记录来源或剪辑映射，不能仅按名称当作垃圾删除。

旧音频准备脚本涉及历史录音位置和固定时间切片，已移除。保留的数据用于查阅来源，当前正式教师配音来源位于 `Assets/Audio/Formal`。

历史场景安装、模型迁移、一次性验证代码及验证截图已从工作项目移除。后续临时检查输出放在仓库外，避免再次混入交接内容。
