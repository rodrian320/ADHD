# Content Sources and Tools

These files are not compiled into the Unity runtime. Scenes and content assets in `Assets` define the playable experience.

## Homework

- `LessonSource.json`, `AssessmentSource.json`: lesson and assessment source data.
- `VoiceManifest.json`, `ConversationVoiceManifest.json`: text and voice mappings with stable IDs.
- `AssetManifest.json`, `RoomColorAssignments.json`: asset sources, replacement notes and visual configuration records.
- `BuildLessonContent.py`, `BuildAssessmentContent.py`: generate source data and voice manifests; they do not automatically rebind existing Unity scenes.
- `Synthesize*.ps1`, `BuildMemoryEcho.py`, `TrimVoiceSilence.py`: generate or process placeholder audio and write asset files. Run only when regeneration is explicitly needed. Check targets first to avoid overwriting recorded dialogue.
- `RefreshAssetManifest.py`: refresh asset hashes and replacement notes.
- `RecordedVoices`: transcripts, clip mappings and coverage notes for the recorded Homework dialogue.

Edit existing lesson and conversation assets directly in the Inspector; there is no need to rerun one-time scene installers. After regenerating source data, apply changes selectively to content assets and verify timing, audio, events and references.

## PrototypeAudio and ClassroomRecordings

Recording scripts, transcripts, audio mappings, source clip records and original audio in `PrototypeAudio/RecordedVoices/raw` are retained to trace existing voice assets. Some JSON filenames contain report, audit or install, but record provenance or clip mappings; do not delete them based on their names alone.

Older audio preparation scripts used historical recording locations and fixed time slices and have been removed. Retained data provides source references. Formal teacher recordings are in `Assets/Audio/Formal`. `ClassroomRecordings` contains transcripts and installation mappings for newer classroom recordings.

`PrototypeAudio/TemporaryVoiceScript.txt` and `AI_Voice_Replacement_Supplement.txt` are historical production records from November 2026. Their paths and status notes describe that production stage. Use current scenes, content assets and newer recording mappings for delivery.

The audio inventory website and its generator have been removed. Audio assets and recording provenance remain available in the project.

Historical scene installers, model migration tools, one-time validation code and validation screenshots have been removed from the working project. Keep future temporary checks and their output outside the repository.
