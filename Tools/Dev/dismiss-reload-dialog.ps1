# Unity가 띄우는 「The open scene(s) have been modified externally」 창의 Reload 단추를 누른다.
# 키보드 입력을 흉내 내지 않고 단추에 직접 알린다. 사람이 쓰는 창의 포커스와 NumLock을 건드리지 않는다.
# 사용: powershell -NoProfile -ExecutionPolicy Bypass -File Tools/Dev/dismiss-reload-dialog.ps1 -ProjectPath <프로젝트 폴더> [-WatchSeconds <초>]
param([Parameter(Mandatory = $true)][string]$ProjectPath, [int]$WatchSeconds = 0)

Add-Type @"
using System;using System.Text;using System.Runtime.InteropServices;
public class UnityDialogWin{
 delegate bool P(IntPtr h,IntPtr l);
 [DllImport("user32.dll")] static extern bool EnumWindows(P p,IntPtr l);
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr h,StringBuilder s,int n);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string cls,string text);
 [DllImport("user32.dll")] static extern int GetDlgCtrlID(IntPtr h);
 [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h,uint m,IntPtr w,IntPtr l);
 public static bool PressReload(uint editorPid){
  bool pressed=false;
  EnumWindows((h,l)=>{
   uint pid;GetWindowThreadProcessId(h,out pid);
   if(pid!=editorPid)return true;
   var title=new StringBuilder(256);GetWindowText(h,title,256);
   if(!title.ToString().StartsWith("The open scene"))return true;
   IntPtr button=FindWindowEx(h,IntPtr.Zero,"Button","Reload");
   if(button!=IntPtr.Zero){PostMessage(h,0x0111,(IntPtr)GetDlgCtrlID(button),button);pressed=true;}
   return true;
  },IntPtr.Zero);
  return pressed;
 }
}
"@

$project = $ProjectPath.Replace('\', '/')
$editor = Get-CimInstance Win32_Process -Filter "Name='Unity.exe'" |
    Where-Object { "$($_.CommandLine)".Replace('\', '/') -like "*-projectpath $project*" -and $_.CommandLine -notlike '*AssetImport*' } |
    Select-Object -First 1
if (-not $editor) { 'editor not found'; exit 1 }

$deadline = (Get-Date).AddSeconds($WatchSeconds)
do {
    if ([UnityDialogWin]::PressReload([uint32]$editor.ProcessId)) { 'dismissed' }
    if ($WatchSeconds -gt 0) { Start-Sleep -Milliseconds 500 }
} while ((Get-Date) -lt $deadline)
