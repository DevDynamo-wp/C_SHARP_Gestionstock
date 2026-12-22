# projet MVC 
dotnet new mvc -n GestionProduits
cd GestionProduits
code .

1. Installer les outils

Dans PowerShell, à la racine du projet :

powershell
dotnet add package Npgsql.EntityFrameworkCore.PostgreSQL --version 10.0.0
dotnet add package Microsoft.EntityFrameworkCore.Design --version 10.0.0

# migrations

dotnet ef migrations add InitialCreate
dotnet ef database update

# mail
1. Installer MailKit

Dans le dossier du projet :

powershell
dotnet add package MailKit