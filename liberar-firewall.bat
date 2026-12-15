@echo off
rem Rode UMA vez, como administrador, nos PCs que vao servir os dados (ex.: o da guarita). Libera a porta 3000 para os outros PCs.
net session >nul 2>&1 || (echo Clique com o botao direito e escolha "Executar como administrador". & pause & exit /b 1)
netsh advfirewall firewall delete rule name="Controle de Guarita" >nul 2>&1
netsh advfirewall firewall add rule name="Controle de Guarita" dir=in action=allow protocol=TCP localport=3000 profile=domain,private
echo Pronto: porta 3000 liberada.
pause
