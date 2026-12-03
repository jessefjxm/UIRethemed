# 仓库卫生

这个仓库同时装着**发布物**（`UIRethemed/`）和**开发临时物**（`_probe/`、`_decomp/`、`testdata*/`、成堆截图）。
提交前不注意很容易把几万个临时文件一起推上去。下面几条都是 2026-12-03 真实踩过的。

## 1. 只 stage 明确的路径

**不要**在这个仓库用 `git add -A` / `git add .`：会把 `_probe/`、`_decomp/`、`_tmp/`、`MapShots/`、
根目录截图，以及 `src/RimExodus` 这类**内嵌 git 仓库**（会被当成 gitlink，推上去是个空壳 + warning）
一起 stage 进来（实测一次 12,000+ 文件）。

```bash
git add docs/design/xxx.md UIRethemed/UIRethemedAssign/About/About.xml   # 显式路径
git add -u -- "交接-2026-12-03-xxx.md"                                    # 只删指定文件
git status --short && git show --stat HEAD                                # 提交后核对文件数
```

- 提交**之前**用 `git status --short` 看一遍，`git show --stat` 看是否出现不该有的目录。
- 发现加错了但**还没 push**：`git reset --soft HEAD~1 && git reset`（工作区不动），然后按显式路径重来。
- 已经 push 了就别改写历史，用 follow-up 提交修正。

## 2. `.gitignore` 的边界

```text
**/bin/  **/obj/  **/1.7/Assemblies/*.dll  **/1.7/Assemblies/*.pdb
testdata*/  _attic/  _tmp/  .DS_Store
交接-*.md  HANDOFF*.md  STATUS.md
```

- 构建产物不进仓库，`docs/*.png` 和 `About/Preview.png` 进仓库。
- 交接/状态文档不进仓库（见 §4），放 `_attic/` 或会话里。

## 3. 行尾：仓库是 CRLF，脚本改文件别写坏

仓库里的 `.cs`/`.md` 都是 **CRLF**。用脚本改文件时的安全写法：

```python
s = io.open(p, encoding='utf-8', newline='').read()   # 原样读，保留 \r\n
s = s.replace('\r\n', '\n')                            # 归一到 LF 再改
# ... 改内容 ...
io.open(p, 'w', encoding='utf-8', newline='').write(s.replace('\n', '\r\n'))  # 原样写
```

- **不要**对已经有 `\r` 的字符串用 `newline='\r\n'` 写：会变成 `\r\r\n`，整份文件行间多出空行，
  必须 `raw.replace('\r\r\n','\r\n')` 修回。
- 写完全仓检查：`grep -c $'\r\r' AGENTS.md` 应为 0；改完用 `git diff -w --stat` 确认 diff 只含真实改动。
- 用 `write`/`edit` 工具改文件不会碰行尾；坏行尾都来自手写脚本。

## 4. 文档放哪

| 内容 | 位置 |
|---|---|
| 架构、几何、配色、集成设计 | `docs/design/` |
| 问题复盘（现象/判据/根因/修法/验证） | `docs/problems/` |
| 测试循环、排队、发布流程 | `docs/workflow/` |
| 模组自己的实机截图 | `UIRethemed/<模组>/docs/` |
| 一次性的交接、过程记录 | 会话里或 `_attic/`，**不进仓库** |

判断标准：**半年后还有人要照着做**的才进 `docs/`；「本轮改了什么、下一步做什么」属于会话交接。

## 5. 提交

- 提交信息中文，写清「改了什么、为什么」；一个主题一个提交。
- 改模组代码时 `src/<模组>/Source` 和 `UIRethemed/<模组>/Source` 两份一起改（后者是仓库里的副本），
  构建产物用 `sha256sum` 核对后再装机。
