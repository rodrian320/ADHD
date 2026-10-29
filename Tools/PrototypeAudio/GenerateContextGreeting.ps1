$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Speech
$projectRoot = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$speech = New-Object System.Speech.Synthesis.SpeechSynthesizer
try {
    $speech.SelectVoice('Microsoft David Desktop')
    $speech.Rate = -1
    $speech.SetOutputToWaveFile((Join-Path $projectRoot 'Assets/Audio/Sequence8/TeacherGreetingContext.wav'))
    $speech.Speak('get ready to listen carefully.')
} finally { $speech.Dispose() }
