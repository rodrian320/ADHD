$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Speech
$projectRoot = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$audioRoot = Join-Path $projectRoot 'Assets/Audio/Prototype/Homework'
$manifest = Get-Content (Join-Path $PSScriptRoot 'VoiceManifest.json') -Raw -Encoding UTF8 | ConvertFrom-Json
foreach ($line in $manifest) {
    $synth = New-Object System.Speech.Synthesis.SpeechSynthesizer
    try {
        if ($line.role -eq 'Aaron') { $synth.SelectVoice('Microsoft David Desktop'); $synth.Rate = 0 }
        else { $synth.SelectVoice('Microsoft Zira Desktop'); $synth.Rate = -1 }
        $synth.SetOutputToWaveFile((Join-Path $audioRoot ($line.id + '.wav')))
        if ($line.role -eq 'Mom') {
            $escaped = [System.Security.SecurityElement]::Escape($line.text)
            $synth.SpeakSsml('<speak version="1.0" xmlns="http://www.w3.org/2001/10/synthesis" xml:lang="en-US"><break time="1000ms"/>' + $escaped + '</speak>')
        } else { $synth.Speak([string]$line.text) }
    } finally { $synth.Dispose() }
}
Write-Output ('Generated ' + $manifest.Count + ' temporary English voice clips.')
