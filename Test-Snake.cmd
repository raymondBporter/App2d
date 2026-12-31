@echo off
pushd "%~dp0"
rem Start World 1 at spawn without reading or writing campaign progress.
dotnet run --project App2d --property:BaseOutputPath=bin/Playtest/ -- --level world-1
popd
