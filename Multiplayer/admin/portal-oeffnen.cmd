@echo off
rem Opens the admin portal. This window is the tunnel to the server: close it and the portal is gone.
title Dustline Portal - Fenster offen lassen
start "" /b cmd /c "timeout /t 3 >nul & start http://localhost:7360"
ssh -N -o ExitOnForwardFailure=yes -o ServerAliveInterval=30 -L 7360:127.0.0.1:7360 dustline
pause
