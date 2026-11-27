@echo off
rem Lanza la app companera (voz) y el juego via bb-launcher-steam con un solo doble clic.
setlocal
set "ROOT=%~dp0"

rem La companera ya no abre ventana propia (WinExe) y se cierra sola con el juego,
rem asi que este start ya no puede dejar una segunda instancia viva detras.
start "Unseen Banner Companion" /D "%ROOT%companion\bin\Debug\net8.0" "%ROOT%companion\bin\Debug\net8.0\TheUnseenBanner.Companion.exe"

rem bb-launcher-steam es una herramienta de consola de desarrollo: escribe su arranque
rem (GAMEPATH, plugins, puerto del debugger de Coherent) en una ventana negra que no
rem dice nada util durante una partida y que puede quedarse con el foco del teclado
rem antes de que exista la ventana del juego. /MIN la arranca minimizada y SIN activarla,
rem que es lo que resuelve el foco; sigue en la barra de tareas para cuando algo falle.
rem No se oculta del todo a proposito: la primera ventana de un proceso hereda el modo
rem de presentacion del lanzador, asi que esconder la consola puede esconder tambien la
rem ventana del juego. El jugador no ve nunca esto: install.bat escribe su propio
rem play-unseen-banner.bat, que arranca por Steam y no usa este lanzador.
start "Battle Brothers" /MIN /D "%ROOT%Battle Brothers\win32" "%ROOT%Battle Brothers\win32\bb-launcher-steam.exe"
