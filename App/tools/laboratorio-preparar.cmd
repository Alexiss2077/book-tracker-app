@echo off
rem Servidor de Book Tracker para el laboratorio fisico (ver RC/laboratorio_fisico/README.md)
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0servidor-laboratorio.ps1" -Accion preparar
