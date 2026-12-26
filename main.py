#!/usr/bin/env python3
"""H.E.L.P.E.R. - Hardware & Engineering Log, Project and Equipment Repository."""
from __future__ import annotations
import json, os, shutil, sys, uuid
from datetime import datetime
from pathlib import Path

APP_NAME = "H.E.L.P.E.R."
VERSION = "1.0.0"
ROOT = Path(__file__).resolve().parent
DATA = ROOT / "HELPER_DATA"
PROJECTS = DATA / "PROJECTS"
SYSTEM = DATA / "SYSTEM"
CONFIG = SYSTEM / "settings.json"
RESET = "\033[0m"
AMBER = "\033[38;5;179m"
PALE = "\033[38;5;223m"
GREY = "\033[38;5;245m"
DARK = "\033[38;5;240m"
RED = "\033[38;5;167m"
GREEN = "\033[38;5;108m"
CYAN = "\033[38;5;109m"

def now():
    return datetime.now().astimezone().isoformat(timespec="seconds")

def stamp():
    return datetime.now().strftime("%Y%m%d_%H%M%S")

def clear():
    os.system("cls" if os.name == "nt" else "clear")

def pause():
    input(f"\n{GREY}PRESS ENTER TO CONTINUE{RESET} ")

def header(section, project=None):
    clear()
    border = "─" * 70
    print(f"{DARK}┌{border}┐{RESET}")
    print(f"{DARK}│{RESET} {AMBER}{APP_NAME}{RESET}  {GREY}/ FACILITY PROJECT ARCHIVE{RESET}")
    print(f"{DARK}├{border}┤{RESET}")
    if project:
        print(f"{DARK}│{RESET} {GREY}ACTIVE PROJECT:{RESET} {PALE}{project['name']}{RESET}")
    print(f"{DARK}│{RESET} {GREY}MODULE:{RESET} {PALE}{section}{RESET}")
    print(f"{DARK}└{border}┘{RESET}\n")

def say(text, good=False):
    print(f"{GREEN if good else AMBER}» {text}{RESET}")

def ask(prompt):
    while True:
        value = input(f"{PALE}{prompt}{RESET} ").strip()
        if value:
            return value
        say("A value is required.")

def safe_name(value):
    value = "".join(c for c in value.strip() if c.isalnum() or c in " _-.()")
    return value.strip(" .")[:64] or "Untitled"

def confirm(prompt):
    return input(f"{RED}{prompt} [Y/N]{RESET} ").strip().lower() == "y"

def load_json(path, default):
    try:
        return json.loads(path.read_text(encoding="utf-8"))
    except (OSError, json.JSONDecodeError):
        return default

def save_json(path, data):
    path.parent.mkdir(parents=True, exist_ok=True)
    temp = path.with_suffix(path.suffix + ".tmp")
    temp.write_text(json.dumps(data, indent=2, ensure_ascii=False), encoding="utf-8")
    temp.replace(path)

def init():
    PROJECTS.mkdir(parents=True, exist_ok=True)
    SYSTEM.mkdir(parents=True, exist_ok=True)
    if not CONFIG.exists():
        save_json(CONFIG, {"version": VERSION, "created": now()})

def dirs(project):
    base = Path(project["path"])
    return {name: base / name for name in ("logs", "sound_reports", "blueprints", "images")}

def projects():
    found = []
    for folder in sorted(PROJECTS.iterdir()):
        if folder.is_dir():
            data = load_json(folder / "project.json", None)
            if isinstance(data, dict) and data.get("id"):
                data["path"] = str(folder)
                found.append(data)
    return found

def update(project):
    project["updated"] = now()
    save_json(Path(project["path"]) / "project.json", {k:v for k,v in project.items() if k != "path"})

def files(folder, suffixes=None):
    if not folder.exists():
        return []
    return sorted([p for p in folder.iterdir() if p.is_file() and (suffixes is None or p.suffix.lower() in suffixes)], key=lambda p:p.name.lower())

def choose(items, label):
    if not items:
        say(f"NO {label.upper()} FOUND.")
        pause()
        return None
    for i, item in enumerate(items, 1):
        print(f" {AMBER}[{i:02}]{RESET} {PALE}{item.name}{RESET} {GREY}({item.stat().st_size:,} bytes){RESET}")
    raw = input(f"\n{PALE}SELECT NUMBER OR 0 TO RETURN:{RESET} ").strip()
    return items[int(raw)-1] if raw.isdigit() and 1 <= int(raw) <= len(items) else None

def choose_source():
    raw = input(f"{PALE}PASTE FULL FILE PATH (blank to cancel):{RESET}\n> ").strip().strip('"')
    if not raw:
        return None
    path = Path(os.path.expandvars(os.path.expanduser(raw))).resolve()
    if not path.is_file():
        say("FILE NOT FOUND.")
        return None
    return path

def import_file(source, folder):
    folder.mkdir(parents=True, exist_ok=True)
    target = folder / source.name
    if target.exists():
        target = folder / f"{source.stem}_{stamp()}{source.suffix}"
    shutil.copy2(source, target)
    return target

def create_project():
    header("PROJECT REGISTRATION")
    name = ask("PROJECT NAME:")
    description = input(f"{PALE}DESCRIPTION (OPTIONAL):{RESET} ").strip()
    folder = PROJECTS / f"{safe_name(name)}_{uuid.uuid4().hex[:6]}"
    project = {"id":uuid.uuid4().hex[:12].upper(), "name":name, "description":description, "created":now(), "updated":now(), "path":str(folder)}
    for folder_path in dirs(project).values():
        folder_path.mkdir(parents=True, exist_ok=True)
    save_json(folder / "project.json", {k:v for k,v in project.items() if k != "path"})
    say("PROJECT REGISTERED.", True)
    pause()
    return project

def project_directory():
    while True:
        items = projects()
        header("PROJECT DIRECTORY")
        if not items:
            say("NO PROJECTS REGISTERED.")
        for i, project in enumerate(items, 1):
            print(f" {AMBER}[{i:02}]{RESET} {PALE}{project['name']}{RESET}")
            if project.get("description"):
                print(f"      {GREY}{project['description'][:70]}{RESET}")
        print(f"\n {AMBER}[N]{RESET} NEW PROJECT")
        print(f" {AMBER}[0]{RESET} RETURN")
        choice = input(f"\n{PALE}SELECT ENTRY:{RESET} ").strip().lower()
        if choice == "0":
            return None
        if choice == "n":
            return create_project()
        if choice.isdigit() and 1 <= int(choice) <= len(items):
            return items[int(choice)-1]
        say("INVALID SELECTION.")

def logs(project):
    folder = dirs(project)["logs"]
    while True:
        header("LOG DATABASE", project)
        print(" [1] VIEW LOGS\n [2] CREATE LOG\n [3] DELETE LOG\n [0] RETURN")
        choice = input(f"\n{PALE}COMMAND:{RESET} ").strip()
        if choice == "0": return
        if choice == "1":
            header("LOG RECORDS", project)
            selected = choose(files(folder, {".txt", ".md"}), "logs")
            if selected:
                header(f"LOG / {selected.name}", project)
                print(selected.read_text(encoding="utf-8", errors="replace"))
                pause()
        elif choice == "2":
            header("NEW LOG RECORD", project)
            title = ask("LOG TITLE:")
            category = input(f"{PALE}CATEGORY (OPTIONAL):{RESET} ").strip() or "GENERAL"
            print(f"{GREY}TYPE CONTENT. Enter a single . on a new line to finish.{RESET}")
            body = []
            while True:
                row = input()
                if row == ".": break
                body.append(row)
            text = f"{APP_NAME} / PROJECT LOG\nTITLE: {title}\nCATEGORY: {category}\nCREATED: {now()}\n{'='*60}\n" + "\n".join(body) + "\n"
            (folder / f"{stamp()}_{safe_name(title)}.txt").write_text(text, encoding="utf-8")
            update(project); say("LOG CREATED.", True); pause()
        elif choice == "3":
            header("DELETE LOG", project)
            selected = choose(files(folder, {".txt", ".md"}), "logs")
            if selected and confirm(f"DELETE {selected.name}?"):
                selected.unlink(); update(project); say("LOG DELETED.", True); pause()

def sounds(project):
    folder = dirs(project)["sound_reports"]
    while True:
        header("SOUND REPORT ARCHIVE", project)
        print(" [1] LIST / OPEN REPORT\n [2] CREATE REPORT\n [3] DELETE REPORT\n [0] RETURN")
        choice = input(f"\n{PALE}COMMAND:{RESET} ").strip()
        if choice == "0": return
        if choice == "1":
            header("SOUND REPORT RECORDS", project)
            selected = choose(files(folder, {".json"}), "sound reports")
            if selected:
                report = load_json(selected, {})
                header("SOUND REPORT DETAILS", project)
                print(f"{PALE}TITLE:{RESET} {report.get('title','UNKNOWN')}")
                print(f"{PALE}CREATED:{RESET} {report.get('created','UNKNOWN')}")
                print(f"{PALE}NOTES:{RESET}\n{report.get('notes','')}")
                audio = folder / report.get("audio_file", "") if report.get("audio_file") else None
                if audio and audio.is_file():
                    print(f"\n{PALE}ATTACHED AUDIO:{RESET} {audio.name}")
                    if audio.suffix.lower() == ".wav" and os.name == "nt":
                        if input(f"{AMBER}PLAY WAV? [Y/N]{RESET} ").strip().lower() == "y":
                            try:
                                import winsound
                                winsound.PlaySound(str(audio), winsound.SND_FILENAME | winsound.SND_ASYNC)
                                input("PLAYING. Press ENTER to stop. ")
                                winsound.PlaySound(None, winsound.SND_PURGE)
                            except RuntimeError:
                                say("WAV PLAYBACK FAILED.")
                    else:
                        say("OPENING ATTACHMENT IN DEFAULT PLAYER.")
                        if os.name == "nt": os.startfile(str(audio))
                else:
                    say("NO AUDIO ATTACHED.")
                pause()
        elif choice == "2":
            header("CREATE SOUND REPORT", project)
            title = ask("REPORT TITLE:")
            print(f"{GREY}TYPE NOTES. Enter a single . on a new line to finish.{RESET}")
            notes = []
            while True:
                row = input()
                if row == ".": break
                notes.append(row)
            audio_name = ""
            if confirm("ATTACH AUDIO FILE?"):
                source = choose_source()
                if source: audio_name = import_file(source, folder).name
            report = {"title":title, "created":now(), "notes":"\n".join(notes), "audio_file":audio_name}
            (folder / f"{stamp()}_{safe_name(title)}.json").write_text(json.dumps(report, indent=2, ensure_ascii=False), encoding="utf-8")
            update(project); say("SOUND REPORT CREATED.", True); pause()
        elif choice == "3":
            header("DELETE SOUND REPORT", project)
            selected = choose(files(folder, {".json"}), "sound reports")
            if selected and confirm(f"DELETE {selected.name}?"):
                report = load_json(selected, {})
                selected.unlink()
                audio = folder / report.get("audio_file", "") if report.get("audio_file") else None
                if audio and audio.is_file() and confirm(f"ALSO DELETE ATTACHED AUDIO {audio.name}?"): audio.unlink()
                update(project); say("REPORT DELETED.", True); pause()

def media(project, kind):
    folder = dirs(project)[kind]
    label = "BLUEPRINTS" if kind == "blueprints" else "IMAGE ARCHIVE"
    while True:
        header(f"{label} / ARCHIVE", project)
        print(" [1] LIST / OPEN\n [2] IMPORT FILE\n [3] DELETE FILE\n [0] RETURN")
        choice = input(f"\n{PALE}COMMAND:{RESET} ").strip()
        if choice == "0": return
        if choice == "1":
            header(f"{label} / RECORDS", project)
            selected = choose(files(folder), kind)
            if selected:
                if os.name == "nt": os.startfile(str(selected))
                else:
                    import subprocess
                    subprocess.Popen(["xdg-open", str(selected)])
                say(f"OPENING {selected.name}. RETURN TO THIS WINDOW WHEN FINISHED.")
                pause()
        elif choice == "2":
            header(f"{label} / IMPORT", project)
            source = choose_source()
            if source:
                target = import_file(source, folder)
                update(project); say(f"IMPORTED: {target.name}", True); pause()
        elif choice == "3":
            header(f"{label} / DELETE", project)
            selected = choose(files(folder), kind)
            if selected and confirm(f"PERMANENTLY DELETE {selected.name}?"):
                selected.unlink(); update(project); say("FILE DELETED.", True); pause()

def settings(project):
    while True:
        header("PROJECT SETTINGS", project)
        print(f" NAME: {project['name']}\n DESCRIPTION: {project.get('description') or '(none)'}\n CREATED: {project.get('created')}")
        print("\n [1] RENAME PROJECT\n [2] EDIT DESCRIPTION\n [3] SHOW STORAGE LOCATION\n [4] DELETE PROJECT\n [0] RETURN")
        choice = input(f"\n{PALE}COMMAND:{RESET} ").strip()
        if choice == "0": return
        if choice == "1":
            project["name"] = ask("NEW PROJECT NAME:"); update(project); say("NAME UPDATED.", True); pause()
        elif choice == "2":
            project["description"] = input("NEW DESCRIPTION: ").strip(); update(project); say("DESCRIPTION UPDATED.", True); pause()
        elif choice == "3":
            print(f"\n{CYAN}{project['path']}{RESET}"); pause()
        elif choice == "4" and confirm("DELETE PROJECT AND ALL ITS FILES? THIS CANNOT BE UNDONE"):
            shutil.rmtree(project["path"]); say("PROJECT DELETED.", True); pause(); return

def workspace(project):
    while True:
        header("PROJECT WORKSPACE", project)
        count = {key:len(files(path)) for key,path in dirs(project).items()}
        print(f" {GREY}PROJECT ID:{RESET} {project['id']}")
        print(f" {GREY}LOGS:{RESET} {count['logs']}   {GREY}SOUND REPORTS:{RESET} {count['sound_reports']}")
        print(f" {GREY}BLUEPRINTS:{RESET} {count['blueprints']}   {GREY}IMAGES:{RESET} {count['images']}")
        print("\n [1] LOG DATABASE\n [2] SOUND REPORTS\n [3] BLUEPRINTS\n [4] IMAGES\n [5] PROJECT SETTINGS\n [0] CLOSE PROJECT")
        choice = input(f"\n{PALE}COMMAND:{RESET} ").strip()
        if choice == "0": return
        if choice == "1": logs(project)
        elif choice == "2": sounds(project)
        elif choice == "3": media(project, "blueprints")
        elif choice == "4": media(project, "images")
        elif choice == "5": settings(project)

def main():
    if os.name == "nt": os.system("")
    init()
    while True:
        header("MAIN CONTROL")
        print(" [1] PROJECT DIRECTORY\n [2] SYSTEM INFORMATION\n [0] SHUT DOWN")
        choice = input(f"\n{PALE}ENTER COMMAND:{RESET} ").strip()
        if choice == "0":
            clear(); print(f"{AMBER}{APP_NAME}{RESET}\n{GREY}SESSION CLOSED. PROJECT DATA RETAINED.{RESET}"); return
        if choice == "1":
            project = project_directory()
            if project: workspace(project)
        elif choice == "2":
            header("SYSTEM INFORMATION")
            print(f"APPLICATION: {APP_NAME}\nVERSION: {VERSION}\nPYTHON: {sys.version.split()[0]}\nDATA STORE: {DATA}\nREGISTERED PROJECTS: {len(projects())}")
            pause()

if __name__ == "__main__":
    try:
        main()
    except KeyboardInterrupt:
        print(f"\n{GREY}SESSION INTERRUPTED. SAVED DATA RETAINED.{RESET}")
