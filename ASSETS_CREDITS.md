# 素材来源与许可登记

> 赛题允许使用网络素材。本文件登记素材来源与许可。
> 当前工程**没有使用任何外部第三方素材**，全部资源由团队成员自制或使用生成式 AI 工具生成。

## 外部素材登记

| # | 文件名 | 来源 | 作者 | 许可 | 备注 |
|---|---|---|---|---|---|
| — | — | 暂无外部素材 | — | — | 全部资源为团队自建 / AI 生成，见下 |

## 生成式 AI 工具

| 用途 | 工具 | 产出 | 说明 |
|---|---|---|---|
| 2D 美术（角色立绘 / 序列帧 / 背景 / 道具 / UI 图标） | 即梦（Seedream 等） | `Assets/Art/**` | 团队提供提示词生成，再自行抠图（绿幕按绿色度键控 + 去溢色）、切帧、归一化、导入 |
| 视频（主角死亡动画帧、结局视频、开场素材） | 即梦（Seedance 等） | `Assets/Art/Characters/DeathFrames/`、`Assets/Art/Ending/ending_sit.mp4` | 生成后抽帧 / 抠图 / 压缩处理 |
| 音乐 / 音效 | 即梦（音频生成）与代码合成 | `Assets/Audio/bgm_*.wav`（生成）、`sfx_*.wav`（部分代码合成：`sfx_step` / `sfx_eshot` / `sfx_edie`） | BGM 与部分音效由团队生成 / 合成 |

> 角色设计、剧情文本、关卡设计、程序代码均为团队成员原创。

## 第三方软件 / 包（不随仓库分发，由 Unity 包管理器提供）

| 名称 | 许可 | 说明 |
|---|---|---|
| Unity 2022.3.62f3c1 | Unity Personal / 官方许可 | 引擎 |
| Universal RP 14.0.12（2D Renderer） | Unity Companion License | 渲染 |
| Cinemachine 2.9.7 | Unity Companion License | 相机 |
| Timeline 1.7.7 | Unity Companion License | 演出时间轴 |
| TextMeshPro / Unity UI（UGUI） | Unity Companion License | 界面（未使用外部字体，文字用引擎内置 LegacyRuntime 字体） |

## 原创资源清单

以下资源由团队成员自制，版权归团队所有：

| 类别 | 内容 |
|---|---|
| 剧情与文本 | 各幕台词、道具叙事、结局文本（团队成员原创） |
| 关卡与数据 | `Assets/Design/act1_layout.json`、`act2_layout.json` |
| 代码与工具 | `Assets/Scripts/**`、`Assets/Editor/**` |
| 关卡 / 场景构建 | `Assets/Scenes/**`（由构建器生成） |
| 生成式美术加工 | 抠图 / 切帧 / 归一化 / 拼接 / UI 预制（`Assets/Editor/**`、处理脚本） |
