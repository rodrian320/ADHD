param(
    [string]$NarrationPath = "$PSScriptRoot/../../Builds/Verification/OpeningSequence/Narration.json",
    [string]$OutputFolder = "$PSScriptRoot/../../Assets/Audio/Prototype/TemporaryNarrative/OpeningMeeting",
    [string]$TeacherVoice = 'Microsoft David Desktop',
    [string]$AaronVoice = 'Microsoft David Desktop'
)
# TEMP local synthetic narration for Timeline timing/routing checks; replace with recorded performances.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Speech
$narration = Get-Content -LiteralPath $NarrationPath -Raw -Encoding UTF8 | ConvertFrom-Json
New-Item -ItemType Directory -Path $OutputFolder -Force | Out-Null
$synth = New-Object System.Speech.Synthesis.SpeechSynthesizer
try {
    foreach ($line in $narration.lines) {
        $target = Join-Path $OutputFolder $line.file
        if (Test-Path -LiteralPath $target) { continue }
        $synth.SelectVoice($(if ($line.role -eq 'Teacher') { $TeacherVoice } else { $AaronVoice }))
        $synth.Rate = $(if ($line.role -eq 'Teacher') { 0 } else { 1 })
        $synth.SetOutputToWaveFile($target)
        $synth.Speak($line.text)
        $synth.SetOutputToNull()
        Write-Output $line.file
    }
}
finally { $synth.Dispose() }
