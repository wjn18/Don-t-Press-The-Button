# DontPressButton

2D 平台跳跃 Unity 项目。包含玩家移动/跳跃/冲刺、摄像跟随、关卡编辑工具与首关内容。

## 环境要求

- **Unity 2022.3.62f1**（推荐与项目一致）
  - 项目版本见 `ProjectSettings/ProjectVersion.txt`
  - 中国版 `2022.3.62f1c1` 与国际版 `2022.3.62f1` 通常可互相打开
- **渲染管线**：URP 2D（依赖已写在 `Packages/manifest.json`）

## 快速开始

```bash
git clone https://github.com/jh489/DontPressButton.git
cd DontPressButton
```

1. 打开 **Unity Hub** → **Add project from disk**，选择项目根目录
2. 首次打开会生成 `Library/` 并下载 Package，等待导入完成
3. 在 Project 窗口打开场景：**`Assets/Levels/Level_001.unity`**
4. 点击 **Play** 运行

> 请优先使用 `Level_001`。`Assets/Scenes/SampleScene.unity` 为开发测试场景，缺少关卡初始化与摄像跟随，体验不完整。

## 操作说明

| 操作 | 按键 |
|------|------|
| 左右移动 | `A` / `D` 或方向键 |
| 跳跃 | `Space` / `W` / 上方向键 |
| 冲刺 | `Left Shift` / `K` |

## 项目结构

```
Assets/
├── Anima/          # 玩家动画与 Animator Controller
├── Art/            # 美术资源
├── LevelData/      # 关卡数据库与关卡定义
├── Levels/         # 关卡场景（Level_001 等）
├── Prefab/         # Player、Map、Goal 等预制体
├── Scenes/         # 测试场景
├── Scripts/        # 游戏逻辑与编辑器工具
│   ├── Level/      # 关卡运行时与数据
│   └── Editor/     # 关卡创建/编辑工具
└── Settings/       # URP 渲染设置
```

## 关卡系统

- 每个关卡场景根节点为 **LevelRoot**，包含出生点（SpawnPoint）、终点（Goal）等标记
- 进入 Play 后，`LevelBootstrap` 会根据出生点生成或重置玩家位置
- 使用菜单 **DontPressButton → Level Editor** 可创建与管理关卡

## 常见问题

**Q: Clone 下来后 Unity 要导入很久？**  
A: 正常。`Library/` 不入库，需在本机重新生成。

**Q: 打开后报错找不到脚本？**  
A: 等待 Unity 编译完成；若仍报错，确认 Unity 版本为 2022.3 LTS。

**Q: 摄像机不跟随玩家？**  
A: 确认打开的是 `Level_001`，且 Main Camera 上挂有 `CameraFollow` 组件。

**Q: 需要 Hot Reload 吗？**  
A: 不需要。该插件为本地开发工具，未包含在仓库中，不影响运行。

## 仓库

https://github.com/jh489/DontPressButton
