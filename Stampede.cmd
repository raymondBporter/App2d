@echo off
pushd "%~dp0"
dotnet run --project App2d -- --wild
popd
