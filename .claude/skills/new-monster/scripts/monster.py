#!/usr/bin/env python3
"""Helper for the new-monster skill. Run from anywhere:  python <this file> <command> --help

  doctor    find the game, the Unity editor and the kit; say what is missing
  inspect   what is in a .glb/.gltf: clips, size, which clip each monster state would play
  add       add a monster to a mod that already exists
  check     is everything wired up; do the numbers and keys make sense
  bundle    turn the model into an AssetBundle with Unity (no GUI) and put it next to the plugin
  sounds    which sound file plays when, and which moments stay silent
  log       what happened in the last play session

Only the standard library is used. Nothing is downloaded, except by Unity (its packages, on the first bundle).
"""
import argparse
import array
import glob
import json
import os
import re
import shutil
import struct
import subprocess
import sys
import time
import wave
from pathlib import Path

HERE = Path(__file__).resolve().parent
REPO = HERE.parents[3]
KIT = "MonsterKit"
AUTHOR = "ombolics"
GLTFAST = "6.22.0"
MODULES = ["ai", "animation", "assetbundle", "imageconversion", "jsonserialize", "physics",
           "unitywebrequest", "unitywebrequestassetbundle", "unitywebrequesttexture"]
SOUND_TYPES = {".wav", ".ogg", ".mp3"}


def fail(text):
    sys.exit(f"ERROR: {text}")


# ---- finding things ---------------------------------------------------------------------------------------------------

def find_game(given=None):
    candidates = [given, os.environ.get("REPO_GAME_DIR")]
    for steam in (r"C:\Program Files (x86)\Steam", r"C:\Program Files\Steam"):
        libraries = Path(steam, "steamapps", "libraryfolders.vdf")
        if libraries.is_file():
            for folder in re.findall(r'"path"\s+"([^"]+)"', libraries.read_text("utf-8", "replace")):
                candidates.append(Path(folder.replace("\\\\", "\\"), "steamapps", "common", "REPO"))
    for candidate in candidates:
        if candidate and Path(candidate, "REPO_Data").is_dir():
            return Path(candidate)
    return None


def game_unity_version(game):
    head = Path(game, "REPO_Data", "globalgamemanagers").open("rb").read(200)
    match = re.search(rb"\d{4}\.\d+\.\d+[abfp]\d+", head)
    return match.group().decode() if match else None


def find_unity(version, given=None):
    if given:
        return Path(given) if Path(given).is_file() else None
    roots = [r"C:\Program Files\Unity\Hub\Editor"]
    second = Path(os.environ.get("APPDATA", ""), "UnityHub", "secondaryInstallPath.json")
    if second.is_file():
        path = json.loads(second.read_text("utf-8") or '""')
        if path:
            roots.append(path)
    for root in roots:
        for inner in ("Editor", os.path.join("Editor", "Editor")):
            exe = Path(root, version or "", inner, "Unity.exe")
            if exe.is_file():
                return exe
    return None


def plugin_dir(game, name):
    return Path(game, "BepInEx", "plugins", f"{AUTHOR}-{name}")


def need_game(args):
    game = find_game(args.game)
    return game or fail("the game was not found; pass --game <folder that contains REPO_Data>")


# ---- the matching rules, read from the C# code so that they cannot drift apart ------------------------------------------

def rules(file, enum):
    """{state: (excluded fragments, [tier, tier, ...])} from the Match(...) lines of ClipMatcher.cs or SoundBank.cs."""
    path = REPO / "mods" / f"{KIT}.Core" / file
    source = path.read_text("utf-8")
    result = {}
    for state, call, body in re.findall(rf"_candidates\[{enum}\.(\w+)\] = (?:(\w+)\()?(.*);", source):
        alias = re.match(rf"_candidates\[{enum}\.(\w+)\]", body)
        if alias:
            result[state] = result[alias.group(1)]
            continue
        lists = [re.findall(r'"([^"]*)"', part) for part in re.findall(r"new\[\] \{([^}]*)\}", body)]
        excludes = call == "MatchExcluding" or (file == "SoundBank.cs" and "nowords" not in body.lower())
        result[state] = (lists[0], lists[1:]) if excludes else ([], lists)
    if len(result) < 8:
        fail(f"could not read the matching rules from {path}: its layout changed, update rules() in {Path(__file__).name}")
    return result


def match(names, rule):
    excluded, tiers = rule
    for number, tier in enumerate(tiers):
        found = [n for n in names if any(f in n.lower() for f in tier) and not any(f in n.lower() for f in excluded)]
        if found:
            return found, number
    return [], None


def print_clip_table(clips):
    playable = sorted((n for n, length in clips if length >= 0.05 and "additive" not in n.lower()), key=str.lower)
    rotating = {"Idle", "Attack"}
    print("\n  State        plays")
    missing = []
    for state, rule in rules("ClipMatcher.cs", "MonsterState").items():
        found, tier = match(playable, rule)
        if not found:
            missing.append(state)
            print(f"  {state:<13}-- nothing fits, the pose freezes")
            continue
        chosen = ", ".join(found) + (" (in turn)" if len(found) > 1 else "") if state in rotating else found[0]
        print(f"  {state:<13}{chosen}{'' if tier == 0 else '   <- fallback'}")
    if missing:
        print(f"MISSING: {', '.join(missing)}")


# ---- commands -----------------------------------------------------------------------------------------------------------

def doctor(args):
    ok = True

    def line(good, text):
        nonlocal ok
        ok &= good
        print(("ok      " if good else "MISSING ") + text)

    game = find_game(args.game)
    line(game is not None, f"game: {game or 'not found (--game)'}")
    version = game_unity_version(game) if game else None
    if game:
        line(Path(game, "BepInEx", "core").is_dir(), "BepInEx in the game folder")
        line(version is not None, f"the game's Unity version: {version}")
    unity = find_unity(version, args.unity)
    line(unity is not None, f"Unity editor {version or ''}: {unity or 'not found (--unity <Unity.exe>); it has to be this exact version'}")
    line(shutil.which("dotnet") is not None, ".NET SDK")
    line((REPO / "mods" / KIT / "MonsterHost.cs").is_file(), f"the kit: mods/{KIT}")
    for mod, monsters in all_monsters().items():
        print(f"        {mod}: {', '.join(m.name for m in monsters)}")
    print(f"        bundle project: {project_dir(args)} ({'exists' if project_dir(args).is_dir() else 'created on the first bundle'})")
    if game:
        others = [Path(p).name for p in glob.glob(str(game / "BepInEx" / "plugins" / f"{AUTHOR}-*"))]
        print(f"        installed {AUTHOR} plugins: {', '.join(others) or 'none'}")
    return 0 if ok else 1


def read_gltf(path):
    data = Path(path).read_bytes()
    if data[:4] != b"glTF":
        return json.loads(data)
    length, kind = struct.unpack_from("<I4s", data, 12)
    if kind != b"JSON":
        fail("broken .glb: the first chunk is not JSON")
    return json.loads(data[20:20 + length])


def inspect(args):
    path = Path(args.model)
    if path.suffix.lower() not in (".glb", ".gltf"):
        fail(f"{path.suffix} cannot be inspected here. .fbx: run 'bundle', its report has the same facts. "
             "Anything else (.blend, .obj, ...): export it as .glb first.")
    doc = read_gltf(path)
    accessors = doc.get("accessors", [])

    clips = []
    for number, animation in enumerate(doc.get("animations", [])):
        ends = [accessors[s["input"]].get("max", [0])[0] for s in animation["samplers"]]
        clips.append((animation.get("name", f"animation {number}"), max(ends, default=0)))

    primitives = [p for m in doc.get("meshes", []) for p in m["primitives"]]
    positions = [accessors[p["attributes"]["POSITION"]] for p in primitives]
    print(f"{path.name}: {path.stat().st_size / 1e6:.1f} MB, {sum(a['count'] for a in positions)} vertices, "
          f"{len(doc.get('materials', []))} materials, {len(doc.get('images', []))} textures, "
          f"{max((len(s['joints']) for s in doc.get('skins', [])), default=0)} bones")
    if positions and all("min" in a for a in positions):
        low = [min(a["min"][i] for a in positions) for i in range(3)]
        high = [max(a["max"][i] for a in positions) for i in range(3)]
        print("raw mesh size (before node scales and pose; 'bundle' measures the real one): "
              + " x ".join(f"{h - l:.2f}" for h, l in zip(high, low)))
    required = doc.get("extensionsRequired", [])
    if required:
        print(f"NOTE: needs glTF extensions {', '.join(required)}; Draco, meshopt and KTX need extra Unity packages.")
    if any("uri" in item and not item["uri"].startswith("data:") for item in doc.get("buffers", []) + doc.get("images", [])):
        print("NOTE: refers to separate files next to it; export a single .glb instead.")
    if not clips:
        print("PROBLEM: no animations. The monster would slide around in one pose.")
    print(f"\n{len(clips)} clips: " + ", ".join(f"{n} ({length:.2f}s)" for n, length in clips))
    print_clip_table(clips)
    return 0


def save(path, text):
    """Overwrites a file and keeps the line endings it had."""
    path.write_text(text, "utf-8", newline="\r\n" if b"\r\n" in path.read_bytes() else "\n")


def add(args):
    mod, name = args.mod, args.monster
    if not re.fullmatch(r"[A-Z][A-Za-z0-9]{2,30}", name):
        fail("the monster's name has to be PascalCase letters and digits, e.g. SewerBrute")
    folder = REPO / "mods" / mod
    project, plugin = folder / f"{mod}.csproj", folder / "Plugin.cs"
    if not project.is_file() or not plugin.is_file():
        fail(f"there is no plugin mods/{mod}. For a new mod run tools/new-mod.sh {mod} first, then this again")
    if any(m.name.lower() == name.lower() for monsters in all_monsters().values() for m in monsters):
        fail(f"there already is a monster called {name}")
    title = args.title or re.sub(r"(?<=[a-z0-9])(?=[A-Z])", " ", name)
    if '"' in title:
        fail("no quotes in the title")

    taken = used_keys()
    key = args.spawn_key or next((k for k in FREE_KEYS if k not in taken), None) or fail("no free key left; pass --spawn-key")
    if key in taken:
        fail(f"{key} is already used by {taken[key]}")

    text = project.read_text("utf-8-sig")
    line = f'  <Import Project="..\\{KIT}\\{KIT}.props" />\n'
    if f"{KIT}.props" not in text:
        end = text.rindex("</Project>")
        save(project, text[:end].rstrip("\n") + "\n\n" + line + "\n" + text[end:])
        print(f"mods/{mod}/{mod}.csproj: now compiles the kit in")

    definition = folder / "Monsters" / f"{name}.cs"
    definition.parent.mkdir(exist_ok=True)
    definition.write_text(f'''using MonsterKit;
using UnityEngine;

namespace {mod}.Monsters;

/// <summary>TODO: one sentence about the monster.</summary>
internal static class {name}
{{
    public static readonly MonsterDefinition Definition = new MonsterDefinition("{name}", "{title}")
    {{
        Defaults =
        {{
            [nameof(MonsterConfig.SpawnKey)] = KeyCode.{key},
        }},
    }};
}}
''', "utf-8", newline="\n")
    print(f"mods/{mod}/Monsters/{name}.cs: the monster's definition; {key} spawns it")

    text = plugin.read_text("utf-8-sig")
    start = re.search(r"MonsterHost\.Start\(this((?:, *[\w.]+)*)\)", text)
    if start:
        text = text[:start.end() - 1] + f", Monsters.{name}.Definition" + text[start.end() - 1:]
        save(plugin, text)
        print(f"mods/{mod}/Plugin.cs: starts it together with the others")
    else:
        print(f"""
TO DO by hand in mods/{mod}/Plugin.cs (only for the first monster of a mod):
  in Awake, before anything that can return early and after the plugin object is set up, with the full names as written
  (a 'using {KIT};' there can clash with the mod's own class names):
    {KIT}.MonsterHost.Start(this, Monsters.{name}.Definition);""")
    return 0


FREE_KEYS = ["F1", "F2", "F3", "F4", "F5"] + [f"Keypad{n}" for n in range(1, 10)]


class Monster:
    def __init__(self, mod, path):
        self.mod, self.path = mod, path
        self.source = path.read_text("utf-8-sig")
        self.name, self.title = re.search(r'new MonsterDefinition\(\s*"([^"]+)",\s*"([^"]+)"', self.source).groups()
        self.definition = re.search(r"class (\w+)", self.source).group(1) + ".Definition"
        self.whole_mod = re.search(r"IsWholeMod\s*=\s*true", self.source) is not None
        self.defaults = dict(re.findall(r'^\s*\[(?:"|nameof\(MonsterConfig\.)(\w+)(?:"|\))\]\s*=\s*([^,\n]+)', self.source, re.M))

    def folder(self, game):
        plugin = plugin_dir(game, self.mod)
        return plugin if self.whole_mod else plugin / "monsters" / self.name.lower()

    @property
    def config_file(self):
        return f"{AUTHOR}.{self.mod}.cfg" if self.whole_mod else f"{AUTHOR}.{self.mod}.{self.name}.cfg"


def all_monsters():
    found = {}
    for path in sorted((REPO / "mods").glob("*/Monsters/*.cs")):
        if "new MonsterDefinition(" in path.read_text("utf-8-sig"):
            found.setdefault(path.parts[-3], []).append(Monster(path.parts[-3], path))
    return found


def monster_named(name):
    known = [m for monsters in all_monsters().values() for m in monsters]
    for monster in known:
        if monster.name.lower() == name.lower():
            return monster
    fail(f"there is no monster {name}; there are: {', '.join(m.name for m in known) or 'none'}")


def used_keys():
    """{key: who uses it}. The kit's own default spawn key belongs to every monster that does not set another."""
    taken = {}
    for path in (REPO / "mods").rglob("*.cs"):
        parts = path.relative_to(REPO / "mods").parts
        if "obj" in parts or "bin" in parts:
            continue
        for key in re.findall(r"KeyCode\.(\w+)", path.read_text("utf-8-sig")):
            if key != "None":
                taken.setdefault(key, "/".join(parts))
    return taken


def settings():
    """{name: (kit default, minimum, maximum)} of MonsterConfig.cs; the limits are None where there are none."""
    source = (REPO / "mods" / KIT / "MonsterConfig.cs").read_text("utf-8")
    result = {}
    for block in re.split(r"\n        (?=\w+ = (?:Bind|Range)\()", source)[1:]:
        name, call = re.match(r"(\w+) = (Bind|Range)\(", block).groups()
        value = re.match(r'\w+ = \w+\("\w+", "\w+", ([^,]+),', block)
        limits = (re.match(r'\w+ = Range\("\w+", "\w+", [^,]+, ([\d.]+)f, ([\d.]+)f', block) if call == "Range"
                  else re.search(r"AcceptableValueRange<\w+>\(([\d.]+)f?, ([\d.]+)f?\)", block))
        result[name] = (value.group(1) if value else "", *(map(float, limits.groups()) if limits else (None, None)))
    if len(result) < 40:
        fail("could not read MonsterConfig.cs: its layout changed, update settings()")
    return result


def abilities():
    """[(mechanic, setting, value that switches it off)] from the side-by-side table; the last two are None for some."""
    path = REPO / "docs" / "game" / "enemy-behaviour-comparison.md"
    section = path.read_text("utf-8").split("## Side by side", 1)[1].split("\n## ", 1)[0]
    rows = [[c.strip() for c in l.strip().strip("|").split("|")] for l in section.splitlines() if l.startswith("|")][2:]
    result = []
    for row in rows:
        off = re.fullmatch(r"`(\w+)` = (\S+)", row[-1])
        result.append((row[0], *(off.groups() if off else (None, None))))
    if len(result) < 10 or any(s and s not in settings() for _, s, _ in result):
        fail(f"could not read the table 'Side by side' in {path}: update abilities() or the table")
    return result


def print_abilities(monster, known):
    def plain(value):
        return re.sub(r"(?<=\d)f$", "", value.strip()).removesuffix(".0")

    off = [f"{mechanic} ({setting})" for mechanic, setting, value in abilities()
           if setting and plain(monster.defaults.get(setting, known[setting][0])) == value]
    has = [mechanic for mechanic, setting, value in abilities() if not any(o.startswith(f"{mechanic} (") for o in off)]
    print(f"  has from the kit:  {'; '.join(has)}")
    print(f"  switched off:      {'; '.join(off) or 'nothing'}")


PAIRS = [("SightRange", "LoseSightRange"), ("CloseSightRange", "SightRange"), ("ThrowMinRange", "ThrowMaxRange"),
         ("WanderSpeed", "ChaseSpeed"), ("FirstSpawnMin", "FirstSpawnMax"), ("StayMin", "StayMax"),
         ("RespawnMin", "RespawnMax"), ("IdleSoundMin", "IdleSoundMax")]


def check(args):
    problems = []
    monsters = all_monsters().get(args.mod)
    if not monsters:
        fail(f"mods/{args.mod} has no monsters")
    folder = REPO / "mods" / args.mod
    if f"{KIT}.props" not in (folder / f"{args.mod}.csproj").read_text("utf-8-sig"):
        problems.append(f"{args.mod}.csproj does not import {KIT}.props")
    plugin = re.sub(r"//.*", "", (folder / "Plugin.cs").read_text("utf-8-sig"))
    known = settings()
    game = find_game(args.game)
    spawners = {}
    for other in [m for group in all_monsters().values() for m in group]:
        spawners.setdefault(other.defaults.get("SpawnKey", known["SpawnKey"][0]).strip(), []).append(other.name)

    for monster in monsters:
        print(f"{monster.name} ({monster.title}), settings that differ from the kit:")
        if not re.search(rf"MonsterHost\.Start\([^;]*\b{re.escape(monster.definition)}\b", plugin):
            problems.append(f"Plugin.cs does not start {monster.name}")
        for key, value in monster.defaults.items():
            if key not in known:
                problems.append(f"{monster.name}: there is no setting '{key}'")
                continue
            standard, low, high = known[key]
            print(f"  {key:<20}{value}   (kit: {standard})")
            number = re.fullmatch(r"(-?[\d.]+)f?", value.strip())
            if number and low is not None and not low <= float(number.group(1)) <= high:
                problems.append(f"{monster.name}: {key} = {value} is outside {low:g} to {high:g} and would be cut off")
        for low_name, high_name in PAIRS:
            low_value, high_value = (float(monster.defaults.get(n, known[n][0]).strip().rstrip("f")) for n in (low_name, high_name))
            if low_value > high_value:
                problems.append(f"{monster.name}: {low_name} ({low_value:g}) is more than {high_name} ({high_value:g})")
        print_abilities(monster, known)
        shared = spawners[monster.defaults.get("SpawnKey", known["SpawnKey"][0]).strip()]
        if len(shared) > 1:
            problems.append(f"one key spawns {' and '.join(shared)}")
        if game:
            bundle_file = monster.folder(game) / monster.name.lower()
            print(f"  model in the game: {'yes' if bundle_file.is_file() else 'NOT YET (bundle command)'}   {monster.folder(game)}")
            config = game / "BepInEx" / "config" / monster.config_file
            if config.is_file():
                print(f"  {config.name} exists: its values win over the defaults above")
    if (folder / "thunderstore.toml").is_file():
        print(f"NOTE: mods/{args.mod} can be released. Its package needs the monsters' bundles and sounds as [[build.copy]] entries, "
              "and only models that may be distributed.")
    for problem in problems:
        print(f"PROBLEM: {problem}")
    print("OK" if not problems else f"{len(problems)} problem(s)")
    return 1 if problems else 0


def project_dir(args):
    return Path(args.project or os.environ.get("REPO_MONSTER_UNITY_PROJECT") or Path.home() / "RepoMonsterBundles")


def bundle(args):
    monster = monster_named(args.monster)
    game = need_game(args)
    version = game_unity_version(game)
    unity = find_unity(version, args.unity) or fail(f"Unity {version} was not found; install it with Unity Hub or pass --unity <Unity.exe>")
    model = Path(args.model)
    if model.suffix.lower() not in (".glb", ".fbx"):
        fail("only .glb and .fbx can be bundled")
    if not model.is_file():
        fail(f"{model} does not exist")

    project = project_dir(args)
    if project.exists() and any(project.iterdir()) and not (project / "Assets" / "Editor" / "BuildMonsterBundle.cs").exists():
        fail(f"{project} is not a bundle project of this script; pass an empty or new folder with --project")
    first = not (project / "Library").is_dir()
    for folder in ("Assets/Editor", "Packages", "ProjectSettings"):
        (project / folder).mkdir(parents=True, exist_ok=True)
    manifest = {"dependencies": {"com.unity.cloud.gltfast": GLTFAST, **{f"com.unity.modules.{m}": "1.0.0" for m in MODULES}}}
    (project / "Packages" / "manifest.json").write_text(json.dumps(manifest, indent=2), "utf-8")
    (project / "ProjectSettings" / "ProjectVersion.txt").write_text(f"m_EditorVersion: {version}\n", "utf-8")
    shutil.copyfile(HERE / "BuildMonsterBundle.cs", project / "Assets" / "Editor" / "BuildMonsterBundle.cs")

    # The model gets the monster's name: its own file name would otherwise end up in the bundle and in every player's log.
    lower = monster.name.lower()
    asset = f"Assets/Monsters/{lower}/{lower}{model.suffix.lower()}"
    for old in (project / "Assets" / "Monsters" / lower).glob("*"):
        old.unlink()
    (project / asset).parent.mkdir(parents=True, exist_ok=True)
    shutil.copyfile(model, project / asset)
    for extra in args.extra or []:
        shutil.copyfile(extra, project / "Assets" / "Monsters" / lower / Path(extra).name)
    prepare = project / "Assets" / "Editor" / "PrepareMonster.cs"
    prepare.unlink(missing_ok=True)
    if args.prepare:
        shutil.copyfile(args.prepare, prepare)

    log, report_file = project / f"{lower}.log", project / f"{lower}-report.json"
    report_file.unlink(missing_ok=True)
    print(f"Unity {version} is building '{lower}'{' (first run: sets the project up, takes minutes)' if first else ''} ...", flush=True)
    started = time.time()
    code = subprocess.run([str(unity), "-batchmode", "-quit", "-projectPath", str(project), "-logFile", str(log),
                           "-executeMethod", "BuildMonsterBundle.Run", "-monsterModel", asset, "-monsterBundle", lower,
                           "-monsterReport", str(report_file)]).returncode
    if code != 0 or not report_file.is_file():
        text = log.read_text("utf-8", "replace") if log.is_file() else ""
        lines = [l for l in text.splitlines() if re.search(r"error|exception|failed|license|another unity instance", l, re.I)]
        print("\n".join(dict.fromkeys(lines[-25:])))
        fail(f"Unity ended with code {code}; full log: {log}")

    report = json.loads(report_file.read_text("utf-8"))
    size = report["size"]
    print(f"Built in {time.time() - started:.0f} s.")
    print(f"Size in the '{report['pose']}' pose: {size['x']:.2f} wide, {size['y']:.2f} high, {size['z']:.2f} deep (metres; a player is about 1.7 high). "
          f"Feet at {report['feet']:.2f}.")
    if args.height:
        print(f"For {args.height} m: Scale = {args.height / size['y']:.3g}" if size["y"] > 0.001 else "The model has no height.")
    if abs(report["feet"]) > 0.1:
        print("NOTE: the feet are not at height 0, so it will float or sink; move the origin to the feet in the model.")
    print(f"{report['vertices']} vertices, {report['renderers']} renderers, shaders: {', '.join(report['shaders'])}")
    drifting = [f"{c['name']} ({c['drift']:.1f} m)" for c in report["clips"] if c["drift"] > 0.3]
    if drifting:
        print(f"NOTE: these clips move the body away from its origin: {', '.join(drifting)}. Fine for a lunge or a fall; "
              "a walk or run has to be in place, or the model slides ahead and snaps back.")
    for problem in report["problems"]:
        print(f"PROBLEM: {problem}")
    print_clip_table([(c["name"], c["length"]) for c in report["clips"]])

    if args.no_deploy:
        print(f"\nBundle: {report['bundle']}")
        return 0
    target = monster.folder(game)
    if not plugin_dir(game, monster.mod).is_dir():
        fail(f"{plugin_dir(game, monster.mod)} does not exist yet: build the plugin first (the bundle is ready at {report['bundle']})")
    (target / "sounds").mkdir(parents=True, exist_ok=True)
    shutil.copyfile(report["bundle"], target / lower)
    print(f"\nCopied to {target / lower}")
    return 0


def to_16_bit(path):
    with wave.open(str(path), "rb") as source:
        settings, frames = source.getparams(), source.readframes(source.getnframes())
    if settings.sampwidth not in (3, 4):
        return False
    width = settings.sampwidth
    # Little-endian samples: the two highest bytes are the 16-bit value.
    samples = array.array("h", bytes(b for i in range(0, len(frames), width) for b in frames[i + width - 2:i + width]))
    with wave.open(str(path), "wb") as target:
        target.setparams(settings._replace(sampwidth=2))
        target.writeframes(samples.tobytes())
    return True


def sounds(args):
    folder = Path(args.folder) if args.folder else monster_named(args.monster).folder(need_game(args)) / "sounds"
    if not folder.is_dir():
        fail(f"{folder} does not exist")
    files = sorted(p for p in folder.iterdir() if p.suffix.lower() in SOUND_TYPES)
    print(f"{len(files)} sound files in {folder}")
    names = [p.stem for p in files]
    used = set()
    for cue, rule in rules("SoundBank.cs", "SoundCue").items():
        found, tier = match(names, rule)
        used.update(found)
        print(f"  {cue:<13}{', '.join(found) if found else '-- silent'}{'   <- fallback' if tier else ''}")
    if set(names) - used:
        print(f"NEVER PLAYED (no known word in the name): {', '.join(sorted(set(names) - used))}")
    for path in files:
        if path.suffix.lower() != ".wav":
            continue
        try:
            with wave.open(str(path), "rb") as wav:
                bits, seconds = wav.getsampwidth() * 8, wav.getnframes() / wav.getframerate()
        except (wave.Error, EOFError) as error:
            print(f"PROBLEM: {path.name}: {error}")
            continue
        if bits > 16:
            print(f"{'CONVERTED to 16 bit' if args.fix and to_16_bit(path) else 'NOTE: more than 16 bit (use --fix)'}: {path.name}")
        if seconds > 6:
            print(f"NOTE: {path.name} is {seconds:.0f} s long; the monster cannot stop a sound once it plays.")
    return 0


EVIDENCE = [
    ("model spawned", r"Spawned '"), ("noticed a player", r"-> Notice"), ("chased", r"-> Chase"), ("punched", r"Punch landed"),
    ("threw a barrel", r"Barrel thrown"), ("backed away", r"-> BackAway"), ("lost sight and searched", r"-> Search"),
    ("gave up the search", r"Search -> Idle"), ("heard a noise", r"-> Investigate"), ("was hit", r"Monster hit by"),
    ("was knocked out", r"-> Stunned"), ("was killed by damage", r"Monster hit by.*(lethal| 0 health left)"),
    ("dropped a valuable", r"dropped a valuable"), ("left the level by itself", r"Monster left the level"),
]


def log(args):
    game = need_game(args)
    path = game / "BepInEx" / "LogOutput.log"
    monster = monster_named(args.monster)
    dll = plugin_dir(game, monster.mod) / f"{monster.mod}.dll"
    if not path.is_file():
        fail(f"{path} does not exist: the game has not been started with BepInEx")
    if dll.is_file() and path.stat().st_mtime < dll.stat().st_mtime:
        print("STALE: the log is older than the plugin, so the last session ran an older build.\n")
    title = monster.title
    lines = [l for l in path.read_text("utf-8", "replace").splitlines()]
    own = [l for l in lines if re.match(rf"\[\w+\s*:\s*({re.escape(title)}|.* monsters)\]", l)]
    if not own:
        fail(f"no line from '{title}' in the log: the plugin did not load")
    bad = [l for l in own if re.match(r"\[(Error|Fatal|Warning)", l)]
    foreign = [l for l in lines if l not in own and re.search(rf"\b{KIT}\.", l)]
    print(f"{len(own)} lines from {title}. Problems: {len(bad) + len(foreign)}")
    for line in dict.fromkeys(bad + foreign):
        print("  " + line[:400])
    print("\nSeen in this session:")
    for text, pattern in EVIDENCE:
        count = sum(bool(re.search(pattern, l)) for l in own)
        print(f"  {'yes' if count else ' - '} {text}{f' ({count}x)' if count else ''}")
    if args.all:
        print("\n" + "\n".join(own))
    return 0


def main():
    for stream in (sys.stdout, sys.stderr):
        stream.reconfigure(encoding="utf-8", errors="replace")
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--game", help="game folder (default: found through Steam, or REPO_GAME_DIR)")
    commands = parser.add_subparsers(dest="command", required=True)

    def command(function, text):
        sub = commands.add_parser(function.__name__, help=text, description=text)
        sub.set_defaults(run=function)
        return sub

    unity_help = "Unity.exe (default: found through Unity Hub)"
    project_help = "Unity project used only for bundles, outside the repo (default: ~/RepoMonsterBundles, or REPO_MONSTER_UNITY_PROJECT)"
    sub = command(doctor, "check that everything needed is installed")
    sub.add_argument("--unity", help=unity_help)
    sub.add_argument("--project", help=project_help)
    sub = command(inspect, "look into a .glb without Unity")
    sub.add_argument("model")
    sub = command(add, "add a monster to an existing mod")
    sub.add_argument("mod", help="folder name under mods/")
    sub.add_argument("monster", help="PascalCase name; also names its folder and config file")
    sub.add_argument("--title", help="name in the log (default: the name with spaces)")
    sub.add_argument("--spawn-key", help="Unity KeyCode (default: the first key no mod of this repo uses)")
    sub = command(check, "find wiring mistakes, impossible numbers and shared keys")
    sub.add_argument("mod", help="folder name under mods/")
    sub = command(bundle, "build the AssetBundle and copy it into the game")
    sub.add_argument("monster")
    sub.add_argument("model", help=".glb or .fbx")
    sub.add_argument("--height", type=float, help="wanted height in metres; prints the Scale for it")
    sub.add_argument("--with", dest="extra", action="append", metavar="FILE", help="a file the model needs next to it, such as an .fbx's texture")
    sub.add_argument("--prepare", metavar="SCRIPT.cs", help="editor script that changes the model first (see models/)")
    sub.add_argument("--no-deploy", action="store_true", help="do not copy it into the game")
    sub.add_argument("--unity", help=unity_help)
    sub.add_argument("--project", help=project_help)
    sub = command(sounds, "check the sound files")
    sub.add_argument("monster")
    sub.add_argument("--folder", help="default: the sounds folder of the monster in the game")
    sub.add_argument("--fix", action="store_true", help="convert 24/32-bit .wav files to 16 bit in place")
    sub = command(log, "summarise the last play session")
    sub.add_argument("monster")
    sub.add_argument("--all", action="store_true", help="print every line of the plugin too")
    args = parser.parse_args()
    return args.run(args)


if __name__ == "__main__":
    sys.exit(main())
