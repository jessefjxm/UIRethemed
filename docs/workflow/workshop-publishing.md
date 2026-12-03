# Steam 创意工坊发布

七个附属模组都是独立工坊条目（App 294100），用 `tools/steam-upload`（Steamworks.NET）发布，不依赖游戏内菜单。

## 1. 发布物

- 内容目录 = `RimWorld\Mods\<模组>\`（`About/`、`Common/`、`1.7/Assemblies/`、`LoadFolders.xml`）。
  **上传前清掉 `*.dll.locked.*`**（测试残留，会被一起上传）。判据：脚本改动多的模组，装机目录里
  会攒几十个 `*.locked.<时间戳>`；清掉后读档模组从 1.26 MB 降到 584 KB。
- 预览图 = `UIRethemed/workshop/<模组>/Preview.png`（1280×720 游戏内截图，<1 MB）。
- 说明 = `UIRethemed/workshop/<模组>/description-{en,zh}.txt`；`About.xml` 的 `<description>` 只放英文。

## 2. 清单与命令

- 全部条目：`UIRethemed/workshop/mods.json`；单个更新：`<模组>-update.json`（结构相同，只放一个对象）。
- 提交：

```bash
cd tools/steam-upload/bin/Release/net10.0
./SteamUpload.exe "D:\工作综合区\rimworld-mod-lab\UIRethemed\workshop\<模组>-update.json"
```

- 工具对每个对象 **提交两次**：`english` 一次（默认语言）、`schinese` 一次（`SetItemUpdateLanguage`），
  各自带 title/description/content/preview/tags/依赖。
- 每个对象可写 `note_en` / `note_zh`，作为工坊「改动说明」（默认 `Initial release` / `初始发布`）。
- 需要 Steam 客户端登录在**同一个 Windows 会话**（桌面会话即可，不用游戏）；`SteamAPI.Init()` 成功会打印用户名。

## 3. 规则

- 标题：英文 `UI Rethemed - <English>`，中文 `UI Rethemed - <中文>`；`About.xml` 的 `<name>` 是
  `UI Rethemed - <English>（中文）`。
- 依赖写在 `About.xml` 的 `modDependencies`：全部依赖 Core（`3832843406`）；读档额外依赖 RimSaves（`1713367505`）。
- 提交后 1–2 分钟内页面缓存才更新；`GetPublishedFileDetails` 短时间返回 `result=9` 不是失败。
- **游戏里点「更新到 Steam 创意工坊」会把默认标题改回 `About.xml` 的 `<name>`**，并可能覆盖说明——
  内容更新一律走本工具，别在游戏里点。
- 说明只在创建条目时写一次（`Workshop.SetWorkshopItemDataFrom(creating:true)`），之后要改就调 SteamUGC。
- 中文说明单独推（`SetItemUpdateLanguage("schinese")` + title/description），不要混进默认英文里。

## 4. 发布后核对

- `https://steamcommunity.com/sharedfiles/filedetails/?id=<id>&l=english` / `&l=schinese`：
  标题、说明、文件大小、更新日期。
- `.../changelog/<id>`：最新一条改动说明是不是这次写的（工具里对应 `note_en` / `note_zh`）。
- 文件大小：和装机目录对得上（KiB/KB 有差异，但数量级不对就是传了垃圾文件）。
- 仓库侧 `About/PublishedFileId.txt` 与新条目 id 一致（工具会写；写不进去时手工补）。
