"""Собирает пакет контекста задачи в один файл для передачи между агентами.

Задача лежит в handoff/tasks/<ID>/ и состоит из двух файлов:
  brief.md   — цель, ограничения, критерии приёмки (пишет человек или Агент)
  files.txt  — список того, что нужно положить в контекст

Строка files.txt:  путь  или  путь:СТАРТ-КОНЕЦ  (строки нумеруются с 1).

Использование:
  python tools/make_bundle.py T-001
  python tools/make_bundle.py T-001 --diff e1db4e0     # добавить git diff от ревизии
  python tools/make_bundle.py T-001 --max-chars 400000

Пишет в папку задачи:
  context.md  — только исходники (для чтения человеком)
  bundle.md   — brief + состояние + контекст + diff + формат ответа (это и передаётся второму ИИ)
"""

from __future__ import annotations

import argparse
import json
import re
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
HANDOFF = ROOT / "handoff"

LANG = {
    ".cs": "csharp", ".py": "python", ".md": "markdown", ".json": "json",
    ".xaml": "xml", ".csproj": "xml", ".ps1": "powershell", ".yml": "yaml",
    ".yaml": "yaml", ".dsa": "javascript", ".js": "javascript", ".txt": "text",
    ".sln": "text", ".gitattributes": "text", ".gitignore": "text",
}

RANGE = re.compile(r"^(?P<path>.+?):(?P<start>\d+)-(?P<end>\d+)$")


def read_text(path: Path) -> str:
    return path.read_text(encoding="utf-8", errors="replace")


def section(path: Path, start: int | None, end: int | None) -> str:
    text = read_text(path)
    lines = text.splitlines()
    if start is None:
        body, label = lines, f"{len(lines)} строк"
    else:
        body = lines[start - 1:end]
        label = f"строки {start}-{end} из {len(lines)}"
    lang = LANG.get(path.suffix.lower(), "text")
    rel = path.relative_to(ROOT).as_posix()
    return f"### `{rel}` ({label})\n\n```{lang}\n" + "\n".join(body) + "\n```\n"


def parse_files(list_path: Path) -> list[str]:
    """Строки files.txt без комментариев и пустых строк (проверка существования — в build)."""
    if not list_path.exists():
        return []
    return [
        line.strip()
        for line in read_text(list_path).splitlines()
        if line.strip() and not line.strip().startswith("#")
    ]


def build(task_dir: Path, rev: str | None, max_chars: int) -> int:
    brief_path = task_dir / "brief.md"
    if not brief_path.exists():
        print(f"нет {brief_path}", file=sys.stderr)
        return 2

    parts: list[str] = []
    total = 0

    list_path = task_dir / "files.txt"
    for entry in parse_files(list_path):
        m = RANGE.match(entry)
        if m:
            rel, start, end = m.group("path"), int(m.group("start")), int(m.group("end"))
        else:
            rel, start, end = entry, None, None
        path = (ROOT / rel).resolve()
        if not path.exists():
            print(f"пропущено (нет файла): {rel}", file=sys.stderr)
            continue
        chunk = section(path, start, end)
        if total + len(chunk) > max_chars:
            print(f"пропущено (лимит {max_chars}): {rel}", file=sys.stderr)
            continue
        total += len(chunk)
        parts.append(chunk)

    context = "# Контекст задачи\n\n" + "\n".join(parts) if parts else "# Контекст задачи\n\n(пусто)\n"
    (task_dir / "context.md").write_text(context, encoding="utf-8", newline="\n")

    state = HANDOFF / "STATE.json"
    state_text = read_text(state) if state.exists() else "{}"
    try:
        state_json = json.dumps(json.loads(state_text), ensure_ascii=False, indent=2)
    except json.JSONDecodeError:
        state_json = state_text

    diff_text = ""
    if rev:
        proc = subprocess.run(
            ["git", "diff", rev, "--", ".", ":(exclude)handoff"],
            cwd=ROOT, capture_output=True, text=True, encoding="utf-8", errors="replace",
        )
        diff_text = proc.stdout.strip()
        (task_dir / "diff.patch").write_text(diff_text + ("\n" if diff_text else ""), encoding="utf-8", newline="\n")

    protocol = read_text(HANDOFF / "PROTOCOL.md")

    bundle = [
        f"# Пакет задачи {task_dir.name}\n",
        f"Репозиторий: https://github.com/vollod/Universal-3D-Hub\n",
        f"Коммит базы: {current_sha()}\n",
        "\n## Состояние обмена\n\n```json\n" + state_json + "\n```\n",
        "\n## Задача\n\n" + read_text(brief_path) + "\n",
    ]
    if diff_text:
        bundle.append("\n## Что сделано с базовой ревизии\n\n```diff\n" + diff_text + "\n```\n")
    bundle.append("\n## Исходники\n\n" + context.split("\n", 1)[1])
    bundle.append("\n\n## Контракт ответа (обязателен)\n\n" + protocol_protocol_section(protocol))

    out = task_dir / "bundle.md"
    text = "\n".join(bundle)
    out.write_text(text, encoding="utf-8", newline="\n")

    print(f"context.md : {len(context):,} символов")
    print(f"bundle.md  : {len(text):,} символов (~{len(text) // 3.5:,.0f} токенов)")
    if diff_text:
        print(f"diff.patch : {len(diff_text):,} символов")
    print(f"записано: {out}")
    return 0


def protocol_protocol_section(protocol: str) -> str:
    """Вырезает из PROTOCOL.md раздел «Формат ответа» — он и есть контракт."""
    match = re.search(r"^## 5\..*?(?=^## \d\.)", protocol, re.S | re.M)
    return match.group(0).strip() if match else "(см. handoff/PROTOCOL.md, раздел 5)"


def current_sha() -> str:
    proc = subprocess.run(["git", "rev-parse", "HEAD"], cwd=ROOT, capture_output=True, text=True)
    return proc.stdout.strip() or "unknown"


def main() -> int:
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8", errors="replace")
        sys.stderr.reconfigure(encoding="utf-8", errors="replace")

    parser = argparse.ArgumentParser(description="Собрать пакет контекста задачи")
    parser.add_argument("task", help="ID задачи, например T-001")
    parser.add_argument("--diff", metavar="REV", help="добавить git diff от указанной ревизии")
    parser.add_argument("--max-chars", type=int, default=400_000, help="лимит размера контекста")
    args = parser.parse_args()

    task_dir = HANDOFF / "tasks" / args.task
    if not task_dir.is_dir():
        print(f"нет папки задачи: {task_dir}", file=sys.stderr)
        return 2
    return build(task_dir, args.diff, args.max_chars)


if __name__ == "__main__":
    raise SystemExit(main())
