@echo off
rem Windows'un kendi derleyicisi; ek kurulum gerekmez.
cd /d "%~dp0.."
set F=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319
"%F%\csc.exe" /nologo /codepage:65001 /target:winexe /platform:x64 /optimize+ /win32icon:uygulama\simge.ico /out:AdaBar.exe /lib:"%F%\WPF" ^
 /r:PresentationFramework.dll /r:PresentationCore.dll /r:WindowsBase.dll /r:"%F%\System.Xaml.dll" /r:System.Web.Extensions.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:Microsoft.CSharp.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /r:System.Core.dll ^
 /resource:uygulama\gorunum.xaml,gorunum.xaml /resource:uygulama\ayarlar.xaml,ayarlar.xaml /resource:uygulama\evrak.xaml,evrak.xaml /resource:uygulama\Tema.xaml,Tema.xaml /resource:uygulama\font\yazi.resources,AdaBar.g.resources /resource:uygulama\simgeler.gz,simgeler.gz uygulama\*.cs
