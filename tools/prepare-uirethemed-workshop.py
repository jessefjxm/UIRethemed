# -*- coding: utf-8 -*-
"""Prepare the UI Rethemed series' Steam Workshop assets.

- Writes English / Chinese descriptions under UIRethemed/workshop/<mod>/.
- Creates a 1280x720 About/Preview.png from an in-game screenshot.
- Puts the English description into About.xml (the game's default description) and
  adds the required mod dependencies (Core for all, RimSaves for Load Game;
  Character Editor is loadAfter only for New Colony).
- Applies the same files to the installed Mods folder (what the game uploads) and
  the repository copy.
"""
from __future__ import annotations

import json
import re
from pathlib import Path

from PIL import Image

ROOT = Path(r"D:\工作综合区\rimworld-mod-lab")
REPO = ROOT / "UIRethemed"
INSTALLED = Path(r"D:\Program\Steam\steamapps\common\RimWorld\Mods")
CORE_URL = "steam://url/CommunityFilePage/3832843406"
RIMSAVES_URL = "steam://url/CommunityFilePage/1713367505"
REPO_URL = "https://github.com/jessefjxm/UIRethemed"

EN_COMMON = f"""
Source code: {REPO_URL}
""".strip()

ZH_COMMON = f"""
代码仓库：{REPO_URL}
""".strip()

MODS = [
    {
        "folder": "UIRethemedAssign",
        "name_en": "UI Rethemed - Assign",
        "name_zh": "UI Rethemed - 方案",
        "preview": ROOT / "src/UIRethemedAssign/docs/before-after.png",
        "deps": ["core"],
        "en": """
UI Rethemed - Assign restyles the Assign page (work priorities, schedule and the team skill summary) to match the series: dark rounded panels, the honeycomb title bar, compact rows and the series' chips.

Features
- Work priority table, schedule and the team skill summary in the UI Rethemed look.
- Keeps the game's own controls; no custom editor replaces them.
- Reads the same theme as the series' Work and Schedule mods.

Requires UI Rethemed - Core. RimWorld 1.7 only.
        """,
        "zh": """
「方案」页的 UI Rethemed 风格重制：工作优先级表、日程和团队技能总和都换成这一系列的深色圆角面板、蜂巢标题栏、紧凑行和主题 chip。

功能
- 工作优先级表、日程、团队技能总和统一为主题样式。
- 保留游戏自己的控件，不另造编辑器。
- 和同系列的 Work / Schedule 主题共用一套外观。

需要 UI Rethemed - Core。仅支持 RimWorld 1.7。
        """,
    },
    {
        "folder": "UIRethemedLoadGame",
        "name_en": "UI Rethemed - Load Game",
        "name_zh": "UI Rethemed - 读档",
        "preview": ROOT / "src/UIRethemedLoadGame/docs/loadgame.png",
        "deps": ["core", "rimsaves"],
        "en": """
UI Rethemed - Load Game rebuilds the save / load dialog in the series' style: the rounded window, the honeycomb title bar, a dark plate behind the save list, themed row buttons, a rounded preview and the theme's own thin scroll bar.

Features
- Full-window theme for both the load and save dialogs.
- RimSaves support: the list, preview, folder bar, save count and settings logo are kept and restyled.
- The list plate and the info panel share one bottom line; the scroll view reaches that line.
- The theme's own scroll bar replaces the vanilla black strip, so it no longer covers the panel corners.

Requires UI Rethemed - Core and RimSaves. This mod is built and tested with RimSaves; it has not been tested without RimSaves, so RimSaves is a required dependency. RimWorld 1.7 only.
        """,
        "zh": """
读档 / 存档窗口的 UI Rethemed 风格重制：圆角窗口、蜂巢标题栏、存档列表后面的深色底板、主题行按钮、圆角预览图，以及主题自己的细滚动条。

功能
- 读档和存档两个窗口都整窗主题化。
- 支持 RimSaves：列表、预览、文件夹行、存档计数、设置 logo 都保留并换成主题样式。
- 列表底板和信息面板同一条底边，列表的 scroll view 也拉到这条底边。
- 用主题自己的细滚动条替换原版黑条，不再遮挡面板圆角。

需要 UI Rethemed - Core 和 RimSaves。本模组只做过带 RimSaves 的构建与测试，没有测试过不装 RimSaves 的版本，所以把 RimSaves 设为必需依赖。仅支持 RimWorld 1.7。
        """,
    },
    {
        "folder": "UIRethemedMainMenu",
        "name_en": "UI Rethemed - Main Menu",
        "name_zh": "UI Rethemed - 主菜单",
        "preview": ROOT / "src/UIRethemedMainMenu/docs/mainmenu.png",
        "deps": ["core"],
        "en": """
UI Rethemed - Main Menu restyles the title screen's button column: the series' buttons, a themed panel behind the column, and the same honeycomb / rounded-window language as the rest of the set.

Features
- The title screen buttons in the UI Rethemed style.
- A themed panel and border behind the button column.
- Works with the series' Main Bar theme.

Requires UI Rethemed - Core. RimWorld 1.7 only.
        """,
        "zh": """
主菜单（标题画面的那一列按钮）的 UI Rethemed 风格重制：系列按钮、按钮列后面的主题面板，以及和全套一致的蜂巢 / 圆角窗口语言。

功能
- 标题画面按钮换成主题样式。
- 按钮列后面加主题面板与边框。
- 和同系列的 Main Bar 主题一起使用。

需要 UI Rethemed - Core。仅支持 RimWorld 1.7。
        """,
    },
    {
        "folder": "UIRethemedModsConfig",
        "name_en": "UI Rethemed - Mod Config",
        "name_zh": "UI Rethemed - MOD 配置",
        "preview": ROOT / "src/UIRethemedModsConfig/docs/modsconfig.png",
        "deps": ["core"],
        "en": """
UI Rethemed - Mod Config restyles the Mod Config page: the themed rounded window and honeycomb title bar, one themed panel per mod column, and the series' list / button treatment.

Features
- Both mod columns sit on themed panels.
- The window, title bar and close button follow the series.
- Keeps the game's mod list behavior and controls.

Requires UI Rethemed - Core. RimWorld 1.7 only.
        """,
        "zh": """
「MOD 配置」页面的 UI Rethemed 风格重制：主题圆角窗口与蜂巢标题栏，两列模组列表各坐一块主题面板，列表和按钮也换成系列样式。

功能
- 两列模组列表各有一块主题面板。
- 窗口、标题栏和关闭按钮统一。
- 保留游戏自己的模组列表行为和控件。

需要 UI Rethemed - Core。仅支持 RimWorld 1.7。
        """,
    },
    {
        "folder": "UIRethemedNewColony",
        "name_en": "UI Rethemed - New Colony",
        "name_zh": "UI Rethemed - 新建殖民地",
        "preview": ROOT / "src/UIRethemedNewColony/docs/newcolony-pawns.png",
        "deps": ["core"],
        "load_after": ["void.charactereditor"],
        "en": """
UI Rethemed - New Colony restyles the whole New Colony flow: scenario selection, storyteller and difficulty, world parameters, the starting pawns page and the character editor additions.

Features
- Themed scenario, storyteller, world, pawns and message-box pages.
- Character Card / skill summary / relations blocks in the series' style.
- Character Editor is optionally supported: its start-page additions are drawn by the theme when the mod is present. Character Editor is not a dependency and is not required.

Requires UI Rethemed - Core. RimWorld 1.7 only.
        """,
        "zh": """
「新建殖民地」整条流程的 UI Rethemed 风格重制：选择剧本、故事讲述者与难度、世界参数、初始殖民者页面，以及角色编辑器加进来的部分。

功能
- 剧本、讲述者、世界、殖民者、消息框页面全部主题化。
- 角色卡、技能总和、关系块统一为系列样式。
- 可选支持 Character Editor：装了它时，它在起始页加的内容会由主题绘制。Character Editor 不是依赖，也不需要安装。

需要 UI Rethemed - Core。仅支持 RimWorld 1.7。
        """,
    },
    {
        "folder": "UIRethemedOptions",
        "name_en": "UI Rethemed - Options",
        "name_zh": "UI Rethemed - 设置",
        "preview": ROOT / "src/UIRethemedOptions/docs/options.png",
        "deps": ["core"],
        "en": """
UI Rethemed - Options restyles the Options window: the Core window background and honeycomb title bar, the left category list, and every row (checkbox, dropdown, slider) in the series' row style. The bottom bar uses the theme's OK and Reset buttons.

Features
- Themed category list and every settings row.
- Series checkboxes, dropdown buttons and sliders.
- Themed OK / Reset footer.

Requires UI Rethemed - Core. RimWorld 1.7 only.
        """,
        "zh": """
「选项/设置」窗口的 UI Rethemed 风格重制：Core 的窗口底和蜂巢标题栏、左侧分类列表，以及每个分类里的每一行（勾选、下拉按钮、滑条）都换成系列行样式；底栏是主题化的「确定」和「恢复默认」。

功能
- 分类列表和所有设置行统一。
- 系列勾选框、下拉按钮、滑条。
- 主题化确定 / 恢复默认底栏。

需要 UI Rethemed - Core。仅支持 RimWorld 1.7。
        """,
    },
    {
        "folder": "UIRethemedScenario",
        "name_en": "UI Rethemed - Scenario Editor",
        "name_zh": "UI Rethemed - 剧本编辑器",
        "preview": ROOT / "src/UIRethemedScenario/docs/scenario.png",
        "deps": ["core"],
        "en": """
UI Rethemed - Scenario Editor restyles the scenario editor: the Core rounded window, the honeycomb title bar (scenario name plus * for unsaved edits), the parts list and the series' controls.

Features
- Themed window, title bar and close button.
- Scenario parts and controls in the series' look.
- Works with the ModsConfig / New Colony themes.

Requires UI Rethemed - Core. RimWorld 1.7 only.
        """,
        "zh": """
「剧本编辑器」页的 UI Rethemed 风格重制：Core 的圆角窗口、蜂巢标题栏（剧本名 + 名字上的 * 表示已修改）、部件列表，以及系列控件。

功能
- 窗口、标题栏和关闭按钮统一。
- 剧本部件和控件换成系列样式。
- 和 MOD 配置 / 新建殖民地主题一起使用。

需要 UI Rethemed - Core。仅支持 RimWorld 1.7。
        """,
    },
]


def make_preview(src: Path, dst: Path) -> None:
    canvas = Image.new("RGB", (1280, 720), (21, 25, 29))
    img = Image.open(src).convert("RGB")
    img.thumbnail((1280, 720), Image.LANCZOS)
    canvas.paste(img, ((1280 - img.width) // 2, (720 - img.height) // 2))
    dst.parent.mkdir(parents=True, exist_ok=True)
    canvas.save(dst, "PNG")


def dep_xml(dep: str) -> str:
    if dep == "core":
        return """
    <li>
      <packageId>LazyFridayStudio.UIRethemed.Core</packageId>
      <displayName>UI Rethemed - Core</displayName>
      <steamWorkshopUrl>%s</steamWorkshopUrl>
    </li>""" % CORE_URL
    if dep == "rimsaves":
        return """
    <li>
      <packageId>aRandomKiwi.RimSaves</packageId>
      <displayName>RimSaves</displayName>
      <steamWorkshopUrl>%s</steamWorkshopUrl>
    </li>""" % RIMSAVES_URL
    raise ValueError(dep)


def patch_about(path: Path, en_desc: str, deps: list[str], load_after: list[str]) -> None:
    text = path.read_text(encoding="utf-8")
    text = re.sub(r"<description>.*?</description>",
                  "<description>" + en_desc.strip() + "</description>", text, count=1, flags=re.S)
    for dep in deps:
        pkg = "LazyFridayStudio.UIRethemed.Core" if dep == "core" else "aRandomKiwi.RimSaves"
        if pkg in text:
            continue
        marker = "</modDependencies>"
        if marker not in text:
            raise RuntimeError(f"{path} has no modDependencies")
        text = text.replace(marker, dep_xml(dep) + "\n  " + marker, 1)
    for after in load_after:
        if after in text:
            continue
        marker = "</loadAfter>"
        if marker in text:
            text = text.replace(marker, "    <li>%s</li>\n  %s" % (after, marker), 1)
    path.write_text(text, encoding="utf-8")


def main() -> None:
    out_root = REPO / "workshop"
    out_root.mkdir(parents=True, exist_ok=True)
    manifest = []
    for entry in MODS:
        folder = entry["folder"]
        name = entry["name_en"]
        en = (entry["en"].strip() + "\n\n" + EN_COMMON).strip()
        zh = (entry["zh"].strip() + "\n\n" + ZH_COMMON).strip()
        mod_dir = out_root / folder
        mod_dir.mkdir(parents=True, exist_ok=True)
        (mod_dir / "description-en.txt").write_text(en + "\n", encoding="utf-8")
        (mod_dir / "description-zh.txt").write_text(zh + "\n", encoding="utf-8")
        preview = mod_dir / "Preview.png"
        make_preview(entry["preview"], preview)

        targets = [
            INSTALLED / folder,
            REPO / folder,
            ROOT / "src" / folder,
        ]
        for target in targets:
            about = target / "About" / "About.xml"
            if not about.exists():
                continue
            patch_about(about, en, entry["deps"], entry.get("load_after", []))
            make_preview(entry["preview"], target / "About" / "Preview.png")
            print("updated", about)

        manifest.append({
            "folder": folder,
            "packageId": f"local.{folder}",
            "name_en": entry["name_en"],
            "name_zh": entry["name_zh"],
            "preview": str((mod_dir / "Preview.png")),
            "description_en": str((mod_dir / "description-en.txt")),
            "description_zh": str((mod_dir / "description-zh.txt")),
            "deps": entry["deps"],
            "load_after": entry.get("load_after", []),
            "publishedFileId": "",
        })
    (out_root / "mods.json").write_text(
        json.dumps(manifest, ensure_ascii=False, indent=2), encoding="utf-8"
    )
    print("manifest", out_root / "mods.json")


if __name__ == "__main__":
    main()
