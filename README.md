# Vacuum Gas Pump（真空泵）

![Cover](preview.png)

- **Steam 创意工坊**：https://steamcommunity.com/sharedfiles/filedetails/?id=3858594590
- **GitHub 源码仓库**：https://github.com/zheng-fc/ONI-VacuumGasPump

> **Powered by AI / AI 开发制作声明**：本 Mod 的代码实现、功能说明及封面图片均由 AI（人工智能）辅助设计并生成，经由人类作者审核、编译与游戏内验证。如遇任何问题或有改进建议，欢迎留言反馈。

为《缺氧》（Oxygen Not Included）新增专用工业建筑——**真空泵（`VacuumGasPump`）**：保持与原版气泵一致的 `500 g/s` 排气速率，耗电量翻倍为 `480 W`，但拥有**大范围连通空间广域抽气能力**，专门解决后期大房间、火箭仓或密闭设备间抽真空极其缓慢的痛点。

## 核心参数对比

| 参数 | 原版气泵 | 真空泵（默认） |
| :--- | :--- | :--- |
| 最大气体输出速率 | `500 g/s` | **`500 g/s`**（完全一致） |
| 工作耗电量 | `240 W` | **`480 W`**（2 倍；抽成真空后自动待机 `0 W`） |
| 抽气覆盖范围 | 周围 2 格（5 格菱形） | **半径 8 格（17×17 连通区域）**，建造与选中时实时高亮预览 |
| 物理阻隔规则 | — | 基于 BFS 连通扫描，**可畅通穿过透气砖、网格砖与气动门**，同时**严格受实心墙、关闭气闸与水门阻挡**，绝不穿墙抽气 |
| 残余低压气体清理 | 仅依赖缓慢气体扩散 | 单次 200ms 步长可并行扫清连通区域内多达 32 格微量残气，极速抽成完全真空 |

## 建造与获取
- **建造菜单**：**「通风」**分类（紧随原版气泵之后）。
- **解锁科技**：**改良气体管道**（`ImprovedGasPiping`）。
- **建造材料**：`100 kg` 任意金属，采用**暗夜黑金（Obsidian & Gold）**金属外观涂装（含建造菜单/科技树图标与建造预览），与原版气泵一眼区分。

## 模组配置选项
进入主界面 **「模组」→ 本 Mod 右侧「选项」**，支持实时调整以下参数：
- **真空泵抽气半径 (格)**：`3 ~ 16 格`（默认 `8 格`，覆盖 `17×17` 连通区域）。
- **最大输出速率 (g/s)**：`100 ~ 1000 g/s`（默认 `500 g/s`，与原版一致）。
- **工作耗电量 (W)**：`120 ~ 2000 W`（默认 `480 W`，即原版 2 倍）。

## 兼容性说明
- 兼容《缺氧》本体及所有 DLC（`supportedContent: ALL`）。
- 已静态打包 `PLib`，无需任何前置依赖 Mod。
- *注意：由于新增了建筑，若未来需要卸载本 Mod，请先拆除存档中已建造的真空泵。*

## 安装与编译
- **玩家安装**：将发行包解压至 `%USERPROFILE%\Documents\Klei\OxygenNotIncluded\mods\local\VacuumGasPump\`，重启游戏并在模组列表中启用即可。
- **开发者编译**：
  ```powershell
  dotnet build VacuumGasPump.csproj -c Release
  ```

---

## English Summary

> **Powered by AI / Code by AI**: This mod's code, documentation, and cover artwork were developed and generated with AI assistance, and reviewed/verified by the author. Feedback and bug reports are always welcome.

**Vacuum Gas Pump** adds a specialized industrial gas pump (`VacuumGasPump`) designed to evacuate enclosed chambers into a true vacuum dramatically faster while remaining balanced.

- **Same Output, 2× Power**: Outputs at vanilla **`500 g/s`** for **`480 W`** (auto-idles at `0 W` once vacuum is reached).
- **Wide BFS Suction Range**: Reaches gases up to **8 tiles away (17×17 area)** through connected open space — **passes cleanly through Airflow Tiles, Mesh Tiles, and Pneumatic Doors**, while remaining **strictly blocked by solid tiles, closed airlocks, and liquid locks** (never pulls through walls), with live build/select range preview.
- **Fast Micro-Packet Cleanup**: Sweeps up to 32 low-pressure trace gas cells per 200ms tick instead of waiting forever for slow gas diffusion.
- **Obsidian & Gold Finish**: Distinct dark gunmetal-obsidian chassis with brushed gold accents across completed pumps, previews, and UI icons for instant visual recognition.
- **Configurable**: Customize suction radius (`3–16`), pump rate (`100–1000 g/s`), and wattage (`120–2000 W`) via Mod Options. Zero external dependencies.
