# Sky-Fighter-jet · 空天战机（Unity 2D 俯视角射击）

一款用 Unity 开发的 Windows 俯视角射击小游戏。玩家操控战斗机抵御四面来袭的敌人，击落敌机得分。

## 玩家手册

| 操作 | 按键 |
|---|---|
| 移动 | WASD / 方向键 |
| 瞄准 | 鼠标（机身跟随鼠标旋转） |
| 射击 | 自动持续射击 |
| 暂停游戏 / 倒计时中返回暂停菜单 | Esc |
| 结算时返回选关 / 选关时返回首页 | Esc |
| 重玩本关 | R（结算界面） |

- **选关**：首页点击“开始游戏”或“困难模式”进入选关界面，两种模式共用解锁进度。
- **暂停**：点击“继续游戏”后倒计时 3 秒恢复战斗。“重新开始”按当前难度重开本关。“退出游戏”返回选关，只有首页的“退出游戏”会关闭游戏。
- **关卡 1/2**：生存型——倒计时归零时存活即胜
- **关卡 3**：波次型——清空全部 3 波即胜
- 血量归零即失败。击落敌人得分。

## 项目结构

```
Assets/空天战机/
├── Scripts/          运行时代码
│   ├── GameBootstrap.cs   启动自举（进 Play 自动搭场景）
│   ├── GameConfig.cs      全局数值 + 4 类敌人定义
│   ├── LevelConfig.cs     3 关配置（生存/波次两种逻辑）
│   ├── LevelLibrary.cs    关卡资源加载（资源优先、代码回退）
│   ├── ProgressManager.cs 解锁进度（PlayerPrefs）
│   ├── PlayerController.cs / Bullet.cs / Enemy.cs / EnemySpawner.cs
│   ├── FxManager.cs / HitParticle.cs  命中粒子
│   ├── GameFeel.cs        屏幕震动 / 命中停顿 / 红闪
│   ├── AudioManager.cs    程序化合成音效（无外部素材）
│   ├── FighterModel.cs    玩家与四种敌机的低多边形模型
│   └── ShapeFactory.cs / Starfield.cs  弹药、备用图形和星空背景
├── Editor/           编辑器工具（不进构建）
│   ├── LevelAssetGenerator.cs  一键生成关卡可视化资源
│   └── BuildScript.cs          一键构建 Windows 版本
└── Resources/Levels/ （运行菜单生成后）可视化关卡资源
Docs/空天战机_游戏设计文档_GDD_v0.1.md   游戏设计文档 v1.0
```

## 编辑器菜单

Unity 顶部菜单 **空天战机**：

- **生成关卡资源**：把代码内置的 3 关配置转成 `Resources/Levels` 下的 `.asset`，之后可在 Inspector 可视化调参（运行时优先读资源）
- **构建 Windows 版本**：一键构建到 `Builds/Windows/空天战机.exe`（1280×720 窗口模式）

## 调参入口（无需改代码）

### 一、角色配置层级（改数值 + 换美术资源）★推荐

这是最直观的方式：场景里有一套物体层级，每个角色独立配置，**还能直接替换贴图**。

1. 菜单「**空天战机 → 生成角色配置层级**」一键创建：
   ```
   ActorConfigs
   ├── Player          （玩家配置）
   └── Enemies
       ├── 追击机 Chaser
       ├── 炮击机 Gunner
       ├── 俯冲机 Diver
       └── 重甲机 Tank
   ```
2. 点开任意子物体，Inspector 里的 `Actor Config` 组件可改：
   - **Sprite**：留空时使用运行时生成的 3D 战机，拖入图片后该机型改用 2D 贴图。
   - **World Scale**：调大小
   - **Override Values**：勾选后，下面填的数值才生效（不勾则用默认）
   - 生命、速度、撞击伤害、得分、射击间隔、子弹伤害、颜色
3. **换美术**：把图片导入 Unity → 在 Inspector 把 Texture Type 设为 `Sprite (2D and UI)` → Apply → 拖到配置物体的 Sprite 字段 → Ctrl+S 保存场景
4. 保存场景后运行即生效

> 没有配置层级时，游戏使用默认战机模型和默认数值。运行时展开战机下的 `Fighter 3D` 子物体即可在 Scene 视图查看网格。模型的侧倾独立于根物体，不改变 2D 碰撞和射击方向。

### 二、全局数值（GameTuning）
创建一个空物体挂 `Game Tuning` 组件，可改：射速、子弹速度与存活、同屏上限、粒子、场地边界等全局项。

### 三、关卡资源（时长/敌人池/波次）
菜单「空天战机 → 生成关卡资源」后，到 `Assets/空天战机/Resources/Levels/` 改 3 个 `.asset`。

**优先级**：角色配置层级（Override Values 勾选时） > GameTuning > 代码默认值；关卡 `.asset` > 代码内置配置。
代码里的 `GameConfig.cs` / `LevelConfig.cs` 是「默认值兜底」，正常不需要改。

## 数值平衡口径（M5 核算）

| 指标 | 数值 |
|---|---|
| 玩家理论 DPS | 50/秒（5 发/秒 × 10 伤害） |
| 击杀耗时 TTK | 追击 0.4s / 炮击 0.6s / 俯冲 0.3s / 重甲 2.4s |
| 敌人生成率 | 关1 平均 0.78 只/秒（末段 1.67）、关2 平均 0.90（末段 2.0） |
| 玩家理论清怪率 | 2.5 只/秒（全命中追击机） |
| 同屏敌人上限 | 40（防止无解弹幕） |

末段生成率接近清怪率形成压力，上限兜底，平衡健康。

## 已知设计取舍

- 战机网格由代码生成，使用 Resources/FighterHull.shader 绘制明暗和高光。首页和关卡背景使用 Resources 下的图片，音效为程序化合成波形。
- 关卡配置为代码定义 + 可一键转 ScriptableObject 资源（环境所限，未直接生成 .asset）
- 战斗机机身随鼠标旋转、枪口朝正前方（D1）；武器单管、可替换模块雏形（D3）
