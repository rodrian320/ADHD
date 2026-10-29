$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Speech
$projectRoot = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$lines = Get-Content (Join-Path $PSScriptRoot 'step8-lines.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$lesson = ($lines | Where-Object { $_.id -eq 'Lesson' }).text
$continuation = Get-Content (Join-Path $PSScriptRoot 'lesson-continuation.txt') -Raw -Encoding UTF8
$speaker = New-Object System.Speech.Synthesis.SpeechSynthesizer
try {
    $speaker.SelectVoice('Microsoft David Desktop')
    $speaker.Rate = -1
    $speaker.SetOutputToWaveFile((Join-Path $projectRoot 'Assets/Audio/Sequence8/LessonExtended.wav'))
    $speaker.Speak($lesson + ' ' + $continuation.Trim())
} finally { $speaker.Dispose() }
Write-Output 'Generated LessonExtended.wav'
