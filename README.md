# MP pentru GTA V

MP include un client Windows pentru conectarea la server și surse pentru integrarea cu Neptune. Clientul pornește GTA V prin fluxul oficial al magazinului sau al launcherului jocului.

## Cerințe de build

- Windows. Comanda de mai jos este documentată pentru SDK .NET `10.0.404`.
- Clientul vizează `net9.0-windows` și folosește WebView2. Proiectele Neptune și Neptune Host vizează `net10.0`.
- Clientul are o dependență de sursă de `OwnMultiplayer/Client.Core`. La compilare, indică locația acelei copii de lucru prin `OwnMultiplayerRoot`.

Din rădăcina surselor, compilează clientul astfel. Înlocuiește calea de exemplu cu locația sursei OwnMultiplayer.

```powershell
dotnet build .\src\client\MP.Client.csproj -c Release "-p:OwnMultiplayerRoot=C:\surse\OwnMultiplayer"
```

## Lista pentru changeset

- `src/client/MP.Client.csproj`
- `src/neptune/NeptuneEvo/NeptuneEvo/Accounts/Autorization/SocialClubGate.cs`
- `README.md` și `CHANGELOG.md`

Lista acoperă changesetul dedicat. Un prim repo care să poată fi compilat are nevoie și de restul surselor și de dependențele declarate.

## Fișiere păstrate în afara changesetului

- Fișierele generate sau de operare din `platform/downloads/`, `bin/`, `obj/` și directoarele `rollback-127` și `rollback-128`.
- Datele din `server/private/`, inclusiv fișierele de conturi, cheile, certificatele, logurile și copiile de rezervă ale arhivelor `dlc.rpf`.
- `platform/appsettings.json` și configurațiile instalării active din `server/bin/`. Pentru GitHub se folosește un exemplu separat, cu valori demonstrative.
- `platform/Multiplayer.Directory.Server.dll` și `platform/Multiplayer.Resources.Shared.dll`. Se distribuie separat ca artefacte de release, împreună cu metadatele de build care identifică sursa.

## Autentificarea în Neptune

Versiunea de lucru acceptă fluxurile Neptune de autentificare, înregistrare și recuperare fără verificarea sau scrierea asocierii Social Club prin `SocialClubGate`. Fluxurile Rockstar Games Launcher rămân gestionate de launcher. Originea promptului rezidual rămâne neconfirmată.
