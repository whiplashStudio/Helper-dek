# H.E.L.P.E.R. native Windows edition. Requires only built-in Windows PowerShell.
$ErrorActionPreference = "Stop"
$AppName = "H.E.L.P.E.R."
$Version = "1.1.0"
$Root = Split-Path -Parent $MyInvocation.MyCommand.Path
$Data = Join-Path $Root "HELPER_DATA"
$ProjectsPath = Join-Path $Data "PROJECTS"
$SystemPath = Join-Path $Data "SYSTEM"
$NL = [Environment]::NewLine
try { [Console]::OutputEncoding = [Text.Encoding]::UTF8; $Host.UI.RawUI.WindowTitle = "$AppName - Facility Project Archive" } catch {}
function FrameText([string]$Text, [string]$Color = "Gray") {
    $max = $script:UiWidth - 4
    if ($Text.Length -gt $max) { $Text = $Text.Substring(0,$max) }
    Write-Host ("| " + $Text.PadRight($max) + " |") -ForegroundColor $Color
}
function Header([string]$Section, $Project = $null) {
    Clear-Host
    try { $script:UiWidth = [Math]::Max(76, [Math]::Min(150, $Host.UI.RawUI.WindowSize.Width - 2)) } catch { $script:UiWidth = 100 }
    $border = "-" * ($script:UiWidth - 2)
    Write-Host ("+" + $border + "+") -ForegroundColor DarkGray
    FrameText ("H.E.L.P.E.R.  //  FACILITY ARCHIVE CONTROL") "DarkYellow"
    Write-Host ("+" + $border + "+") -ForegroundColor DarkGray
    FrameText ("NODE: LOCAL ARCHIVE     VERSION: " + $Version + "     STATUS: ONLINE") "DarkGreen"
    if ($null -ne $Project) {
        FrameText ("ACTIVE PROJECT: " + $Project.name) "Gray"
    } else {
        FrameText "ACTIVE PROJECT: NONE" "DarkGray"
    }
    FrameText ("CURRENT MODULE: " + $Section.ToUpperInvariant()) "White"
    Write-Host ("+" + $border + "+") -ForegroundColor DarkGray
    Write-Host ""
}
function Say([string]$Text, [string]$Kind = "info") {
    $c = if ($Kind -eq "ok") { "Green" } elseif ($Kind -eq "error") { "Red" } else { "Gray" }
    Write-Host ("  >> " + $Text) -ForegroundColor $c
}
function Pause-UI { [void](Read-Host "PRESS ENTER TO CONTINUE") }
function Ask([string]$Prompt) {
    do { $v = (Read-Host $Prompt).Trim(); if (-not $v) { Say "A value is required." "error" } } while (-not $v)
    return $v
}
function Confirm([string]$Prompt) { return ((Read-Host "$Prompt [Y/N]").Trim().ToUpperInvariant() -eq "Y") }
function SafeName([string]$Value) {
    $v = [regex]::Replace($Value.Trim(), '[^a-zA-Z0-9 _().-]', '').Trim(' ','.')
    if (-not $v) { $v = "Untitled" }; if ($v.Length -gt 64) { $v = $v.Substring(0,64) }; return $v
}
function TimeStamp { return Get-Date -Format "yyyyMMdd_HHmmss" }
function SaveJson($Path, $Object) {
    $parent = Split-Path -Parent $Path
    if (-not (Test-Path -LiteralPath $parent)) { New-Item -ItemType Directory -Path $parent -Force | Out-Null }
    $json = ConvertTo-Json -InputObject $Object -Depth 12
    [IO.File]::WriteAllText($Path, $json, (New-Object Text.UTF8Encoding($false)))
}
function ReadJson($Path, $Default) {
    if (-not (Test-Path -LiteralPath $Path)) { return $Default }
    try { return (Get-Content -LiteralPath $Path -Raw -Encoding UTF8 | ConvertFrom-Json) } catch { return $Default }
}
function Folders($Project) {
    return @{ logs=(Join-Path $Project.path "logs"); sound_reports=(Join-Path $Project.path "sound_reports"); blueprints=(Join-Path $Project.path "blueprints"); images=(Join-Path $Project.path "images") }
}
function Init {
    foreach ($p in @($ProjectsPath,$SystemPath)) { if (-not (Test-Path -LiteralPath $p)) { New-Item -ItemType Directory -Path $p -Force | Out-Null } }
    $settings = Join-Path $SystemPath "settings.json"
    if (-not (Test-Path -LiteralPath $settings)) { SaveJson $settings ([ordered]@{version=$Version;created=(Get-Date).ToString("o")}) }
}
function GetProjects {
    $out = @()
    foreach ($dir in (Get-ChildItem -LiteralPath $ProjectsPath -Directory)) {
        $meta = ReadJson (Join-Path $dir.FullName "project.json") $null
        if ($null -ne $meta -and $meta.id) { $meta | Add-Member -NotePropertyName path -NotePropertyValue $dir.FullName -Force; $out += $meta }
    }
    return @($out | Sort-Object name)
}
function UpdateProject($Project) {
    $Project.updated = (Get-Date).ToString("o")
    SaveJson (Join-Path $Project.path "project.json") ([ordered]@{id=$Project.id;name=$Project.name;description=$Project.description;created=$Project.created;updated=$Project.updated})
}
function GetFiles([string]$Folder, [string[]]$Extensions = @()) {
    if (-not (Test-Path -LiteralPath $Folder)) { return @() }
    $items = @(Get-ChildItem -LiteralPath $Folder -File | Sort-Object Name)
    if ($Extensions.Count -gt 0) { $items = @($items | Where-Object { $Extensions -contains $_.Extension.ToLowerInvariant() }) }
    return $items
}
function PickFile($Items, [string]$Label) {
    if (@($Items).Count -eq 0) { Say "NO $($Label.ToUpperInvariant()) FOUND."; Pause-UI; return $null }
    for ($i=0; $i -lt @($Items).Count; $i++) {
        Write-Host (" [{0:00}] " -f ($i+1)) -ForegroundColor DarkYellow -NoNewline
        Write-Host $Items[$i].Name -ForegroundColor White -NoNewline
        Write-Host (" ({0:N0} bytes)" -f $Items[$i].Length) -ForegroundColor DarkGray
    }
    $n=0; $raw=Read-Host "SELECT NUMBER OR 0 TO RETURN"
    if ([int]::TryParse($raw,[ref]$n) -and $n -ge 1 -and $n -le @($Items).Count) { return $Items[$n-1] }; return $null
}
function SourceFile {
    $raw=(Read-Host "PASTE FULL FILE PATH (blank to cancel)").Trim().Trim('"')
    if (-not $raw) { return $null }; if (-not (Test-Path -LiteralPath $raw -PathType Leaf)) { Say "FILE NOT FOUND." "error"; return $null }; return Get-Item -LiteralPath $raw
}
function ImportFile($Source,[string]$Destination) {
    if (-not (Test-Path -LiteralPath $Destination)) { New-Item -ItemType Directory -Path $Destination -Force | Out-Null }
    $target=Join-Path $Destination $Source.Name
    if (Test-Path -LiteralPath $target) { $target=Join-Path $Destination ($Source.BaseName+"_"+(TimeStamp)+$Source.Extension) }
    Copy-Item -LiteralPath $Source.FullName -Destination $target; return $target
}
function NewProject {
    Header "PROJECT REGISTRATION"
    $name=Ask "PROJECT NAME"; $desc=Read-Host "DESCRIPTION (OPTIONAL)"
    $path=Join-Path $ProjectsPath ((SafeName $name)+"_"+([guid]::NewGuid().ToString("N").Substring(0,6)))
    $p=[pscustomobject]@{id=([guid]::NewGuid().ToString("N").Substring(0,12).ToUpperInvariant());name=$name;description=$desc;created=(Get-Date).ToString("o");updated=(Get-Date).ToString("o");path=$path}
    foreach ($folder in (Folders $p).Values) { New-Item -ItemType Directory -Path $folder -Force | Out-Null }
    UpdateProject $p; Say "PROJECT REGISTERED." "ok"; Pause-UI; return $p
}
function SelectProject {
    while ($true) {
        $items=@(GetProjects); Header "PROJECT DIRECTORY"
        if ($items.Count -eq 0) { Say "NO PROJECTS REGISTERED." }
        for ($i=0;$i -lt $items.Count;$i++) { Write-Host (" [{0:00}] {1}" -f ($i+1),$items[$i].name) -ForegroundColor White; if ($items[$i].description) { Write-Host "      $($items[$i].description)" -ForegroundColor DarkGray } }
        Write-Host ""; Write-Host " [N] NEW PROJECT"; Write-Host " [0] RETURN"
        $choice=(Read-Host "SELECT ENTRY").Trim().ToUpperInvariant(); if ($choice -eq "0") { return $null }; if ($choice -eq "N") { return NewProject }
        $n=0; if ([int]::TryParse($choice,[ref]$n) -and $n -ge 1 -and $n -le $items.Count) { return $items[$n-1] }
        Say "INVALID SELECTION." "error"; Pause-UI
    }
}
function Logs($Project) {
    $folder=(Folders $Project).logs
    while ($true) {
        Header "LOG DATABASE" $Project
        Write-Host " [1] VIEW LOGS"; Write-Host " [2] CREATE LOG"; Write-Host " [3] DELETE LOG"; Write-Host " [0] RETURN"
        $c=Read-Host "COMMAND"; if ($c -eq "0") { return }
        if ($c -eq "1") {
            Header "LOG RECORDS" $Project; $f=PickFile (GetFiles $folder @(".txt",".md")) "logs"
            if ($null -ne $f) { Header ("LOG / "+$f.Name) $Project; Get-Content -LiteralPath $f.FullName -Encoding UTF8; Pause-UI }
        } elseif ($c -eq "2") {
            Header "NEW LOG RECORD" $Project; $title=Ask "LOG TITLE"; $cat=Read-Host "CATEGORY (OPTIONAL)"; if (-not $cat) {$cat="GENERAL"}
            Write-Host "TYPE CONTENT. Enter a single period on a new line to finish." -ForegroundColor DarkGray
            $body=@(); while ($true) {$row=Read-Host; if ($row -eq ".") {break}; $body+= $row}
            $text="$AppName / PROJECT LOG"+$NL+"TITLE: $title"+$NL+"CATEGORY: $cat"+$NL+"CREATED: "+(Get-Date).ToString("o")+$NL+("="*60)+$NL+($body -join $NL)+$NL
            $file=Join-Path $folder ((TimeStamp)+"_"+(SafeName $title)+".txt"); [IO.File]::WriteAllText($file,$text,(New-Object Text.UTF8Encoding($false)))
            UpdateProject $Project; Say "LOG CREATED." "ok"; Pause-UI
        } elseif ($c -eq "3") {
            Header "DELETE LOG" $Project; $f=PickFile (GetFiles $folder @(".txt",".md")) "logs"
            if ($null -ne $f -and (Confirm "DELETE $($f.Name)?")) {Remove-Item -LiteralPath $f.FullName;UpdateProject $Project;Say "LOG DELETED." "ok";Pause-UI}
        }
    }
}
function Sounds($Project) {
    $folder=(Folders $Project).sound_reports
    while ($true) {
        Header "SOUND REPORT ARCHIVE" $Project
        Write-Host " [1] LIST / OPEN REPORT"; Write-Host " [2] CREATE REPORT"; Write-Host " [3] DELETE REPORT"; Write-Host " [0] RETURN"
        $c=Read-Host "COMMAND"; if ($c -eq "0") {return}
        if ($c -eq "1") {
            Header "SOUND REPORT RECORDS" $Project; $f=PickFile (GetFiles $folder @(".json")) "sound reports"
            if ($null -ne $f) {
                $r=ReadJson $f.FullName $null; Header "SOUND REPORT DETAILS" $Project
                Write-Host "TITLE: $($r.title)"; Write-Host "CREATED: $($r.created)"; Write-Host ""; Write-Host $r.notes
                if ($r.audio_file) {$audio=Join-Path $folder $r.audio_file;if (Test-Path -LiteralPath $audio) {if (Confirm "OPEN AUDIO IN DEFAULT PLAYER") {Start-Process -FilePath $audio}}}
                Pause-UI
            }
        } elseif ($c -eq "2") {
            Header "CREATE SOUND REPORT" $Project; $title=Ask "REPORT TITLE"
            Write-Host "TYPE NOTES. Enter a single period on a new line to finish." -ForegroundColor DarkGray
            $notes=@();while($true){$row=Read-Host;if($row -eq "."){break};$notes+=$row}
            $audioName=""
            if (Confirm "ATTACH AUDIO FILE") {$src=SourceFile;if($null -ne $src){$audioName=Split-Path -Leaf (ImportFile $src $folder)}}
            $r=[ordered]@{title=$title;created=(Get-Date).ToString("o");notes=($notes -join $NL);audio_file=$audioName}
            SaveJson (Join-Path $folder ((TimeStamp)+"_"+(SafeName $title)+".json")) $r
            UpdateProject $Project;Say "SOUND REPORT CREATED." "ok";Pause-UI
        } elseif ($c -eq "3") {
            Header "DELETE SOUND REPORT" $Project;$f=PickFile (GetFiles $folder @(".json")) "sound reports"
            if ($null -ne $f -and (Confirm "DELETE $($f.Name)?")) {
                $r=ReadJson $f.FullName $null;Remove-Item -LiteralPath $f.FullName
                if ($r.audio_file) {$audio=Join-Path $folder $r.audio_file;if((Test-Path -LiteralPath $audio) -and (Confirm "ALSO DELETE ATTACHED AUDIO")){Remove-Item -LiteralPath $audio}}
                UpdateProject $Project;Say "REPORT DELETED." "ok";Pause-UI
            }
        }
    }
}
function Media($Project,[string]$Kind) {
    $folder=(Folders $Project)[$Kind];$label=if($Kind -eq "blueprints"){"BLUEPRINTS"}else{"IMAGE ARCHIVE"}
    while($true){
        Header "$label / ARCHIVE" $Project;Write-Host " [1] LIST / OPEN";Write-Host " [2] IMPORT FILE";Write-Host " [3] DELETE FILE";Write-Host " [0] RETURN"
        $c=Read-Host "COMMAND";if($c -eq "0"){return}
        if($c -eq "1"){Header "$label / RECORDS" $Project;$f=PickFile (GetFiles $folder) $Kind;if($null -ne $f){Start-Process -FilePath $f.FullName;Say "OPENED IN DEFAULT VIEWER.";Pause-UI}}
        elseif($c -eq "2"){Header "$label / IMPORT" $Project;$src=SourceFile;if($null -ne $src){$target=ImportFile $src $folder;UpdateProject $Project;Say ("IMPORTED: "+(Split-Path -Leaf $target)) "ok";Pause-UI}}
        elseif($c -eq "3"){Header "$label / DELETE" $Project;$f=PickFile (GetFiles $folder) $Kind;if($null -ne $f -and (Confirm "PERMANENTLY DELETE $($f.Name)?")){Remove-Item -LiteralPath $f.FullName;UpdateProject $Project;Say "FILE DELETED." "ok";Pause-UI}}
    }
}
function ProjectSettings($Project) {
    while($true){
        Header "PROJECT SETTINGS" $Project;Write-Host "NAME: $($Project.name)";Write-Host "DESCRIPTION: $($Project.description)";Write-Host "CREATED: $($Project.created)"
        Write-Host "";Write-Host " [1] RENAME PROJECT";Write-Host " [2] EDIT DESCRIPTION";Write-Host " [3] SHOW STORAGE LOCATION";Write-Host " [4] DELETE PROJECT";Write-Host " [0] RETURN"
        $c=Read-Host "COMMAND";if($c -eq "0"){return}
        if($c -eq "1"){$Project.name=Ask "NEW PROJECT NAME";UpdateProject $Project;Say "NAME UPDATED." "ok";Pause-UI}
        elseif($c -eq "2"){$Project.description=Read-Host "NEW DESCRIPTION";UpdateProject $Project;Say "DESCRIPTION UPDATED." "ok";Pause-UI}
        elseif($c -eq "3"){Write-Host $Project.path -ForegroundColor Cyan;Pause-UI}
        elseif($c -eq "4" -and (Confirm "DELETE PROJECT AND ALL ITS FILES? THIS CANNOT BE UNDONE")){Remove-Item -LiteralPath $Project.path -Recurse -Force;Say "PROJECT DELETED." "ok";Pause-UI;return}
    }
}
function Workspace($Project) {
    while($true){
        Header "PROJECT WORKSPACE" $Project;$f=Folders $Project;$counts=@{}
        foreach($k in $f.Keys){$counts[$k]=@(GetFiles $f[$k]).Count}
        FrameText ("PROJECT ID: " + $Project.id) "DarkGray"
        Write-Host ""
        Write-Host "   ARCHIVE INDEX" -ForegroundColor DarkGreen
        Write-Host ("   LOG RECORDS       : {0,-6} SOUND REPORTS : {1}" -f $counts.logs,$counts.sound_reports) -ForegroundColor Gray
        Write-Host ("   BLUEPRINT FILES   : {0,-6} IMAGE FILES   : {1}" -f $counts.blueprints,$counts.images) -ForegroundColor Gray
        Write-Host ""
        Write-Host "   MODULE ACCESS" -ForegroundColor DarkGreen
        Write-Host "   [01]  LOG DATABASE" -ForegroundColor Gray
        Write-Host "   [02]  SOUND REPORTS" -ForegroundColor Gray
        Write-Host "   [03]  BLUEPRINT ARCHIVE" -ForegroundColor Gray
        Write-Host "   [04]  IMAGE ARCHIVE" -ForegroundColor Gray
        Write-Host "   [05]  PROJECT SETTINGS" -ForegroundColor Gray
        Write-Host "   [00]  CLOSE PROJECT" -ForegroundColor DarkGray
        $c=Read-Host "   ENTER COMMAND";if($c -eq "0" -or $c -eq "00"){return}
        elseif($c -eq "1" -or $c -eq "01"){Logs $Project}elseif($c -eq "2" -or $c -eq "02"){Sounds $Project}elseif($c -eq "3" -or $c -eq "03"){Media $Project "blueprints"}elseif($c -eq "4" -or $c -eq "04"){Media $Project "images"}elseif($c -eq "5" -or $c -eq "05"){ProjectSettings $Project}
    }
}
function Main {
    Init
    while($true){
        Header "MAIN CONTROL"
        FrameText "ARCHIVE SERVICES" "DarkGreen"
        Write-Host ""
        Write-Host "   [01]  PROJECT DIRECTORY" -ForegroundColor Gray
        Write-Host "   [02]  SYSTEM INFORMATION" -ForegroundColor Gray
        Write-Host "   [00]  SHUT DOWN" -ForegroundColor DarkGray
        Write-Host ""
        Write-Host ("   " + ("-" * [Math]::Min(44,($script:UiWidth - 8)))) -ForegroundColor DarkGray
        $c=Read-Host "   ENTER COMMAND"
        if($c -eq "0"){Clear-Host;Write-Host $AppName -ForegroundColor DarkYellow;Write-Host "SESSION CLOSED. PROJECT DATA RETAINED." -ForegroundColor Gray;return}
        elseif($c -eq "1"){$p=SelectProject;if($null -ne $p){Workspace $p}}
        elseif($c -eq "2"){Header "SYSTEM INFORMATION";Write-Host "APPLICATION: $AppName";Write-Host "VERSION: $Version";Write-Host "POWERSHELL: $($PSVersionTable.PSVersion)";Write-Host "DATA STORE: $Data";Write-Host "REGISTERED PROJECTS: $(@(GetProjects).Count)";Pause-UI}
    }
}
try { Main } catch { Write-Host "SYSTEM ERROR: $($_.Exception.Message)" -ForegroundColor Red;Write-Host "Your project data has been left in place." -ForegroundColor Gray;Read-Host "Press ENTER to close" | Out-Null }
