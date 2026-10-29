$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Speech
$projectRoot = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$audioOutput = Join-Path $projectRoot 'Assets/Audio/Sequence8'
[System.IO.Directory]::CreateDirectory($audioOutput) | Out-Null
$lines = Get-Content (Join-Path $PSScriptRoot 'step8-lines.json') -Raw -Encoding UTF8 | ConvertFrom-Json
foreach ($line in $lines) {
    $speaker = New-Object System.Speech.Synthesis.SpeechSynthesizer
    try {
        $speaker.SelectVoice(('Microsoft {0} Desktop' -f $line.voice))
        $speaker.Rate = -1
        $speaker.SetOutputToWaveFile((Join-Path $audioOutput ($line.id + '.wav')))
        $speaker.Speak($line.text)
    } finally { $speaker.Dispose() }
}
Write-Output ('Generated {0} speech clips.' -f $lines.Count)
