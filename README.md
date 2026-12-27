# H.E.L.P.E.R. Desk

H.E.L.P.E.R. is a Windows desktop archive application with a dark industrial terminal-inspired interface. It runs as a normal window and does not open CMD or PowerShell.

## Get the Windows application

1. Open the repository's **Actions** tab.
2. Select the latest **Build H.E.L.P.E.R. for Windows** run.
3. Under **Artifacts**, download **H.E.L.P.E.R.-Windows-x64**.
4. Extract the ZIP and run `H.E.L.P.E.R.exe`.

The build is self-contained for Windows 10/11 x64. No Python or .NET installation is required on the computer running the app.

## Command line

Open `cmd.exe` in the folder containing the executable and run:

```bat
HELPER open
HELPER load "Project Name"
```

You can also load a project directly with `H.E.L.P.E.R.exe --load "Project Name"`. Use the exact project name or its project ID. `HELPER.cmd` is included as the command launcher.

## Features

- Project directory with independent project workspaces
- Create, view, edit, search and delete logs
- Sound reports with notes and optional audio attachments
- Open attached audio in the Windows default player
- Import, view and delete blueprint and image files
- Built-in image viewer for common image formats
- Rename, describe and delete projects with confirmation
- Persistent project storage in `%LOCALAPPDATA%\\H.E.L.P.E.R.\\DATA\\PROJECTS`, independent of the app install folder
- Automatic pre-update project backups in `%LOCALAPPDATA%\\H.E.L.P.E.R.\\DATA\\BACKUPS`
- One-time migration of existing `HELPER_DATA` beside the previous executable

## Build locally

Install the .NET 8 SDK on Windows, then run:

```powershell
dotnet publish src/HelperDesk/HelperDesk.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
```

The executable is `publish/H.E.L.P.E.R.exe`.

## Data

Project data is stored separately from the executable, so replacing the app with a newer build will not overwrite your projects. Before a detected version change, H.E.L.P.E.R. creates a dated copy of the project archive in the `BACKUPS` folder. For an extra manual backup, copy `%LOCALAPPDATA%\\H.E.L.P.E.R.\\DATA` to another drive. Existing `HELPER_DATA` beside the older executable is migrated on first launch if the new data location does not already exist.
