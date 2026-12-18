# 空剧场 · Empty Theater

2026 绘蓝杯游戏开发赛（B 组）参赛工程。2D 横版动作。

> 第一幕　序曲　Overture
> 第二幕　幕间休息　Intermission
> 终幕　散场以后　After the Final Curtain

白裙少女塞西莉亚·霍洛韦在剧院后台醒来，手里攥着一截断弦。她一路向右——
穿过后台、红幕、舞台，遇见那位剧场看守，捡到「琴头」与名册，
与「提线纸偶」、乐池里的「首席」交手，最终回到摄影棚，
面对那架能让夜晚重新开始的旧摄影机。

## 环境

| 项 | 版本 |
|---|---|
| Unity | 2022.3.62f3c1 |
| 渲染管线 | URP 14.0.12（2D Renderer） |
| 关键包 | Cinemachine 2.9.7、Timeline 1.7.7 |

## 打开 / 运行

**编辑器里运行**

1. Unity Hub → Add project from disk → 选择本目录
2. 用 2022.3.62f3c1 打开
3. 打开 `Assets/Scenes/MainMenu.unity`，按 Play

**打包运行**

Unity 菜单 → `Theater → 90. Build Windows Player`，输出 `Build/Windows/EmptyTheater.exe`（Windows x64）。
命令行：

```
Unity.exe -projectPath <项目路径> -batchmode -quit ^
  -executeMethod EmptyChair.EditorTools.BuildGame.BuildWindows
```

## 流程

| 场景 | 内容 |
|---|---|
| `MainMenu.unity` | 主菜单：开始新演出 / 继续演出 / 设置 / 操作说明（H）/ 难度（简单·困难） |
| `Act1_Level.unity` | 第一幕：8 个房间。第 0 间是无怪开场房（章节卡 → 苏醒站起 → 独白 → 操作说明牌），往右才进入有怪房间 |
| `BossArena.unity` | 中 Boss：提线纸偶（三阶段，纸偶会提线拽人） |
| `Act2_Level.unity` | 第二幕：8 个房间（绞盘房 / 乐器库 / 化妆间 / 放映室 / 废弃观众厅 / 地下通道……无隐藏区） |
| `BossArena_Final.unity` | 最终 Boss：首席（刀剑 Boss，两阶段，乐池·排练厅背景，5 条钢丝） |
| `EndingA.unity` | 终幕·摄影棚：听看守说完后选择「按下」或「打碎」摄影机 |
| `EndingB.unity` | 终幕·舞台：坐上椅子 → 结局视频 → 「终幕　散场以后」→ 主菜单 |

流程：
主菜单 → **第一幕**（开场房 → 7 间房 → 第一幕终点）→ **BossArena**（击败提线纸偶 → 拾取「已故人员身份信息」名册 → 走到场地右端）→ **第二幕** → 第二幕终点 → **BossArena_Final**（击败首席 → 拾取「缺琴头的小提琴」→ 与「琴头」合成「小提琴」→ 走到右端）→ **EndingA** →（按下：回主菜单 / 打碎：EndingB → 主菜单）

## 操作（可在 设置 里改键，H 看完整说明）

| 动作 | 默认键 |
|---|---|
| 移动 | A / D（或 ← / →） |
| 跳跃 / 二段跳 | 空格 |
| 冲刺（期间无敌） | 左 Shift |
| 近战「断弦鞭」 | J |
| 远程「音符弹」 | K |
| 交互 / 对话 / 看牌子 | Y |
| 下穿钢丝 | S / ↓ + 空格（同时按） |
| 喝药（药瓶） | H（可在设置里改键；最多带 3 个，每瓶回复 3 点血） |
| 暂停（继续 / 重新开始 / 返回主菜单 / 设置） | Esc |
| 三选一奖励 | 1 / 2 / 3 |
| 开发者模式（测试用） | F2 开关「一刀秒」：近战/远程命中即击败敌人与 Boss（无视阶段锁，默认关闭） |

主菜单：回车 / 空格 开始新演出；Esc 继续（有存档时）；H 操作说明。

## 玩法要点

- **血条**：左上角金边血条；受伤有闪烁无敌帧；冲刺期间无敌
- **死亡**：简单模式 → 显示「从第一个小节再来一遍。」→ 重载当前场景、从当前房间起点重来（房间波次与怪物重置）；困难模式 → 清空存档从第一幕开始
- **药瓶**：清完房间掉药瓶（Boss 转阶段也掉）；拾取后存起来，**最多 3 个**；按**喝药键**（默认 H，可改键）喝一瓶回复 **3 点血**（满血时不会喝，满 3 个时地上的药瓶不消耗）
- **锁门**：房间战斗期间两侧的门会锁住，清完才打开
- **出场特效**：每波怪出现时脚下纸屑炸开 + 缩放弹出
- **三选一强化**：清完房间进下一间时出现——重弓 / 强奏 / 延音 / 快板 / 安可（效果数值见卡片说明）
- **钢丝平台**：单向平台，从下往上可穿，S / ↓ + 跳跃（同时按）下穿；第一幕 16 条、第二幕 22 条（每房间 2~3 条）、Boss 场 5 条
- **第一幕隐藏区**：第 4 间房地板缺口掉下去 → 舞台下方 → 拿「琴头」→ 走尽头出口回主路径（第二幕没有隐藏区）
- **Boss 场**：进场锁门、Boss 名卡 + 特写镜头、顶部血条；两端有常驻边界墙；钢丝 5 条（中间最高，高于 Boss 头顶）
- **存档**（PlayerPrefs）：物品 `ec_items`、强化 `ec_upg_*`、进度（场景+房间）`ec_prog_scene` / `ec_prog_room`、Boss 通关 `ec_boss_cleared`、难度 `ec_hard`、音量 `vol_*`、键位 `key_*`
  - 「继续演出」读取上次场景与房间；「开始新演出」清空存档；结局后清档
- **开场**：章节卡演完后，主角躺地苏醒 → 站起 → 开场独白 → 解锁操作；继续 / 死亡重开跳过
- 敌人：纸人观众（扔节目单）、纸蛾（三连发 / 单发弹幕）、提线木偶（冲刺型）；第二幕怪物血量更高

## 目录

```
Assets/
  Design/     关卡数据 act1_layout.json / act2_layout.json
  Editor/     编辑器工具（场景构建、导入设置、打包）
  Scenes/     7 个正式场景 + 旧场景
  Scripts/    玩法脚本
  Art/        Act1 / Act2 / Boss / Characters / Ending / Props / UI / Platforms
  Audio/      BGM 与音效（wav）
  Resources/Items/  持有物 HUD 图标
  Settings/   URP 配置
```

## 重建场景（构建器）

场景均由编辑器脚本生成，不在场景里手拖（`.unity` 冲突时重建而不是合并）。

| 菜单 | 作用 |
|---|---|
| Theater → 5. Fix Sprite Import Settings | 统一贴图导入（PPU 等） |
| Theater → 13. Build Act1 Level | 重建 `Act1_Level.unity` |
| Theater → 14. Build Main Menu | 重建 `MainMenu.unity` |
| Theater → 15. Build Boss Arena | 重建 `BossArena.unity` |
| Theater → 16. Build Ending A (Studio) | 重建 `EndingA.unity` |
| Theater → 17. Build Ending B (Chair) | 重建 `EndingB.unity` |
| Theater → 18. Build Act2 Level | 重建 `Act2_Level.unity` |
| Theater → 18b. Fix Build Scene List | 修正 EditorBuildSettings 场景列表 |
| Theater → 19. Build Final Boss Arena | 重建 `BossArena_Final.unity` |
| Theater → 90. Build Windows Player | 打包 Windows 版 |
| Theater → 98. Clear Save | 清空存档 |

命令行重建：

```
Unity.exe -projectPath <项目路径> -batchmode -quit ^
  -executeMethod EmptyChair.EditorTools.Act1LevelBuilder.BuildAndSave
```

## 参数

| 项 | 值 |
|---|---|
| 画布 | 1920 × 1080（关卡相机正交 5.4，视野 10.8 高；Boss 场视野 14.4 高） |
| 房间宽 | 25.2 单位（一张 21:9 背景） |
| 地面线 | `groundY = 2.70` |
| 第一幕 / 第二幕总长 | 8 个房间 = 201.6 单位 |
| 隐藏区 | 仅第一幕：x 260 附近 |
| Boss 场（中） | 56.7 × 25.2（旧图 `boss_arena_full.png`） |
| Boss 场（最终） | 58.8 × 25.2（新图 `boss_arena2_full.png`） |
| 钢丝 | 第一幕 16 条 / 第二幕 22 条 / Boss 场各 5 条 |

## 注意

- `.unity` / `.prefab` / `.asset` 在 `.gitattributes` 里标为 binary，冲突时**重建而不是手动合并**。
- `Library/` `Temp/` `Logs/` `Build/` 已被 `.gitignore` 忽略。
- 素材来源见 [ASSETS_CREDITS.md](ASSETS_CREDITS.md)。

## 提交

只按天提交。提交信息格式：`MM/DD 今天做了什么`。
