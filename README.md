# EmptyTheater · 《空剧场》

2026 绘蓝杯游戏开发赛（B 组）参赛工程。2D 横版动作。

一位白裙少女在剧场后台一路向右，穿过六间后台房间，掉进舞台下方的隐藏空间，
最后在「舞台下方」的巨型场地里对战纸偶 Boss。

## 环境

| 项 | 版本 |
|---|---|
| Unity | 2022.3.62f3c1 |
| 渲染管线 | URP 14.0.12（2D Renderer） |
| 关键包 | Cinemachine 2.9.7、Timeline 1.7.7、2D Feature Set 2.0.1 |

## 打开 / 运行

**编辑器里运行**

1. Unity Hub → Add project from disk → 选择本目录
2. 用 2022.3.62f3c1 打开
3. 打开 `Assets/Scenes/MainMenu.unity`，按 Play

**打包运行**

Unity 菜单 → `Theater → 90. Build Windows Player`
输出 `Build/Windows/EmptyTheater.exe`（约 272 MB）。

## 场景

| 场景 | 内容 |
|---|---|
| `Assets/Scenes/MainMenu.unity` | 主菜单（封面图 `bg_act1_mirrorstage.png`） |
| `Assets/Scenes/Act1_Level.unity` | 第一幕：6 个房间 + 隐藏区 |
| `Assets/Scenes/BossArena.unity` | Boss 场地：56.7 × 25.2 单位，单张 21:9 背景 |

游戏流程：主菜单 → 章节卡 → 6 个房间 → （可选）掉坑进隐藏区 → 关卡尽头 → Boss 场 → 打 Boss。

## 操作

| 按键 | 作用 |
|---|---|
| A / D 或 ← / → | 移动 |
| 空格 | 跳跃（空中可二段跳） |
| Shift | 闪避 |
| J | 近战「断弦鞭」（前方扇形，伤害 2） |
| K | 远程「音符弹」（直线飞行，伤害 1） |
| Esc | 暂停菜单（关卡 / Boss 场） |
| F1 | 调试面板开关（默认隐藏，正式版不用） |
| 回车 / 空格 | 主菜单开始新演出 |
| Esc（主菜单） | 继续上次演出（有存档时） |

## 玩法要点

- **血量**：左上角 5 盏铜脚灯，掉血熄灭；血空 → 黑屏 → 回本房间起点
- **背刺**：绕到敌人背后攻击，伤害 ×1.5
- **纸人观众**：扔节目单、近身拍手
- **提线木偶**：近战冲刺型
- **纸偶 Boss**：三阶段，阶段间无敌演出；二阶段会把玩家拽过去（可跳跃挣脱）；顶部血条
- **隐藏区**：第 4 个房间的坑掉下去进入「舞台下方」，捡到「断裂的琴弦」并触发叙事文字，走到尽头出口回到主路径
- **存档**：PlayerPrefs（`ec_items`）记录拾取过的物品

## 目录

```
Assets/
  Design/     关卡数据 act1_layout.json
  Editor/     编辑器工具（场景构建、导入设置、打包）
  Scenes/     场景
  Scripts/    玩法脚本
  Art/        美术资源
  Audio/      音效（代码合成）
  Settings/   URP 配置
```

## 关卡重建（数据驱动）

关卡由 JSON 驱动生成，不在场景里手拖。

```
修改 Assets/Design/act1_layout.json
        ↓
菜单：Theater → 13. Build Act1 Level
        ↓
重建 Assets/Scenes/Act1_Level.unity
```

| 菜单 | 作用 |
|---|---|
| Theater → 13. Build Act1 Level | 重建第一幕关卡场景 |
| Theater → 14. Build Main Menu | 重建主菜单场景 |
| Theater → 15. Build Boss Arena | 重建 Boss 场地场景 |
| Theater → 90. Build Windows Player | 打包 Windows 版 |
| Theater → 95. Diagnose Marionette | 诊断木偶脚底对齐 |
| Theater → 98. Clear Save | 清空存档 |
| Theater → 99. Diagnose Visual Switch | 诊断动画状态切换 |

命令行重建：

```
Unity.exe -projectPath <项目路径> -batchmode -quit ^
  -executeMethod EmptyChair.EditorTools.Act1LevelBuilder.BuildAndSave
```

## 第一幕参数

| 项 | 值 |
|---|---|
| 画布 | 1920 × 1080（相机正交 5.4，视野 10.8 高） |
| 房间宽 | 25.2 单位（一张 21:9 背景） |
| 地面线 | `groundY = 2.70` |
| 关卡总长 | 151.2 单位（6 个房间） |
| 平台 | 43 |
| 敌人 | 9（纸人观众 7 / 提线木偶 2） |
| 隐藏区 | x 200 ~ 219.2，出口 x=218.4 |
| Boss 场 | 56.7 × 25.2，相机 25.6 × 14.4 |

## 注意

- `.unity` / `.prefab` / `.asset` 在 `.gitattributes` 里标为 binary，冲突时**重建而不是手动合并**。
- `Library/` `Temp/` `Logs/` `Build/` 已被 `.gitignore` 忽略。
- `Assets/Art/Platforms/Placeholder/` 是队友的占位图（PPU=1），批量导入脚本已排除该目录。

## 提交

只按天提交。提交信息格式：`MM/DD 今天做了什么`。
