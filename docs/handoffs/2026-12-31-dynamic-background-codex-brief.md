# XISURA 动态背景重制任务书（交付 Codex 协同设计与素材/方案调研）

> **日期**：2026-12-31  
> **状态**：**暂停编码，先对齐美术天花板、技术架构、开源素材与 9×6 方案矩阵**  
> **目标分支**：`rust-rewrite`（当前提交：`f1bd614`）  
> **工作树路径**：`C:\Users\Administrator\Documents\ChatGPT\蛟龙\.worktrees\rust-rewrite`

---

## 1. 项目背景与工作区定位

### 1.1 应用技术栈与资源预算
- **客户端框架**：Tauri v2 + React 19 + TypeScript + Vite 6（Windows WebView2）。
- **当前体积与内存基线**：Release 可执行文件 `19.35 MB`，常驻内存约 `33.7 MB`（需严格控制图形引擎引入后的包体积与显存/内存增量，避免拖垮轻量控制台体验）。
- **前端工程目录**：`rust/apps/xisura-app/`
- **背景唯一替换接缝**：
  - 组件：`rust/apps/xisura-app/src/components/BackgroundLayer.tsx`
  - 静态母版资产（共 9 套）：`rust/apps/xisura-app/public/ModeScenes/<sceneId>/plate-16x10.png`
  - 前端原型描述：`rust/apps/xisura-app/src/api/bridge.ts`（`STATIC_BACKGROUNDS`）
  - 后端契约：`rust/crates/jiaolong-contracts/src/modes.rs`（`StaticBackgroundCatalog`）
- **现有动态背景原型（仅作反面/起点参考，尚未接入主程序）**：
  - 引擎：`rust/apps/xisura-app/src/bg/`（`sceneMeta.ts`、`sceneGeometry.ts`、`shaders.ts`、`XisuraBgEngine.ts`、`ProceduralBackground.tsx`）
  - 工坊：`rust/apps/xisura-app/src/bg-studio/`（`BgStudioApp.tsx`、`bg-studio.css`、`main.tsx`）
  - 启动器：`rust/prototypes/bg-studio/启动动态背景工坊.ps1`（端口 `4285`）

### 1.2 不可触碰红线与工程护栏
- **在用户最终确认并验收通过前**：**严禁**修改 `BackgroundLayer.tsx`，**严禁**删除或覆盖 `public/ModeScenes/*/plate-16x10.png`。
- **绝对禁止触碰**：`release108`、`Service.wxs`、已安装的 C# 服务 `JiaolongControlService`（需保持 `Running`）。
- **前端护栏必须全为 0**：
  - `legacy=0`：禁止出现 `JiaolongMark|HeroLogo|经典模式|className="well"|cursor-ambient-field`
  - `cursors=0`：禁止自定义 `cursor: grab|grabbing|crosshair|ns-resize|move`
  - `accentInIcon=0`：`KineticIcon.tsx` 内禁止 `var(--accent)|--accent-rgb`

---

## 2. 用户核心需求与硬性质量门禁（≥ 90/100）

### 2.1 三项硬需求
1. **对标并超越 9 套原始静态母版**  
   以 9 张 `plate-16x10.png` 为视觉基准，保留甚至超越原图的电影级构图、光学质感、微细节丰富度，以及**右侧遥测卡片所需的深邃暗部负空间**（严禁发灰、发白、脏糊的廉价霓虹光）。
2. **9 大母题 × 至少 6 种可选风格 = ≥ 54 套高阶方案**  
   每一种模式背景**至少提供 6 种视觉语言明确区分、审美全部达到 90/100 以上的可选风格**（**严禁**只改色相/速度/粒子密度的“凑数变体”），并集成进独立交互工坊供用户实时切换、并排/拉帘对比、模拟磨砂玻璃面板可读性与拖动过渡进度条。
3. **真正的元素级物理联动过渡（零淡入淡出、零通用扩散遮罩）**  
   任意两个背景（哪怕属于完全不同的材质类型，如 `液态翡翠 ↔ 石墨层岩`、`炽焰星云 ↔ 红光断层`）切换时，画面上的实体元素（微粒、丝带、3D 碎晶/矩形玻璃/六边压甲/折面、体积流场）必须真实运动、拆解、流动、重塑与重新打光，**严禁**出现 `opacity` 交叉淡入淡出或千篇一律的圆形冲击波擦除。

### 2.2 提交前强制自审量表（满分 100 分，总分 < 90 分必须打回重做）

| 维度 | 权重 | 满分标准 | 零容忍红线（触发即打回） |
| :--- | :---: | :--- | :--- |
| **1. 原图神韵与高级感** | 30 分 | 构图张力、色彩纯度、明暗节奏与负空间达到旗舰品牌官网/电影级开场水准 | 整体发灰发白、廉价塑料感、破坏右侧磨砂玻璃卡片视觉层级、风格凑数重复 |
| **2. 材质微细节与光学真实感** | 25 分 | 具备可信的反射/折射/菲涅尔/焦散/各向异性拉丝/暗尘遮挡/景深虚化等微细节 | 简单几何拼凑、明显重复噪声纹路、线框化扁平感、粗糙边缘锯齿 |
| **3. 元素联动过渡连贯性** | 25 分 | 任意 A→B 切换在 `20% / 45% / 75%` 关键帧均展现连续的物理形变/流场迁徙/能量拆解重组 | 出现明显淡入淡出断层、旧元素突兀消失/新元素闪现、无物理逻辑的全局扩散遮罩 |
| **4. 与 XISURA 磨砂玻璃 UI 融合度** | 10 分 | 在主控台 `backdrop-filter: blur()` 卡片下文字对比度极佳、光效呼吸克制不抢眼 | 背景过于刺眼或高频闪烁导致文字难读 |
| **5. 性能与工程稳定性** | 10 分 | GLSL/WGSL 零编译/链接警告、核显流畅、空闲 30fps / 过渡 60fps / 隐藏 0% GPU、上下文丢失自动恢复 | 编译报错、持续掉帧、内存泄漏或明显增大常驻占用 |

> **关键原则**：**“每个选项在给用户挑选之前，必须先经过逐场景 + 多关键帧中段过渡的自检与打回迭代，任何一项未达 90 分都不得提交。”**

---

## 3. 现有 v2 原型（`f1bd614`）的客观复盘与失分诊断

### 3.1 可供 Codex 直接查看的资产与对比截图
- **9 套原图母版**：`rust/apps/xisura-app/public/ModeScenes/<sceneId>/plate-16x10.png`
- **第 2 / 3 轮自测截图目录**（位于当前会话 Artifact 目录）：
  - `C:\Users\Administrator\.gemini\antigravity\brain\faed3d94-75d8-4294-92a5-c91f67a6757b\scratch\v31-bg-studio-pass2\`（含 9 张 `side` 并排对比 + 4 张 `45%` 中段变形帧）
  - `C:\Users\Administrator\.gemini\antigravity\brain\faed3d94-75d8-4294-92a5-c91f67a6757b\scratch\v32-bg-studio-pass3\`（含 `05`/`06`/`07`/`08` 精修与 `09-full-glass-jade.png`）
- **现有 WebGL2 实现**：纯手写三层共用缓冲原型（180 块 6 三角扇面 + 96 条丝带 + 16,384 点粒子 + 全屏体积着色器 + `RGBA16F` 单级高斯 Bloom + ACES）。虽然 **GLSL 0 报错**且同类几何变形（碎晶↔断层↔蜂巢）已具雏形，但**整体美术完成度远未达到用户要求的 90+ 分标准**。

### 3.2 逐场景失分根因分析

| 索引 | 场景 ID / 中文名 | 原图核心美学基因 | 当前 v2 主要缺陷与失分点 |
| :---: | :--- | :--- | :--- |
| 0 | `office_orbital_focus`<br>星轨聚焦 | 深邃藏蓝黑底、略带内凹有机曲线的同心星尘椭圆环、左上亮蓝月牙焦散、极克制远星 | 椭圆曲线偏规则几何，缺少原图极细密星尘的景深散焦、层次呼吸与柔和辉光衰减 |
| 1 | `office_constellation_flow`<br>星图流线 | 右下核心星耀 + 丝绸般顺滑的引力贝塞尔曲线网 + 右上远景星河弧流 | 弧线偏生硬偏折，连线交汇缺少柔和空气透视与真实光学星芒晕染 |
| 2 | `game_volumetric_cloud`<br>炽焰星云 | 对角线炽热裂隙、厚重黑曜前景暗尘强遮挡、紫红冷雾边缘、电离细火丝 | 纯 2D FBM 噪声仍有明显程序化重复感与“平涂”感，缺乏真实 3D 体积光透射与锐利云絮细节 |
| 3 | `game_facet_arena`<br>琥珀晶面 | ~88% 深黑负空间、少数烟熏黑曜玻璃三角飞片、4–6 块焦熔琥珀刀锋高光与内部雾尘 | 简单 2D 感三角形偏“线框发光片”，缺少真实黑曜玻璃厚度、折射、景深虚化与柔和内部雾面散射 |
| 4 | `turbo_digital_fault_planes`<br>红光断层 | 左侧深黑一点透视消失眼、厚重半透明宝石红玻璃板向镜头疾驰、内部横向拉丝光斑与远雾 | 矩形片偏直白单薄，缺少玻璃厚度切面、多层叠透折射、横向拉丝光带与纵深空间压迫感 |
| 5 | `turbo_hex_pressure_cells`<br>猩红蜂巢 | 曲面穹顶透视畸变六边压甲、前景大片暗红黑曜倒角玻璃板、左上碎裂熔岩漩涡核心 | 当前平面蜂巢网格偏规整机械，缺少球面透视畸变、厚重倒角光学高光与核心碎裂结晶层次 |
| 6 | `custom_preset_1_graphite_strata`<br>石墨层岩 | **失分最重**：全幅无彩哑光拉丝石墨建筑折面、极致 AO 软阴影、柔和棚拍过渡与刀锋银边 | 简单硬多边形叠加明显出现拼接/遮挡感，**远未达到**原图的工业雕塑级 AO 阴影、细腻各向异性金属微纹理与光影渐变 |
| 7 | `custom_preset_2_liquid_jade`<br>液态翡翠 | 90% 黑曜暗翠低谷、大跨度光滑液态玻璃 S 形褶皱、双层镜面反射与极细薄荷白焦散脊 | 简单三角函数高度场显得过于均匀规则，缺少液态玻璃/水银的真实折射焦散、层次起伏与有机流体感 |
| 8 | `custom_preset_3_purple_filaments`<br>极光紫丝 | 宽幅 3D 镂空 S 形靛紫极光丝绸网、大面积通透暗部留白、脊线珍珠光斑与右上 4 芒紫星 | 丝网折叠的 3D 透视张力与空气感不足，曲线过渡略窄，光斑节奏不够灵动自然 |

### 3.3 跨类别过渡的结构性短板
- **同类切换**（如 `碎晶 ↔ 断层 ↔ 蜂巢`、`星轨 ↔ 星图`）已经能看到实体多边形/线条的真实形变；
- **跨模态切换**（如 `液态翡翠 ↔ 石墨层岩`、`炽焰星云 ↔ 红光断层`、`星轨聚焦 ↔ 液态翡翠`）中段仍偏依赖透明权重混合（淡出旧层 + 淡入新层），缺少**统一的物理中介过程**（例如：表面先沿着法线/光流场“微粒化/液化/折面解构”，再随涡流场重组并凝结为目标材质与光影）。

---

## 4. 9 大母题 × 6 种高阶风格方向蓝图（共 54 套草案）

> 说明：以下为初版结构化发散草案，**欢迎 Codex 大胆优化、推翻重塑或补充更惊艳的美术与算法方案**；核心要求是**同一母题下的 6 个选项必须有鲜明视觉差异，而不是调色板换皮**。

### 0. 办公 1 · 星轨聚焦（Blue / Calm / Precision）
- **A · 母版精刻（深邃星尘环）**：高密度景深散焦微粒 + 内凹有机椭圆轨道 + 柔和左上蓝光焦散
- **B · 光学透镜日冕**：黑洞引力透镜式弯折蓝光环，边缘附带轻微色散与极细星晕
- **C · 极简天文仪环**：克制建筑感双层精密陀螺星环 + 刻度微光弧 + 缓慢天体呼吸
- **D · 流体磁感线场**：基于旋度噪声（Curl Noise）演化的蓝白磁极力线汇聚椭圆焦点
- **E · 景深散景星盘**：前景大光斑柔和虚化（Bokeh）+ 中景锐利星轨细丝 + 极黑右侧留白
- **F · 遥测共振星轨**：轨道角速度与光斑脉冲随 CPU/负载平缓呼吸（无刺眼闪跳）

### 1. 办公 2 · 星图流线（Blue / Connected / Flow）
- **A · 母版精刻（引力星网）**：核心星耀 + 柔滑贝塞尔引力桥 + 右上远景星流丝绸带
- **B · 3D 球面星云网**：低视角缓慢旋转的 3D 星座节点球壳，附带真实景深与空气透视
- **C · 光纤神经网络**：极细玻璃光学导管束，携带柔和流动光包（Data Pulse）连接主次节点
- **D · 极简丝带星河**：隐藏硬连线，仅用多层极薄透明蓝色极光丝带勾勒流体星路
- **E · 拓扑等高线场**：柔和深蓝等高线场围绕主星耀起伏呼吸，呈现地形测绘级精致度
- **F · 双星潮汐轨道**：两颗冷白/冰蓝引力源之间的优雅潮汐丝流与微光尘埃桥

### 2. 游戏 1 · 炽焰星云（Amber-Orange / Volcanic / Atmospheric）
- **A · 母版精刻（裂隙暗尘星云）**：多层黑曜暗尘剪影 + 对角线炽热体积裂隙 + 紫红冷雾边缘
- **B · 3D 光线步进云海**：低分辨率蓝噪点抖动光线步进（Raymarched Cloud）+ Henyey-Greenstein 前向散射
- **C · 熔岩电离极光**：暗烟幕后穿透的高动态范围橙红电离光柱与细密余烬飘尘
- **D · 日珥磁暴喷流**：从暗黑核心弧形喷薄而出的炽焰太阳日珥丝缕与细腻星屑
- **E · 电影烟墨赤金**：水墨/烟雾流体模拟（Navier-Stokes 简化版）注入暗金与赤橙颜料
- **F · 超新星余晖壳**：克制暗调下的膨胀激波环云壳，中心深邃暗黑，边缘炽热燃烧

### 3. 游戏 2 · 琥珀晶面（Amber-Gold / Obsidian Glass / Sharp）
- **A · 母版精刻（黑曜碎晶）**：高占比暗部空间 + 烟熏玻璃厚切面三角 + 少数焦熔琥珀刀锋高光
- **B · 物理折射棱镜**：基于真实三角形切面法线 + 环境贴图（IBL/MatCap）的折射与边缘色散
- **C · 琥珀琥珀石切片**：内部悬浮金尘微粒的半透明厚琥珀晶块，带体积次表面微光
- **D · 悬空黑曜星环**：数十片刀锋晶体沿慢速 3D 轨道漂浮、自转并在特定角度闪现锐利金边
- **E · 碎裂玻璃冲击面**：Voronoi 物理碎裂纹路（参考 WindowFracture），仅从中心裂隙透出熔金背光
- **F · 极简折光金刃**：大幅精简为 5–8 片电影级大尺度黑曜切面，追求极致奢华与高负空间

### 4. 狂飙 1 · 红光断层（Crimson / Speed / Spatial Depth）
- **A · 母版精刻（一点透视红玻璃）**：深黑消失眼 + 多层半透明红玻璃板 + 内部横向拉丝光斑
- **B · 超光速数据廊道**：多层景深玻璃切片向镜头缓慢匀速推进，附带柔和径向空气雾
- **C · 激光干涉断层**：锐利克制的水平红色激光切面与暗黑空间交错呼吸
- **D · 碳纤赤光闸门**：重工业哑光黑金属切片夹层，仅在精密接缝处渗出高能量绯红背光
- **E · 液态红宝石切片**：带轻微流动折射波纹的半透明红宝石玻璃片，消除死板直边感
- **F · 脉冲能量阶梯**：沿纵深按优雅节律递进点亮的透视能量门廊（无刺眼高频闪烁）

### 5. 狂飙 2 · 猩红蜂巢（Crimson / Armored / High-Energy）
- **A · 母版精刻（曲面六边压甲）**：真实球面透视畸变 + 前景大片暗红倒角玻璃甲 + 左上碎裂熔岩核
- **B · 机械六棱活塞阵列**：带 3D 厚度侧壁与 AO 阴影的暗黑金属六棱柱群，呈柔和波浪起伏
- **C · 碎裂晶体甲壳**：Voronoi + 六边混合破裂护盾，裂隙深处流动真实炽红熔岩纹理
- **D · 光学蜂眼透镜**：每个六边形作为独立微曲面透镜，折射并微微扭曲底层熔岩流体
- **E · 碳黑哑光装甲**：极高质感无光黑六棱板，仅在左上高能核心邻近处泛起绯红边缘反射
- **F · 能量脉冲护盾波**：从核心向外缓慢扩散的极柔和单圈能量高光波纹（非刺眼闪烁）

### 6. 自定义 1 · 石墨层岩（Achromatic / Industrial / Architectural）
- **A · 母版精刻（拉丝金属折面）**：极致柔和 AO 阴影 + 细腻各向异性拉丝 + 刀锋银白折脊（强烈建议用 **3D 法线/AO 烘焙 + IBL/MatCap 或光线步进 SDF** 攻克！）
- **B · 参数化折纸建筑**：连贯无拼接穿插的三角网格拓扑曲面（真正共享顶点的 Folded Mesh），随时间极缓呼吸变换折角
- **C · 暗黑玄武岩阶梯**：分层叠合的哑光石材/板岩薄片，配顶部极柔和冷白棚拍掠射光
- **D · 液态钛银浮雕**：极低幅度、慢速起伏的深炭灰拉丝金属流体曲面，冷峻高端
- **E · 光栅建筑百叶**：精密排列的极细斜向哑光铝片阵列，仅靠微光掠角勾勒高级立体感
- **F · 极简旗舰雕塑**：2–4 个大尺度光滑倒角几何体与细腻微粒膜感，致敬顶级工业设计海报

### 7. 自定义 2 · 液态翡翠（Emerald / Liquid Glass / Organic）
- **A · 母版精刻（黑曜液态翠琉璃）**：深邃暗翠低谷 + 流畅大尺度玻璃褶皱 + 薄荷白锐利焦散高光
- **B · 实时 GPU 流体仿真**：简化版 Navier-Stokes 速度/染料场驱动真实有机卷曲与丝滑液态融合
- **C · 光学双层焦散水波**：模拟折射光束穿透起伏玻璃体后在深黑底面投射的真实翡翠焦散纹（Caustics）
- **D · 液态玉石丝带**：3D 扭曲光滑带状曲面配高光泽 Clearcoat + 翠绿次表面散射（SSS）
- **E · 极光玻璃褶皱幕**：大跨度慢速垂坠飘动的半透明翡翠玻璃帷幕
- **F · 微光翠雾暗流**：深黑底上流动的丝滑翠绿珠光颜料（Marbling），极度克制耐看

### 8. 自定义 3 · 极光紫丝（Violet / Silk / Ethereal）
- **A · 母版精刻（镂空极光丝网）**：宽幅 3D 折叠 S 形紫蓝细密点丝网 + 沿脊珍珠光斑 + 右上 4 芒紫星
- **B · 体积极光绸带**：半透明多层交叠的真实物理飘逸紫靛极光帷幕 + 柔和纵向辉光衰减
- **C · 光学干涉肥皂膜丝**：带轻微虹彩薄膜干涉（Thin-film Iridescence）的极细暗紫丝绸波面
- **D · 粒子星弦交响**：数万颗超细紫白微粒沿 3D 利萨如/样条曲线滑行，自带柔和尾迹
- **E · 极简流光双弧**：高度克制的两束紫罗兰发光丝线交错穿越暗空，最大化留白高级感
- **F · 晶簇紫雾星耀**：结合柔和深紫暗雾、细腻星屑与多处错落景深星芒

---

## 5. GitHub 开源学习库与技术借鉴清单

> 以下仓库均通过实时搜索核实，建议 Codex 进一步深挖其中具体源码实现、算法细节与许可协议（MIT / Apache-2.0 优先）。

### 5.1 实时流体与液态玻璃光学
- **[PavelDoGreat/WebGL-Fluid-Simulation](https://github.com/paveldogreat/WebGL-Fluid-Simulation)**  
  经典 GPU Navier-Stokes 实时流体模拟，含涡量约束（Vorticity Confinement）、平流、压力投影与 Bloom；适合升级 `液态翡翠`、`炽焰星云` 水墨版及**跨场景统一流场过渡引擎**。
- **[Locko2901/webgl-fluid-simulation](https://github.com/Locko2901/webgl-fluid-simulation)**  
  现代 Vite 工程化的 WebGL GPU 流体实现，支持大理石纹（Marbling）与定制色板，工程结构清晰易于移植。
- **[TiHxdvt/liquid-glass-webgl](https://github.com/TiHxdvt/liquid-glass-webgl)**  
  单文件零依赖 WebGL2 实现，基于 SDF + 斯涅尔定律（Snell's Law）+ Schlick 菲涅尔物理折射，非常适合 `液态翡翠` 与 `琥珀晶面`。
- **[ybouane/liquidglass](https://github.com/ybouane/liquidglass)** / **[aliajafari/Liquid-Glass-with-WebGL](https://github.com/aliajafari/Liquid-Glass-with-WebGL)**  
  WebGL2 透镜畸变、色散（Chromatic Dispersion）与磨砂光学实现参考。

### 5.2 GPU 粒子变形、星场与旋度噪声
- **[CK42BB/procedural-stars-threejs](https://github.com/CK42BB/procedural-stars-threejs)**  
  科学分级（O–M 光谱）程序化星场、多频闪烁、FBM 银河暗尘扣减与体积星云（含 WebGPU + WebGL2 双后端思路），直接对标 `星轨聚焦` 与 `星图流线`。
- **[juniorxsound/Particle-Curl-Noise](https://github.com/juniorxsound/Particle-Curl-Noise)**  
  FBO GPU 粒子 + 无散度 Curl Noise 旋度场示例，用于打造丝滑无生硬折角的流动粒子迁徙过渡。
- **[cabbibo/glsl-curl-noise](https://github.com/cabbibo/glsl-curl-noise)**  
  社区经典的轻量 GLSL 3D Curl Noise 函数库。
- **[Kevinparra535/creativedev.particles](https://github.com/Kevinparra535/creativedev.particles)**  
  结合 GPGPU 粒子与 Bloom / 运动模糊 / FXAA 的现代后处理管线参考。
- **Three.js 内置范式**：`GPUComputationRenderer`（Ping-Pong FBO）+ `MeshSurfaceSampler`（把不同 3D 网格统一采样为等量粒子/顶点表实现丝滑 Morph）。

### 5.3 体积星云、光线步进 SDF 与建筑级材质
- **[gokayfem/glsl-studies](https://github.com/gokayfem/glsl-studies)**  
  大量 GLSL ES 3.00 / WebGL2 程序化研究，含 `example-volumetric-clouds.glsl`（能量守恒散射 + 多倍频体积云）。
- **[omer-kose/Volumetric-Clouds-with-Ray-Marching](https://github.com/omer-kose/Volumetric-Clouds-with-Ray-Marching)** / **[leoawen/volumetric_cloud_atmosphere_scattering](https://github.com/leoawen/volumetric_cloud_atmosphere_scattering)**  
  WebGL / Three.js 体积云光线步进与大气散射参考。
- **[gokayfem/shader-skills](https://github.com/gokayfem/shader-skills)**  
  包含 PBR 光线步进 SDF 模板（`raymarch-sdf.glsl`）、平滑布尔融合与光照模型；**特别适合攻克 `石墨层岩` 极致柔和 AO 阴影与 `液态翡翠` 连续光滑曲面！**
- **[bdeeps/4d-hyper-slice-engine](https://github.com/bdeeps/4d-hyper-slice-engine)**  
  WebGL2 GLSL ES 3.00 实时高维 SDF 切片引擎思路，可启发 `红光断层` 与 `石墨层岩` 的丝滑空间切片过渡。

### 5.4 碎裂玻璃与黑曜 PBR 参考
- **[florian-noirbent/WindowFracture](https://github.com/florian-noirbent/WindowFracture)**  
  程序化玻璃碎裂、Voronoi 裂纹投影与切片挤压逻辑（可移植其 2D/3D 数学建模思路用于 `琥珀晶面` 与 `猩红蜂巢`）。
- **Coreroot Obsidian Shader 参考**：黑曜石深色基底 + 高阶彩虹薄膜干涉 / Schlick Fresnel 反射定义（检索 `coreroot Obsidian`）。

### 5.5 轻量渲染底座、着色器模块与影视级后处理
- **[oframe/ogl](https://github.com/oframe/ogl)**  
  极轻量 WebGL2 库（远小于 Three.js），几乎零抽象开销，适合保留极致包体积与内存。
- **[paper-design/shaders](https://github.com/paper-design/shaders)**  
  零依赖高性能背景着色器与 React 封装，适合学习其丝滑动画参数、色彩混合与低功耗控制。
- **[pmndrs/postprocessing](https://github.com/pmndrs/postprocessing)**  
  工业级自动合并通道后处理库，原生 `HalfFloatType` HDR 管线。
- **[google/three-live](https://github.com/google/three-live)** / **[ycw/three-dual-bloom](https://github.com/ycw/three-dual-bloom)** / **[ycw/three-kawase-blur](https://github.com/ycw/three-kawase-blur)** / **[charbelmalo/PrismaticShadersPack](https://github.com/charbelmalo/PrismaticShadersPack)**  
  **3-Level Dual-Kawase HDR Bloom + AgX / ACES 色调映射**。相比目前单一高斯模糊，多级 Dual-Kawase 金字塔辉光能同时兼顾**锐利星芒内核**与**超宽电影级暗部柔和光晕**，且 GPU 开销更低。
- **Lygia 着色器微库**（`lygia`）：模块化 GLSL 函数（噪声、色域空间 Oklab/Oklch、BRDF、SDF、AgX）。
- **推荐补充调研的公开 CC0 微资产类型（请 Codex 核实具体链接与体积）**：
  - **Blue Noise 蓝噪点纹理**（`64×64` 或 `128×128`，几 KB）：彻底消除体积光 Raymarching 条纹与暗部色阶断层！
  - **极轻量 Studio MatCap / PMREM 环境贴图**（`256×256` HDR/EXR 或 `.webp`）：给 `石墨层岩`、`琥珀晶面`、`猩红蜂巢` 提供真摄影棚级金属与玻璃高光反射！
  - **Seamless Anisotropic Brushed Metal / Frosted Glass Micro-normal 贴图**：彻底消除纯数学哈希噪点的“廉价程序感”。

---

## 6. 核心架构预期与待 Codex 攻关的关键难题

1. **渲染底座选型权衡（包体积 / 内存 vs 95 分画质）**
   - 方案 A：**纯手写原生 WebGL2**（现行）：包体积最小（< 50 KB），但实现 PBR、IBL、AO、连贯网格拓扑与 Dual-Kawase 开发难度极高；
   - 方案 B：**`OGL`（~8 KB）+ 自研 Shader + Dual-Kawase + Lygia + 微纹理**：体积极小、掌控力强，适合高级 2D/2.5D/Raymarch；
   - 方案 C：**Tree-shaken `Three.js`（+ `GPUComputationRenderer` + `PMREMGenerator` + `pmndrs/postprocessing`）**：体积增 ~180–250 KB gzip，但能直接上真 3D 网格拓扑、真 PBR `MeshPhysicalMaterial`（`transmission`/`clearcoat`/`iridescence`）、真实 AO 与 IBL；
   - **请 Codex 给出明确推荐及 WebView2 核显/独显内存与首屏耗时对比**。

2. **“纯代码” vs “代码着色器 + 极轻量可程序化/CC0 微资产”混合方案**
   - 尤其针对 `石墨层岩`（AO 软影 + 拉丝）、`琥珀晶面`（黑曜折射 + 内雾尘）、`液态翡翠`（玻璃焦散）、`炽焰星云`（多层体积光尘）：纯数学代码是否真能突破 90 分天花板？还是引入 **< 300 KB 的总计共享微纹理/HDR MatCap/Blue Noise/低面数拓扑网格** 性价比与审美碾压十倍？

3. **9×6 = 54 套风格的跨模态无缝物理过渡机制**
   - 当用户从任意一种材质风格切到另一种完全不同的材质风格（如 `液态翡翠 C` → `石墨层岩 B`）时，如何用**统一过渡中介场**（如：Oklab/Oklch 色彩插值 + 屏幕空间光流扭曲 + 几何/纹理能量化粒子拆解与重构 + 双缓冲时序错峰编排）确保 **100% 物理连贯、零淡入淡出割裂感**？
   - 在代码架构上如何让 54 套风格保持 **高复用、低显存（按需懒加载/编译，避免启动时一次编译 54 个 Shader 卡死 WebView2）**？

4. **Tauri v2 WebView2 性能、功耗与降级目标**
   - 静止呼吸态 `30 fps`（核显占用极低）、切换过渡期 `60 fps`、窗口隐藏/最小化 `0% GPU`，并保留“切换后冻结为静态 HDR 帧（0% GPU）”选项。
   - **色彩空间统一**：务必在设计初期就锁死 Linear HDR → Dual-Kawase Bloom → **AgX / ACES** → 单次 sRGB + 蓝噪点抖动（避免类似 v2 Pass 1 的双层 Gamma 提亮发灰问题）。

5. **硬件遥测微联动（可选加分项）**
   - 在不影响安静高级感前提下，预留极克制的统一参数接口（`uLoadFactor`、`uTempNorm`、`uPointer`），让特定“F 档”风格可微微呼吸呼应系统状态。

---

## 7. 希望 Codex 协助产出的具体交付物清单

请 Codex 在阅读本任务书（并结合检查 `public/ModeScenes/*/plate-16x10.png` 及现有 `v31`/`v32` 对比截图）后，协助输出以下内容：

1. **最终架构拍板方案**：原生 WebGL2 vs `OGL` vs `Three.js`（以及是否预留 WebGPU 渐进增强路线），附具体包体积/内存/编译耗时预算。
2. **可直接落地的开源代码模块与 CC0 素材清单**：含仓库 URL、License、具体文件/算法名、体积以及对应到哪几个 XISURA 场景。
3. **9 大母题 × 6 风格（54 套）定稿设计规范**：确保每组 6 款风格真正拉满审美差异度，并给出最难 5 个场景（`石墨层岩`、`琥珀晶面`、`液态翡翠`、`猩红蜂巢`、`炽焰星云`）的核心着色器算法、光照模型与资产配方。
4. **跨场景统一物理过渡状态机与 Shader 管线**：精确定义 `0% → 25% → 50% → 75% → 100%` 每一阶段不同层（背景体积/流体、3D 网格/SDF、丝带、微粒子、后处理）的协同编排与时序曲线，确保零淡入淡出。
5. **分阶段落地与自动化 90 分验收流程**：
   - 建议采用 **“先打穿 1 组 95 分旗舰样板（如石墨层岩 + 液态翡翠 + 琥珀晶面 3 套样板与互转）验证架构上限 → 审核通过后再批量扩展至完整 9×6 = 54 套工坊”**，避免再次出现铺量很大但整体不到 90 分的返工浪费；
   - 包含无头 Edge SwiftShader 截图矩阵（静态 16:10 并排对比 + `20%/45%/75%` 三帧中段过渡 + 磨砂玻璃叠加可读性）以及客观量化门禁（暗部直方图黑场占比、帧耗时、Shader 零警告、护栏零命中）。

---

## 8. 附：本任务书核对清单
- 未修改任何现有源码、Shader、构建配置或生产静态背景；
- 现有 `BG Studio v2`（`f1bd614`）及主程序 Release（`d69fe18`）保持原状；
- 等待 Codex 协助产出架构方案、素材与构建配方后，再经用户拍板进入下一轮旗舰样板开发。
