# projet MVC 
dotnet new mvc -n GestionProduits
cd GestionProduits
code .

1. Installer les outils

Dans PowerShell, à la racine du projet :

powershell
dotnet add package Npgsql.EntityFrameworkCore.PostgreSQL
dotnet add package Microsoft.EntityFrameworkCore.Design
dotnet tool install --global dotnet-ef