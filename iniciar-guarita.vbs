' Compatibilidade (atalhos antigos): abre o programa novo.
Set sh = CreateObject("WScript.Shell")
pasta = CreateObject("Scripting.FileSystemObject").GetParentFolderName(WScript.ScriptFullName)
sh.Run """" & pasta & "\Controle de Guarita.exe""", 1, False
