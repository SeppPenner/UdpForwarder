@ECHO.Publishing self contained for win-x64...
rd /s /q src\UdpForwarder\publish 2>nul
cd src\UdpForwarder
dotnet publish -c Release --output publish/ -r win-x64 --self-contained true
del /q publish\*.pdb
@ECHO.Build successful. The content of src\UdpForwarder\publish belongs into Windows-x64.zip of the release.
@ECHO.Press any key to exit.
pause