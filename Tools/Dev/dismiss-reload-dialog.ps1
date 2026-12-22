# 브랜치를 바꾼 뒤 Unity가 띄우는 「The open scene(s) have been modified externally」 창을 Enter로 닫는다.
# 사용: powershell -NoProfile -ExecutionPolicy Bypass -File Tools/Dev/dismiss-reload-dialog.ps1 -ProjectPath <프로젝트 폴더>
param([Parameter(Mandatory = $true)][string]$ProjectPath)

Add-Type @"
using System;using System.Text;using System.Runtime.InteropServices;
public class UnityDialogWin{
 public delegate bool P(IntPtr h,IntPtr l);
 [DllImport("user32.dll")] public static extern bool EnumWindows(P p,IntPtr l);
 [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] public static extern int GetWindowText(IntPtr h,StringBuilder s,int n);
 [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
}
"@

$editor = Get-CimInstance Win32_Process -Filter "Name='Unity.exe'" |
    Where-Object { $_.CommandLine.Replace("\", "/") -like "*-projectpath $($ProjectPath.Replace("\", "/"))*" -and $_.CommandLine -notlike '*AssetImport*' } |
    Select-Object -First 1
if (-not $editor) { 'editor not found'; exit 1 }

$script:target = [IntPtr]::Zero
$editorPid = [uint32]$editor.ProcessId
[UnityDialogWin]::EnumWindows({
    param($h, $l)
    $p = 0
    [void][UnityDialogWin]::GetWindowThreadProcessId($h, [ref]$p)
    if ($p -eq $editorPid -and [UnityDialogWin]::IsWindowVisible($h)) {
        $sb = New-Object System.Text.StringBuilder 256
        [void][UnityDialogWin]::GetWindowText($h, $sb, 256)
        if ($sb.ToString() -like 'The open scene*') { $script:target = $h }
    }
    $true
}, [IntPtr]::Zero) | Out-Null

if ($script:target -eq [IntPtr]::Zero) { 'none'; exit 0 }
[void][UnityDialogWin]::SetForegroundWindow($script:target)
Start-Sleep -Milliseconds 400
(New-Object -ComObject WScript.Shell).SendKeys('{ENTER}')
'dismissed'
