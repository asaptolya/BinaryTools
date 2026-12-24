param([string]$Executable = (Join-Path $PSScriptRoot 'bin\BinaryTools.exe'))
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms
$asm = [Reflection.Assembly]::LoadFile((Resolve-Path $Executable).Path)
$instance = [Reflection.BindingFlags]'Instance,Public,NonPublic'
$static = [Reflection.BindingFlags]'Static,Public,NonPublic'
$prefType = $asm.GetType('WidgetPrefs', $true)
$readerType = $asm.GetType('Reader', $true)
$dialogType = $asm.GetType('SettingsDialog', $true)
$getPrefs = $prefType.GetMethod('Load', $static, $null, [type[]]@([string]), $null)
$savePrefs = $prefType.GetMethod('Save', $instance, $null, [type[]]@([string]), $null)
function Check($ok, [string]$message) { if (!$ok) { throw $message } }
function Read-Field($obj, [string]$name) { $obj.GetType().GetField($name, $instance).GetValue($obj) }
function Render-Settings($prefs) { [Activator]::CreateInstance($dialogType, [object[]]@($prefs.psobject.BaseObject)) }
function Find-Texts($control) {
    foreach($child in $control.Controls) {
        if ($child.Text) { $child.Text }
        if ($child.HasChildren) { Find-Texts $child }
    }
}
function Click-DialogButton($dialog, [string]$text) {
    $buttons = @($dialog.Controls | Where-Object { $_ -is [System.Windows.Forms.Button] -and $_.Text -eq $text })
    Check ($buttons.Length -eq 1) "Missing button: $text"
    $buttons[0].GetType().GetMethod('OnClick', $instance).Invoke($buttons[0], @([EventArgs]::Empty))
}
function Check-Decode($reader, $lang) {
    $raw = Read-Field $reader 'raw'; $result = Read-Field $reader 'result'
    $raw.Text = 'BIN: 01000001 DEC: 066 HEX: 43'
    $readerType.GetMethod('ShowDecoded',$instance).Invoke($reader,$null)
    Check ($result.Text -eq 'ABC') "Mixed decode failed in $lang"
    $label = (Read-Field $reader 'status').Text
    Check ($label.StartsWith(@{'en'='Mixed (labels):';'ru'='Смешанный (метки):'}[$lang])) 'Mixed-base status not localized.'
    $raw.Text = '41'
    $readerType.GetMethod('ShowDecoded',$instance).Invoke($reader,$null)
    Check ((Read-Field $reader 'status').Text.Contains(@{'en'='possibilities';'ru'='возможны'}[$lang])) 'Ambiguous input warning not localized.'
    $raw.Text = ''
    $readerType.GetMethod('ShowDecoded',$instance).Invoke($reader,$null)
    Check ((Read-Field $reader 'status').Text -eq @{'en'='Enter some code.';'ru'='Введите код.'}[$lang]) 'Localized error missing.'
}
$path = Join-Path ([IO.Path]::GetTempPath()) ('BinaryTools-language-' + [Guid]::NewGuid().ToString('N') + '.txt')
$form = $null; $tray = $null; $dlg = $null
try {
    $p = $getPrefs.Invoke($null,@([string]$path))
    Check ($p.Language -eq 'en') 'A fresh profile must start in English.'
    [IO.File]::WriteAllText($path, "Radix=16`r`nScalePercent=90`r`nLanguage=fr`r`n")
    $p = $getPrefs.Invoke($null,@([string]$path))
    Check ($p.Language -eq 'en' -and $p.Radix -eq 16) 'Unknown language or old prefs migration failed.'
    [IO.File]::WriteAllText($path, "Radix=16`r`nScalePercent=90`r`n")
    $p = $getPrefs.Invoke($null,@([string]$path))
    Check ($p.Language -eq 'en' -and $p.ScalePercent -eq 90) 'Legacy settings were not preserved.'
    $form = [Activator]::CreateInstance($readerType,$instance,$null,[object[]]@($false,$p.psobject.BaseObject),$null)
    $form.PreviewMode = $true
    $tray = $readerType.GetMethod('BuildTrayMenu',$instance).Invoke($form,$null)
    Check ($tray.Items[0].Text -eq 'Open Binary Tools' -and $tray.Items[3].Text -eq 'Settings') 'Tray did not default to English.'
    Check ((Find-Texts $form) -contains '01  /  Encode text') 'English widget missing.'
    Check-Decode $form 'en'
    $dlg = Render-Settings $p
    $language = $dlg.Controls['Language']
    Check ($language.SelectedIndex -eq 0 -and $language.SelectedItem -eq 'English') 'Selector did not default to English.'
    $language.SelectedIndex = 1
    Check ((Find-Texts $dlg) -contains 'Настройки виджета') 'Settings did not switch live.'
    Check ((Find-Texts $dlg) -contains 'Сворачивать в системный трей') 'Toggle caption did not switch live.'
    Check ((Read-Field $dlg 'accent').Items[0].ToString() -eq 'Мятный') 'Accent names did not switch.'
    Click-DialogButton $dlg 'Сохранить'
    Check ($dlg.DialogResult -eq 'OK') 'Save did not return OK.'
    $r = $dlg.Result; $dlg.Dispose(); $dlg=$null
    Check ($r.Language -eq 'ru' -and $r.Radix -eq 16 -and $r.ScalePercent -eq 90) 'Language change altered unrelated settings.'
    $readerType.GetField('prefs',$instance).SetValue($form,$r.psobject.BaseObject)
    $readerType.GetMethod('ApplySettings',$instance).Invoke($form,$null)
    Check ((Find-Texts $form) -contains '01  /  Ввод текста') 'Widget did not switch live.'
    Check ($tray.Items[3].Text -eq 'Настройки' -and $tray.Items[5].Text -eq 'Выход') 'Tray did not switch live.'
    Check ((Read-Field $form 'radix').SelectedItem.ToString().Contains('Шестнадцатеричная')) 'Input bases were not translated.'
    Check-Decode $form 'ru'
    $savePrefs.Invoke($r,@([string]$path))
    $p = $getPrefs.Invoke($null,@([string]$path))
    Check ($p.Language -eq 'ru' -and $p.Radix -eq 16) 'Russian choice was not restored.'
    $dlg = Render-Settings $p
    Check ($dlg.Controls['Language'].SelectedIndex -eq 1) 'Reopened settings lost Russian.'
    $dlg.Controls['Language'].SelectedIndex = 0
    Click-DialogButton $dlg 'Cancel'
    Check ($dlg.DialogResult -eq 'Cancel' -and $p.Language -eq 'ru') 'Cancel changed the saved preference.'
    $dlg.Dispose(); $dlg=$null
    $dlg=Render-Settings $p
    $dlg.Controls['Language'].SelectedIndex = 0
    Click-DialogButton $dlg 'Save'
    $savePrefs.Invoke($dlg.Result,@([string]$path))
    Check ($getPrefs.Invoke($null,@([string]$path)).Language -eq 'en') 'Switching back to English did not persist.'
    Write-Host 'Passed: English default, migration, language selector, live labels, tray, decoding/errors, cancel and persistence (EN/RU).'
} finally {
    if($null -ne $dlg){$dlg.Dispose()}
    if($null -ne $tray){$tray.Dispose()}
    if($null -ne $form){$form.Dispose()}
    if([IO.File]::Exists($path)){[IO.File]::Delete($path)}
}
