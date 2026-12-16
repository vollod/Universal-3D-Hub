"""Применяет ответ второго ИИ (Gemini) к рабочей копии.

Ответ — markdown с блоками:

    ```diff
    --- a/путь/файл.cs
    +++ b/путь/файл.cs
    @@ -10,3 +10,3 @@
    ```

    ```file path=путь/файл.cs
    ...полное содержимое...
    ```

Сначала пробуем строгий `git apply --check`. Если модель отдала diff без номеров строк
(частый случай: `@@` вместо `@@ -10,3 +10,3 @@`), включается мягкий режим: hunk ищется
по тексту контекста и заменяется. Если и это не вышло — ничего не меняется, код возврата 1.

Использование:
  python tools/apply_answer.py handoff/tasks/T-001/answer.md
  python tools/apply_answer.py T-001 --dry-run
"""

from __future__ import annotations

import argparse
import re
import subprocess
import sys
import tempfile
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
HANDOFF = ROOT / "handoff"

DIFF_BLOCK = re.compile(r"```diff\r?\n(.*?)```", re.S)
FILE_BLOCK = re.compile(r"```file\s+path=([^\s`]+)\r?\n(.*?)```", re.S)
HUNK = re.compile(r"^@@.*?@@.*$", re.M)


def run(cmd: list[str]) -> subprocess.CompletedProcess:
    return subprocess.run(cmd, cwd=ROOT, capture_output=True, text=True, encoding="utf-8", errors="replace")


def normalize_patch(patch: str) -> str:
    """Модели отдают diff без префиксов a/ b/ — приводим к виду, который ждёт git apply."""
    out: list[str] = []
    lines = patch.splitlines()
    i = 0
    while i < len(lines):
        line = lines[i]
        if line.startswith("--- ") and i + 1 < len(lines) and lines[i + 1].startswith("+++ "):
            minus, plus = line[4:].strip(), lines[i + 1][4:].strip()
            if minus != "/dev/null" and not minus.startswith("a/"):
                minus = "a/" + minus.lstrip("./")
            if not plus.startswith("b/"):
                plus = "b/" + plus.lstrip("./")
            out += ["--- " + minus, "+++ " + plus]
            i += 2
            continue
        out.append(line)
        i += 1
    return "\n".join(out) + "\n"


def split_targets(patch: str) -> list[str]:
    return re.findall(r"^\+\+\+ b/(.+)$", patch, re.M)


def apply_patch(patch: str, dry_run: bool) -> bool:
    if not patch.strip():
        return True
    patch = normalize_patch(patch)
    with tempfile.NamedTemporaryFile("w", suffix=".patch", delete=False, encoding="utf-8", newline="\n") as fh:
        fh.write(patch)
        tmp = fh.name

    check = run(["git", "apply", "--check", "--whitespace=nowarn", tmp])
    if check.returncode == 0:
        if not dry_run:
            applied = run(["git", "apply", "--whitespace=nowarn", tmp])
            if applied.returncode != 0:
                print("ОШИБКА ПРИМЕНЕНИЯ:", file=sys.stderr)
                print(applied.stderr.strip(), file=sys.stderr)
                return False
        print(("git apply --check: ok (dry-run)" if dry_run else "применён патч (git apply)")
              + f", файлов: {len(split_targets(patch))}")
        for t in split_targets(patch):
            print(f"  {t}")
        return True

    print("git apply не принял патч, пробую мягкий режим по контексту", file=sys.stderr)
    return fuzzy_apply(patch, dry_run)


def parse_files(patch: str) -> list[tuple[str, list[tuple[list[str], list[str]]]]]:
    """Разбирает unified diff в [(путь, [(старые_строки, новые_строки), ...]), ...]."""
    files: list[tuple[str, list[tuple[list[str], list[str]]]]] = []
    path: str | None = None
    hunks: list[tuple[list[str], list[str]]] = []
    old: list[str] = []
    new: list[str] = []

    def flush_hunk() -> None:
        nonlocal old, new
        if old or new:
            hunks.append((old, new))
        old, new = [], []

    for line in patch.splitlines():
        if line.startswith("+++ "):
            flush_hunk()
            if path:
                files.append((path, hunks))
            path = line[4:].strip()
            path = path[2:] if path.startswith("b/") else path
            hunks = []
            continue
        if line.startswith("--- "):
            continue
        if HUNK.match(line):
            flush_hunk()
            continue
        if line.startswith("-"):
            old.append(line[1:])
        elif line.startswith("+"):
            new.append(line[1:])
        elif line.startswith(" "):
            old.append(line[1:])
            new.append(line[1:])
    flush_hunk()
    if path:
        files.append((path, hunks))
    return files


def fuzzy_apply(patch: str, dry_run: bool) -> bool:
    files = parse_files(patch)
    if not files:
        print("не удалось разобрать патч", file=sys.stderr)
        return False

    results: list[tuple[Path, str]] = []
    for rel, hunks in files:
        target = (ROOT / rel).resolve()
        if ROOT not in target.parents:
            print(f"путь вне репозитория: {rel}", file=sys.stderr)
            return False
        if not target.exists():
            print(f"нет файла: {rel} (для нового файла используйте блок ```file)", file=sys.stderr)
            return False
        text = target.read_text(encoding="utf-8", errors="replace")
        for old, new in hunks:
            if not old:
                continue
            block = "\n".join(old)
            count = text.count(block)
            if count == 0:
                print(f"{rel}: контекст не найден, патч не применён", file=sys.stderr)
                return False
            if count > 1:
                print(f"{rel}: контекст встречается {count} раз — неоднозначно, нужен git diff с номерами строк",
                      file=sys.stderr)
                return False
            text = text.replace(block, "\n".join(new), 1)
        results.append((target, text))

    for target, text in results:
        rel = target.relative_to(ROOT).as_posix()
        if dry_run:
            print(f"fuzzy {rel}: ok (dry-run)")
        else:
            target.write_text(text, encoding="utf-8", newline="\n")
            print(f"fuzzy {rel}: применено")
    return True


def write_files(text: str, dry_run: bool) -> bool:
    ok = True
    for rel, body in FILE_BLOCK.findall(text):
        path = (ROOT / rel).resolve()
        if ROOT not in path.parents:
            print(f"путь вне репозитория, пропущено: {rel}", file=sys.stderr)
            ok = False
            continue
        if dry_run:
            print(f"file {rel}: записал бы {len(body)} символов (dry-run)")
            continue
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_text(body, encoding="utf-8", newline="\n")
        print(f"file {rel}: записано {len(body)} символов")
    return ok


def main() -> int:
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8", errors="replace")
        sys.stderr.reconfigure(encoding="utf-8", errors="replace")

    parser = argparse.ArgumentParser(description="Применить ответ второго ИИ")
    parser.add_argument("answer", help="путь к answer.md или ID задачи")
    parser.add_argument("--dry-run", action="store_true", help="только проверить применимость")
    args = parser.parse_args()

    answer = Path(args.answer)
    if not answer.exists():
        candidate = HANDOFF / "tasks" / args.answer / "answer.md"
        if candidate.exists():
            answer = candidate
        else:
            print(f"нет файла ответа: {args.answer}", file=sys.stderr)
            return 2

    text = answer.read_text(encoding="utf-8", errors="replace")
    patches = DIFF_BLOCK.findall(text)
    if not patches and not FILE_BLOCK.search(text):
        print("в ответе нет блоков ```diff или ```file path=... — применить нечего", file=sys.stderr)
        return 1

    ok = True
    for patch in patches:
        ok = apply_patch(patch, args.dry_run) and ok
    ok = write_files(text, args.dry_run) and ok

    if not args.dry_run:
        status = run(["git", "status", "--short"])
        print("\nизменения в рабочей копии:")
        print(status.stdout.strip() or "  (нет)")

    return 0 if ok else 1


if __name__ == "__main__":
    raise SystemExit(main())
