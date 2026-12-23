@echo off
setlocal
cd /d "%~dp0"
set "extrair=%SystemRoot%\System32\tar.exe"
if not exist jogo mkdir jogo
if exist pacote\base.000 (
  echo Preparando o Space Trauma pela primeira vez...
  copy /b pacote\base.000+pacote\base.001+pacote\base.002+pacote\base.003 pacote\base.zip >nul || goto erro
  "%extrair%" -xf pacote\base.zip -C jogo || goto erro
  del pacote\base.000 pacote\base.001 pacote\base.002 pacote\base.003 pacote\base.zip
)
if exist pacote\atualizacao.zip (
  "%extrair%" -xf pacote\atualizacao.zip -C jogo || goto erro
  del pacote\atualizacao.zip
)
start "" "%~dp0jogo\SpaceTrauma.exe"
exit /b 0
:erro
echo Nao consegui preparar o jogo. Feche o jogo se ele estiver aberto e tente de novo.
pause
exit /b 1
