# EmptyTheater · 《空剧场》

2026 绘蓝杯游戏开发赛（B 组）参赛工程。2D 横版动作。

## 环境

| 项 | 版本 |
|---|---|
| Unity | 2022.3.62f3c1 |
| 渲染管线 | URP 14.0.12（2D Renderer） |
| 关键包 | Cinemachine 2.9.7、Timeline 1.7.7、2D Feature Set 2.0.1 |

## 打开

1. Unity Hub → Add project from disk → 选择本目录
2. 用 2022.3.62f3c1 打开
3. 场景：`Assets/Scenes/Act1_EmptyChair.unity`

## 目录

```
Assets/
  Design/     关卡数据
  Editor/     编辑器工具
  Scenes/     场景
  Settings/   URP 配置
  Art/        美术资源
```

## 灰盒工作流

关卡由 JSON 驱动生成，不在场景里手拖。

```
修改 Assets/Design/act1_layout.json
        ↓
菜单：Theater → 3. Build + Save Act1 Scene
        ↓
重建 Assets/Scenes/Act1_EmptyChair.unity
```

| 菜单 | 作用 |
|---|---|
| Theater → 1. Build Act1 Greybox | 在当前场景生成 |
| Theater → 2. Clear Act1 Greybox | 删除灰盒 |
| Theater → 3. Build + Save Act1 Scene | 新建场景、生成并保存 |

命令行重建：

```
Unity.exe -projectPath <项目路径> -batchmode -quit ^
  -executeMethod EmptyChair.EditorTools.Act1SceneBuilder.BuildAndSaveDefault
```

## 第一幕参数

| 项 | 值 |
|---|---|
| 画布 | 1920 × 1080 |
| 总长 | 13440 px（7 屏） |
| 地面线 | `groundY = 270`（对齐背幕自带地板，画面上 y=810） |
| 平台 | 25 |
| 敌人 | 5（纸人观众 ×3 / 提线木偶 ×2） |
| 饰品 | 3 |
| 触发器 | 6 |
| 主角尺寸 | 72 × 180 px |

## 注意

- 灰盒使用 `Sprites-Default`（不受光照影响），URP 场景没光源也能看见。接入正式美术后应改 `Sprite-Lit-Default`。
- `.unity` / `.prefab` / `.asset` 在 `.gitattributes` 里标为 binary，冲突时**重建而不是手动合并**。
- `Library/` `Temp/` `Logs/` 已被 `.gitignore` 忽略。

## 提交

只按天提交。提交信息格式：`MM/DD 今天做了什么`。
