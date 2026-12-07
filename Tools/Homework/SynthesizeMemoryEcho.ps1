$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Speech
$projectRoot = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$scratch = Join-Path $projectRoot 'Temp/HomeworkIntegration'
New-Item -ItemType Directory -Force $scratch | Out-Null
$voice = New-Object System.Speech.Synthesis.SpeechSynthesizer
try {
    $voice.SelectVoice('Microsoft David Desktop')
    $voice.Rate = -2
    $voice.SetOutputToWaveFile((Join-Path $scratch 'MemoryEchoDry.wav'))
    $voice.Speak('Are you listening?')
} finally { $voice.Dispose() }
python (Join-Path $PSScriptRoot 'BuildMemoryEcho.py')
if ($LASTEXITCODE -ne 0) { throw 'Memory echo processing failed.' }
