@ECHO.Publishing self contained for linux-x64...
rd /s /q src\UdpForwarder\publish 2>nul
cd src\UdpForwarder
dotnet publish -c Release --output publish/ -r linux-x64 --self-contained true
del /q publish\*.pdb
@ECHO.Build successful. The content of src\UdpForwarder\publish belongs into Linux-x64.zip of the release.
@ECHO.Press any key to exit.
pause