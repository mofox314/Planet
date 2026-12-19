# Planet

Planet 是一个 Unity 2D 星球建造与经营原型。玩家在环形星球上放置建筑、指定采集工作和选择科技。角色根据路线和任务成本寻找工作，负责采集、搬运、施工、制作和研究。

## 运行项目

1. 在 Unity Hub 安装 **Unity 2020.3.47f1**，然后添加本仓库根目录并打开工程。
2. 等待 Unity 导入资源和解析 [Packages/manifest.json](Packages/manifest.json)。项目使用 URP 10.10.1、uGUI、TextMesh Pro 和 NaughtyAttributes 2.1.4。NaughtyAttributes 通过清单中的 OpenUPM 注册表解析。
3. 打开 [SampleScene.unity](Assets/Scenes/SampleScene.unity)，点击 **Play**。该场景也是 Build Settings 中唯一启用的场景。

| 操作 | 效果 |
| --- | --- |
| **A / D、滚轮向左或向右拨** | 绕星球旋转镜头。每次侧拨平滑转过指定角度，视野越大转得越快。侧拨需要 Windows 鼠标驱动支持横向滚动 |
| **W / S** | 沿星球半径移动镜头，视野越大移动越快 |
| **鼠标滚轮** | 指针在游戏区域时缩放镜头 |
| **左键** | 选中单位，或在建造预览中放置蓝图 |
| **右键** | 在星球网格区域取消建造预览或单位选中 |
| **界面按钮** | 打开建造或科技栏，切换星球图层，控制模拟速度（暂停、1 倍、2.5 倍） |

## 项目结构

| 目录或文件 | 用途 |
| --- | --- |
| [Assets/Scenes](Assets/Scenes) | 主场景。地图、相机、管理器、UI 和 Inspector 引用在这里组装。 |
| [Assets/Script](Assets/Script) | 共享玩法、地图、任务、物品、UI 和基础数据结构。 |
| [Assets/Prefab](Assets/Prefab) | 建筑、蓝图、角色、敌人、物品、UI 和特效资源。建筑专属脚本与自己的 Prefab 放在一起。 |
| [Assets/Shader](Assets/Shader)、[Assets/URP](Assets/URP) | 自定义 Shader、材质和 URP 2D Renderer 配置。 |
| [Assets/FBX](Assets/FBX)、[Assets/Animation](Assets/Animation) | 通用贴图、图标及动画。角色和建筑专用资源也可能位于相应的 Prefab 目录。 |
| [Assets/ConditionAttribute](Assets/ConditionAttribute)、[Assets/Editor](Assets/Editor) | Inspector 条件显示属性与编辑器工具。 |
| [Assets/SerializableDictionary](Assets/SerializableDictionary) | 可序列化集合、Inspector Drawer 和独立示例场景。 |
| [Packages](Packages)、[ProjectSettings](ProjectSettings) | 包版本、Unity 版本、构建场景、图层、输入和渲染配置。 |
| `Library/`、`Logs/`、`UserSettings/`、`UIElementsSchema/`、`.vs/`、`obj/`、`*.csproj`、`*.sln` | Unity 或 IDE 生成的缓存、日志、本机设置及项目文件，由根目录的 [`.gitignore`](.gitignore) 排除。 |

## 源码分区

下表的文件名相对于各行目录。入口脚本附有链接，便于沿引用查看完整实现。

### 共享游戏代码

| 目录 | 文件及职责 |
| --- | --- |
| [Script/Planet](Assets/Script/Planet) | [Planet.cs](Assets/Script/Planet/Planet.cs) 生成极坐标地图与地形，负责坐标转换、寻路和图层切换。 `WaterModule.cs` 更新格子水量、下沉与连通区域均衡，管理水位显示。 `StarfieldBackground.cs` 绘制随机星空背景，`PlanetCore.cs` 绘制居中的圆形地核。 |
| [Script](Assets/Script) · 地图基础 | `Cell.cs` 保存格子索引、占位、可站立状态和邻接关系。 `GridLineManager.cs` 管理网格显示。 `PlanetRigidbody.cs` 对速度应用径向重力并更新位置。 `MathEx.cs` 提供几何判定、环形噪声、弹道和集合运算。 |
| [Script/BaseUnit](Assets/Script/BaseUnit) | `BaseUnit.cs` 管理单位选择、动作事件、受伤和销毁。 `Building.cs` 维护建筑对格子占位与移动连边的影响。 `Organism.cs` 是生物单位组件。 `PlacedObject.cs` 管理蓝图、材料需求和施工进度。 `Demolishable.cs` 提供蓝图和成品共用的拆除工单、寻路、扣除材料和返还逻辑。 |
| [Script](Assets/Script) · 角色与任务 | [Creature.cs](Assets/Script/Creature.cs) 管理角色状态、移动、职业、装备、休息与工作执行。人物选择框使用预制体尺寸，随人物移动和转向，人物动作的缩放和镜像由选择框抵消。 [TaskManager.cs](Assets/Script/TaskManager.cs) 定义任务类型、管理任务与角色分配，并在本帧末的 `LateUpdate` 统一触发重新找任务。 |
| [Script](Assets/Script) · 物品与对象池 | `Item.cs` 定义物品类型、拾取、落地和复用状态。 `PoolManager.cs` 管理单位与物品的 Prefab、图标映射和复用。 `ResourceManager.cs` 目前只提供管理器入口。 |
| [Script/Module](Assets/Script/Module) | `WarehouseModule.cs` 管理库存、需求、物品预留和搬运任务。 `BillModule.cs` 管理配方、缺料、制作队列和成品产出。 |
| [Script/TechnologyTree](Assets/Script/TechnologyTree) | `TechnologyManager.cs` 管理当前研究和建造按钮解锁。 `TechnologyNode.cs` 保存前置科技、进度和解锁建筑。 `TechnologyPanel.cs` 显示节点、连线、进度和研究操作。 |
| [Script/Enemy](Assets/Script/Enemy) | `Bird.cs` 实现飞行、巡航、追踪和跟随。 `EnemyManager.cs` 包含生成计时器。通用 `Damage.cs` 位于 `Script/`，目前仅定义伤害数据骨架。 |
| [Script/DataStructure](Assets/Script/DataStructure) | `PriorityQueue/PriorityQueue.cs` 提供寻路优先队列。 `Qtree/Qtree.cs` 与 `Qtree/QtreeManager.cs` 管理四叉树和范围目标查询。 `UnionFind/UnionFind.cs` 维护连通集合，供水体模拟使用。 |
| [Script/Camera](Assets/Script/Camera)、[Script/NavigationBar](Assets/Script/NavigationBar)、[Script](Assets/Script) | `CameraController.cs` 负责镜头移动、缩放、聚焦。滚轮输入量与缩放滑条的移动距离线性对应，镜头大小按缩放滑条的位置走曲线，近景变化慢，远景变化快。镜头拉远时，W / S 的径向移动更快。 `HorizontalMouseWheel.cs` 接收 Windows 滚轮侧拨消息。 `NavigationBarManager.cs` 切换建造与科技面板。 `MouseManager.cs` 处理格子拾取、选中和放置校验。 `PlacedObjectButton.cs` 创建建造预览并显示悬浮信息。 |
| [Script/BaseUnitInfo](Assets/Script/BaseUnitInfo) | `BaseUnitInfo.cs` 存放单位信息。 `BaseUnitInfoPanel.cs` 显示单位、角色和建造进度。Workload、HP 和材料进度各用三个场景 Text，当前值右对齐，斜杠居中，总量左对齐。 `ActionButton.cs` 将界面动作转给单位。 `BillInfo/BillInfoItem.cs` 和 `BillInfo/BillInfoPanel.cs` 管理制作队列条目和配方界面。 |
| [Script/UI](Assets/Script/UI) | `CustomDropdown.cs` 与 `OptionDataItem.cs` 显示及选择配方。 `ObjectSlider.cs` 更新数值条。 `SimpleButton.cs` 提供悬停和显隐交互。 `UILine.cs` 绘制 UI 连线。 |
| [Script](Assets/Script) · 时间与表现 | `TimeManager.cs` 提供模拟时间、倍率事件和 FPS 显示，启动时将目标帧率设为 120 FPS。 `Sun.cs` 转动日照。 `SimpleEvent.cs` 执行延时销毁与缩放。 `WeatherManager.cs` 是天气组件占位。 `Light/CustomLightNoCulling.cs` 配合 URP 2D 光源调整剔除边界。 |

### 建筑专属组件

以下目录均位于 [Assets/Prefab/Building](Assets/Prefab/Building)。共享的占位、施工、库存和任务逻辑分别位于 `BaseUnit/`、`Module/` 和 `TaskManager.cs`。

| 目录 | 文件及职责 |
| --- | --- |
| `Wood/` | `Wood.cs` 管理砍伐任务及产出，`Sapling.cs` 管理树苗成熟。 |
| `Stone/`、`MiningDrill/` | `Stone.cs` 管理矿种、开采进度和掉落，并使用 `Planet.GetTerrainSprite` 从岩石、铁矿和土层的独立纹理生成弧形地块。三张地形贴图需要保留为独立纹理供运行时生成 Sprite。接缝重叠量由场景中 Planet 的 `Terrain Seam Overlap` 按层高调节。 `MiningDrill.cs` 让钻头穿过下方空格，抵达同列岩层后调用相同的开采逻辑。 |
| `Campfire/`、`Ladder/` | `RestPoint.cs` 注册休息点、记录使用者，`Ladder.cs` 配置垂直通行。 |
| `Garden/`、`Warehouse/` | `Garden.cs` 管理种植格、树苗和成熟树木，`ShowItemNode.cs` 显示仓库物品图标与数量。 |
| `Armory/`、`ResearchBench/` | `Armory.cs` 保留制作选项回调，制作由 `BillModule` 执行。 `ResearchBench.cs` 发起、取消研究任务并累计进度。 |
| `TeslaTower/`、`Trebuchet/` | `TeslaTower.cs` 与 `Trebuchet.cs` 管理游戏内目标选择及攻击，`Lighting.cs` 定位闪电特效，`Projectile.cs` 管理投射物运动及命中。 |
| `Platform/`、`ArbalestTower/`、`BigAss/`、`MachineGunTurret/` | 这些目录包含建筑资源，没有自己的 C# 文件。具体行为以 Prefab 上挂载的组件与资源配置为准。 |

### 渲染和编辑器代码

| 目录 | 文件及职责 |
| --- | --- |
| [Shader](Assets/Shader) | `Building/Building.shader` 在第一次拆除命中后显示黑色轮廓和随剩余 HP 从上往下退去的填充，`PlacedObjectMaterial/PlacedObject.shader` 显示蓝图轮廓、材料和施工两段填充。 `2D_BuildingEmission.shader` 处理建筑发光，`CloudPolarShader.shader` 生成极坐标云层，`EdgeFade.shader` 处理边缘渐隐。 |
| [ConditionAttribute](Assets/ConditionAttribute)、[Editor](Assets/Editor) | `EnumConditionAttribute.cs` 与 `EnumConditionDrawer.cs` 根据枚举值显示 Inspector 字段。 `CalculateCodeLine.cs` 提供 Unity 菜单 **Tools → CalculateCodeLine**。 |
| [SerializableDictionary](Assets/SerializableDictionary) | `SerializableDictionary.cs`、`SerializableHashSet.cs` 实现 Unity 可序列化集合。 `Editor/SerializableDictionaryPropertyDrawer.cs` 绘制 Inspector。 `Example/SerializableDictionaryExample.cs` 与 `Example/UserSerializableDictionaries.cs` 演示用法。 |

## 功能如何串起来

1. **地图与移动**：`Planet.Start` 调用 `GenerateMap`，按半径、角度和图层建立格子。每层的高度等于格子中心半径上的弦宽，相邻层共用边界半径。地形绘制、坐标换算以及建筑和水面缩放使用同一套层级尺寸。场景目前只生成第一层，隐藏切层按钮。在 Planet 的 Inspector 勾选 Generate Second Layer 并重新进入 Play Mode 可恢复第二层。双层模式下，两层地表共用同一张二维噪声图，第二层的取样坐标在噪声图上平移 `(0.15, -0.10)`，使对应的地形相近但有局部起伏。建筑和梯子改变格子占位或连边。角色寻路按预计用时选择路线，地面移动按行走或攀爬速度计时，跳跃按抛物线的持续时间计时。小人沿同一行继续走时，从当前位置直接进入下一格。跳跃路径使用 `MathEx.JumpTrajectory` 计算可通过的抛物线，落点取目标格支撑面的站立位置，双层模式下，相邻图层之间的同高和高低差通行都使用跳跃，在弧线最高处换层。主动跳跃按径向高度差限制，向上最多一格，向下最多两格。小人可以向相邻角度或相邻图层的可落脚平台跳下，寻路会检查弧线和落地条件。角色满 HP 为 100。落地时从空中最高点按径向格数结算，4 格以内无伤，超过 4 格扣 10 HP。工单分配会把剩余滞空时间与落点到工位的行走、攀爬和跳跃时间相加，空中角色只要能预测落点且有可达路径，就能提前接单。落地时结算伤害，存活后开始执行，死亡时释放工单。
2. **资源与建造**：砍树、采矿和制作产出的物品从对应格子的中心生成，随后按物品重力落地。建造按钮创建 `PlacedObject` 预览，`MouseManager` 根据占位格判断能否放置。蓝图所需材料由角色从地面或仓库搬入。搬运派单按小人到材料、材料到交付点的两段预计用时计价。蓝图和仓库可同时安排多名搬运者，分别预留来源和目的地名额，每次交付或结束工单时先清理当前任务，由任务管理器在本帧末通知所有符合条件的角色重新找工单。搬运和施工会把蓝图实际占用的所有可站立格，以及每个占用格左右两侧可站立的相邻格，放在同一组候选里。选择预计到达用时最短的可达站位。小人在蓝图占用格内施工时，站在格内侧边朝中心敲击，在相邻格施工时朝蓝图敲击。每件所需材料对应 2 点施工工作量，材料齐全后开始施工，进度完成时生成正式 `Building`。无需材料的蓝图放置时直接完工。
3. **仓库与制作**：`WarehouseModule` 发布搬运需求并记录库存与预留。制作选项经面板进入 `BillModule`，当前配方凑齐材料后生成制作任务。制作执行后扣除投入物品并生成成品。
4. **科技与解锁**：研究台发布任务，角色完成研究动作后累计科技进度。当前节点、前置关系和建造解锁配置见下文。
5. **水体、空间查询和模拟时间**：水量按格子与连通区域更新。四叉树为鸟和防御设施提供范围查询。共享模拟用 `TimeManager.deltaTime`，镜头和 FPS 显示使用 Unity 的帧时间。
6. **拆除**：施工时，左下角的 **Workload** 条从 0 累计已完成的工作量，最多两种材料在进度条上方并排显示，Wood 优先放左边。每项材料从左到右显示物品图标、名称和数量，第三种材料放在更上一行。悬停建造按钮时，面板显示该建筑的 **Workload** 和所需材料。建筑完工后，满 **HP** 等于所需 **Workload**，面板显示 HP 和剩余建材。进度条使用无刻线的 [ProgressSlider.prefab](Assets/Prefab/UI/ProgressSlider.prefab)，字体和位置可直接在 [SampleScene](Assets/Scenes/SampleScene.unity) 的 `WorkProgressRow` 和 `ShowWorkProgressTextsPool` 编辑。点击 **Demolish** 后，蓝图停止收料和施工，建造标记隐藏。施工进度为 0 的蓝图立即移除，已交付材料逐件按 25% 概率返还。有施工进度的蓝图进入拆除工单，拆除 HP 等于已交付材料件数的两倍。小人每敲一下扣 2 HP，拆下一件材料，该材料有 25% 概率从格子中心掉落。到 0 HP 时释放占位和任务，无材料的目标敲一下即可清除。**CancelDemolish** 保留已造成的损耗，蓝图可通过 **Build** 补料并继续施工。树和矿石沿用采集动作。
7. **星空背景**：每次生成地图时独立随机绘制一张 2048 × 2048 的背景贴图。从云带外侧开始点缀细小的星星，越往外略微增密，多数星点较暗，少量更亮。贴图由后层相机绘制，切换图层时保留。可在 `Planet/StarfieldBackground` 的 Inspector 调整起始距离和贴图覆盖半径。
8. **地核**：地图生成时，在方形底图上随机叠放 160 块较薄的纯色长方块。色块从中心的金黄过渡到外侧的深红，靠近分界的色块取用部分相邻地层的颜色，减弱环带间的色差。最外圈的岩层由厚薄错开的岩块叠成，选色按 [Stone.png](Assets/Prefab/Building/Stone/Stone.png) 的可见像素比例加权。渲染时由 [PlanetCorePolar.shader](Assets/Shader/PlanetCorePolar.shader) 将底图左右首尾相接，形成完整的圆形，放大时仍保留清晰的硬边。地核绘制在 `SunLight` 昼夜遮罩下方，岩层与内部随夜侧变暗。可在场景的 `Planet/PlanetCore` 调整半径比例。

### 当前实现边界

- `EnemyManager.SpawnEnemy` 的生成逻辑已被注释，定时器目前不会生成敌人。鸟类组件仍包含独立行为。
- `WeatherManager` 没有天气更新逻辑。云层已有独立 Shader。 `ResourceManager` 只初始化 `instance`，实际物品与库存由各自模块处理。
- `Armory.OnOptionItemClicked` 为空。 `BillModule.Craft` 的工时和数量完成条件目前由固定分支放行，每次执行直接产出并移除当前制作条目。

## 科技树

### 当前节点和建造解锁

真实节点配置位于 [SampleScene.unity](Assets/Scenes/SampleScene.unity) 的 `TechnologyPanel` 下。节点共用 [TechnologyNode.prefab](Assets/Prefab/UI/TechnologyNode.prefab)，场景为各实例配置名称、前置节点和建筑引用。

| 科技 | 前置科技 | 进度目标 | 节点配置的解锁建筑 |
| --- | --- | ---: | --- |
| **Wood** | 无。打开面板时默认选中。 | 30 | **Warehouse**（仓库）、**Garden**（花园） |
| **Stone** | Wood | 30 | 当前场景未配置 |
| **Water** | Wood | 30 | 当前场景未配置 |

- [SampleScene.unity](Assets/Scenes/SampleScene.unity) 中的 `TechnologyManager.initialPlacedObjectButtons` 控制开局可用的蓝图。当前建造栏的 11 项都已加入这个列表：**Ladder**、**Campfire**、**ResearchBench**、**Sapling**、**TeslaTower**、**Warehouse**、**Garden**、**Armory**、**BigAss**、**MiningDrill** 和 **Trebuchet**。
- 科技节点仍可按前置关系研究。**Wood** 仍关联仓库和花园，两者现在也可以在开局直接建造。
- 三个节点的初始进度均为 0。节点保留了 Inspector 描述字段 `technologyDedscription`，本场景未填描述，面板目前显示名称、进度和操作。

### 玩家如何研究

1. 建造 **ResearchBench**，在研究台的物体信息栏点击 **Research**，启用这个研究台。可先启用研究台，也可先在科技面板选择研究。
2. 打开科技栏，选择节点。选中框随节点大小贴边，进度条显示当前节点的累计进度。当前置科技未完成或节点已研究完成时，面板隐藏 **Research** 按钮。
3. 点击 **Research** 后，已启用的研究台发起研究任务。小人接单并走到研究台，研究动画事件调用 `Creature.Research()`。默认角色 Prefab 每次事件贡献 1 点。
4. 同一时间只有一项当前科技。研究中选择另一项满足条件的科技，会把后续进度投给新目标，原节点保留进度。面板的 **Cancel** 取消当前科技的研究任务，研究台的 **Cancel Research** 单独停用该研究台。
5. 当前完成条件是 `progress > totalProgress`。按默认每次增加 1 点计算，进度显示满 30 后，再触发一次研究事件才会完成。完成时取消研究任务、点亮已研究标记、开放其建造按钮。

### 脚本和场景分工

| 入口 | 职责 |
| --- | --- |
| [NavigationBarManager.cs](Assets/Script/NavigationBar/NavigationBarManager.cs) | 切换科技栏和建造栏，打开科技栏时清除世界物体选中。 |
| [TechnologyPanel.cs](Assets/Script/TechnologyTree/TechnologyPanel.cs) | 从节点容器收集节点，用 `UILine` 绘制前置关系。管理当前查看节点、选中框、进度条、按钮和切换研究。 |
| [TechnologyNode.cs](Assets/Script/TechnologyTree/TechnologyNode.cs) | 持有 `parents`、`totalProgress`、`progress`、研究状态及 `buildings`。控制研究配色和完成标记。 |
| [TechnologyManager.cs](Assets/Script/TechnologyTree/TechnologyManager.cs) | 持有全局当前研究节点，用 `startResearchEvent` 和 `cancelResearchEvent` 通知研究台。启动时按正式建筑建立按钮映射，将非初始按钮移到隐藏容器，解锁时移回建造栏。 |
| [ResearchBench.cs](Assets/Prefab/Building/ResearchBench/ResearchBench.cs)、[TaskManager.cs](Assets/Script/TaskManager.cs) | 研究台监听科技与单位动作事件，创建或取消 `TaskType.Research`。任务管理器处理任务加入、移除和角色重新找工作。 |
| [Creature.cs](Assets/Script/Creature.cs)、[Research.anim](Assets/Prefab/Creature/Creature/Research.anim) | 角色接单后前往研究台，进入 `CreatureState.Research`。动画事件把角色进度经研究台转交给当前科技。 |
| [PlacedObjectButton.cs](Assets/Script/PlacedObjectButton.cs) | 按钮通过蓝图 Prefab 引用正式建筑。点击已开放按钮进入建筑放置预览。 |

### 新增科技或修改解锁

1. 在场景的 `TechnologyPanel.technologyNodeContainer` 下添加 `TechnologyNode.prefab` 实例，设置 `technologyName`、`totalProgress` 和 `parents`，并调整节点位置。运行时按 `parents` 自动生成连线。
2. 把正式建筑的 `Building` Prefab 填进节点的 `buildings`。在 `TechnologyManager.placedObjectButtonContainer` 里预先放置对应的 `PlacedObjectButton`，让按钮引用的蓝图指向同一个正式建筑 Prefab。解锁时会按这个引用查找按钮。
3. 开局可用的按钮加入 `initialPlacedObjectButtons`。需要研究才能获得的按钮由管理器开局移到隐藏容器。若要更改默认查看的节点，设置 `TechnologyPanel.initialTechnologyNode`。
4. 在 Play Mode 检查前置科技锁定、已启用研究台接单、取消及切换时保留进度、完成状态，以及解锁后的建造按钮是否能生成蓝图。

## 后续代码风格

- **文件归属**：共享玩法放在 `Assets/Script/` 的对应模块。单一建筑的组件放在其 Prefab 目录。仅编辑器使用的脚本放在 `Editor/`。新增 `MonoBehaviour` 时让主类名与文件名一致。
- **排版与命名**：沿用项目 C# 的四空格缩进和大括号另起一行。类型、枚举项、方法和事件使用 `PascalCase`。字段、参数和局部变量使用 `camelCase`。管理器沿用现有 `instance` 命名。只有表达简单的查找、判断或状态赋值时才使用短单行写法。
- **Inspector 和生命周期**：沿用相邻组件的字段暴露方式，使用 Inspector 配置 Prefab 引用和参数。 `Awake` 缓存组件、初始化本对象并绑定事件，`Start` 完成依赖其他对象初始化的工作。需要在帧末统一处理的工作放在 `LateUpdate`。新增订阅要跟随组件生命周期解除，参与对象池复用时同时检查重置路径。
- **沿用已有接口**：单位操作通过 `ActionType`、`BaseUnit.GetActionEvent` 和 `UnityEvent` 接入。工作通过 `TaskManager` 与 `Creature`，库存通过 `WarehouseModule`，物品生成通过 `PoolManager`。模拟推进使用 `TimeManager.deltaTime`，相机等独立交互沿用所在组件的时间来源。
- **保留 Unity 序列化绑定**：修改序列化字段名时加上 `FormerlySerializedAs` 并核对场景与 Prefab。移动脚本或资源时保留其 `.meta`。调整枚举值、UnityEvent 方法、动画事件、图层或 Shader 参数时，同时检查已有引用。旧拼写如 `DestoryBaseUnit` 按现有接口调用，新命名使用正常拼写。

### 新增建筑时从哪里改

在 `Assets/Prefab/Building/<建筑名>/` 建立正式建筑和蓝图 Prefab。沿用 `Building`、`PlacedObject` 配置占位、通行点和材料数量，施工工作量等于材料总件数的两倍。库存或配方由现有模块处理。把蓝图绑定到 `PlacedObjectButton`，按需加入初始按钮或科技节点的解锁列表。验证时走一遍预览、放置、材料配送、施工和拆除，并检查任务、占位和事件是否清理。

## 核查记录

已梳理 `Assets/` 内的 **70 个 C# 文件和 6 个 Shader**。用 Unity 2020.3.47f1 随附的 C# 编译器重新编译了运行时与编辑器程序集，两者均通过。编译报告了一条现有警告，`Creature.idleWalkTimer` 字段未使用。Shader 渲染和场景交互尚未在 Unity Play Mode 实测。
