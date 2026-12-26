# H.E.L.P.E.R.

Hardware & Engineering Log, Project and Equipment Repository.

A local-first project archive designed to run in a Windows CMD or terminal window. Python standard library only.

## Run on Windows

1. Install Python 3.10 or newer and enable "Add Python to PATH".
2. Download or clone this repository.
3. Double-click START_HELPER.bat, or open CMD in this folder and run: python main.py

## Included

- Separate project workspaces with their own folders and metadata.
- Create, read and delete timestamped project logs.
- Create sound reports with notes and optional audio attachments.
- WAV playback inside the running Windows session. Other audio formats open in the default player.
- Import, open and delete blueprint and image files.
- Rename projects, edit descriptions and delete projects with confirmation.
- All data is stored locally in HELPER_DATA beside the application.

## Notes

Plain CMD cannot reliably render arbitrary image formats inside the terminal, so images and blueprints open in the operating system's default viewer. H.E.L.P.E.R. itself remains in the terminal. Back up HELPER_DATA to preserve your archive.
