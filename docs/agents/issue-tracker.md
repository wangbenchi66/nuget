# 问题追踪器：本地 Markdown

此仓库的 Issue 和规格说明以 Markdown 文件形式存放在 `.scratch/` 目录下。

## 目录规范

- 每个功能对应一个目录：`.scratch/<功能标识>/`
- 规格说明文件：`.scratch/<功能标识>/spec.md`
- 实现 Issue 文件：`.scratch/<功能标识>/issues/<编号>-<标识>.md`，从 `01` 开始编号，禁止合并成单一文件
- Triage 状态记录在每个 Issue 文件顶部的 `Status:` 行（标签词汇详见 `triage-labels.md`）
- 评论和对话历史追加到文件底部的 `## 评论` 标题下

## 当 skill 说"发布到问题追踪器"时

在 `.scratch/<功能标识>/` 下创建新文件（如目录不存在则创建）。

## 当 skill 说"获取相关工单"时

读取引用路径处的文件。用户通常会直接传入路径或 Issue 编号。

## Wayfinder 操作

用于 `/wayfinder`。**地图**是每张工单对应一个**子文件**的文件。

- **地图**：`.scratch/<任务>/map.md`（包含备注 / 已有决策 / 未探索区域）
- **子工单**：`.scratch/<任务>/issues/NN-<标识>.md`，从 `01` 开始编号，问题写在正文；`Type:` 行记录工单类型（`research`/`prototype`/`grilling`/`task`）；`Status:` 行记录 `claimed`/`resolved`
- **阻塞关系**：顶部的 `Blocked by: NN, NN` 行。当列出的所有文件都为 `resolved` 时，该工单解除阻塞
- **前沿工单**：扫描 `.scratch/<任务>/issues/` 中状态为开放、未阻塞、未认领的文件；编号最小者优先
- **认领**：开始工作前设置 `Status: claimed` 并保存
- **完成**：在 `## 答案` 标题下追加答案，设置 `Status: resolved`，然后在 `map.md` 的"已有决策"中追加上下文指针
