@echo off
rem Lance tous les tests et produit le rapport d'execution (livrable 15.1-5 du cahier des charges).
rem Double-cliquer sur ce fichier, ou le lancer depuis un terminal.
rem Le rapport est range dans Documentation\Recette\rapport-tests.html (a cote du code).

set ICI=%~dp0
set SORTIE=%ICI%..\Documentation\Recette

dotnet test "%ICI%APCommun.Tests.csproj" --logger "html;LogFileName=rapport-tests.html" --logger "trx;LogFileName=rapport-tests.trx" --results-directory "%SORTIE%"

echo.
echo Rapport : %SORTIE%\rapport-tests.html
pause
