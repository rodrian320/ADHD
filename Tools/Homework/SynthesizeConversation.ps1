$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Speech
$projectRoot = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$audioRoot = Join-Path $projectRoot 'Assets/Audio/Prototype/Homework/Conversation'
New-Item -ItemType Directory -Force $audioRoot | Out-Null
$manifest = Get-Content (Join-Path $PSScriptRoot 'ConversationVoiceManifest.json') -Raw -Encoding UTF8 | ConvertFrom-Json
foreach ($line in $manifest) {
    $synth = New-Object System.Speech.Synthesis.SpeechSynthesizer
    try {
        $synth.SelectVoice('Microsoft David Desktop')
        $synth.Rate = if ($line.role -eq 'Teacher') { -2 } else { 0 }
        $synth.SetOutputToWaveFile((Join-Path $audioRoot ($line.id + '.wav')))
        $synth.Speak([string]$line.text)
    } finally { $synth.Dispose() }
}
Write-Output ('Generated ' + $manifest.Count + ' temporary conversation voice clips.')
