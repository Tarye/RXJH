# RXJH 资源规范手册

版本：2026-11-27 第 1 版 ｜ 环境：Unity 2022.3.62f3 ｜ 渲染管线：内置（Built-in）

---

## 0. 先记住三句话

1. 改名、移动只在 Unity 里做（或连 .meta 一起改），否则引用会断。
2. 第三方商店包原样放着，不改名、不和自己的资源混放。
3. 名字 = 类型前缀 + 数字 ID + 用途后缀，可用字符只有 A-Z a-z 0-9 _ -。

---

## 1. 先搞懂五个概念

### 1.1 .meta 与 GUID

每个资源旁边都有一个同名 .meta 文件，里面有一行 `guid: 32位十六进制`。
场景、预制体、材质之间的引用，记的都是这个 guid，不是文件路径。

- 在 Unity 的 Project 窗口里改名 → Unity 自动同步改 .meta → 引用不断。
- 在资源管理器里只改文件名、没改对应的 .meta → 引用全部失效：材质变粉、贴图空白、预制体丢模型。

所以一旦要在 Unity 外面改名字，必须让 `xxx.fbx` 和 `xxx.fbx.meta` 成对改。这也正是本仓库提供一个编辑器工具的原因。

### 1.2 FBX 只是一个容器

一个 .fbx 里可能同时装着：网格、骨骼、蒙皮、动画、材质槽位。
Unity 导入时会把它拆成两样东西：模型（GameObject 层级）和动画片段（AnimationClip）。
所以做人物特效时你不需要给每个动作单独做预制体，只要在 FBX 的 Import Settings → Animation 面板里管理片段。

### 1.3 动画分文件：`模型名@动作名`

把动作拆成独立 FBX 时，Unity 靠文件名里 `@` 前面的部分来认领关系：

```
299010.fbx        ← 模型
299010@Run.fbx    ← 这个动作会出现在 299010 的 Animation 列表里
```

如果写成 `@Run.fbx`（@ 前面是空的），Unity 不知道它属于谁，模型的动画列表里就不会出现它。
你现在 Pet、Wing、Misc 三个目录里就有这种文件。

### 1.4 贴图格式

TGA、PNG、BMP、TIFF 都能导入 Unity，但：

- 源文件格式只影响仓库体积和导入时间，运行时用的都是压缩后的平台格式。
- 带透明通道的特效用 PNG（同等画质下比 TGA 小一半左右）；BMP、TIFF 一律不要用。
- 尺寸取 2 的幂：256 / 512 / 1024。

### 1.5 材质 .mat 与粉红问题

一个 .mat = 一个 shader + 若干贴图 + 一组参数值。
材质变粉 = shader 找不到。最常见的原因是：把 URP/HDRP 版本的包，放进了 Built-in 项目。
你现在的项目就是 Built-in，所以导入 Hovl Studio、Epic Toon FX 这类多管线包时，只能取它们的 Built-in 版本。

---

## 2. 目录规范

### 2.1 目标结构

```
Assets/
├─ RXJH/                    ← 自己的东西
│  ├─ Art/                  ← 原始资源（模型、贴图），按类型分
│  │  ├─ Character/         ← NPC / Monster / Pet / Mount / Wing
│  │  ├─ Weapon/
│  │  └─ Prop/
│  ├─ FX/                   ← 自己做的特效 prefab
│  │  ├─ Weapon/  Skill/  Buff/  Common/
│  ├─ Material/             ← 自己复制的材质
│  ├─ Texture/              ← 共用贴图
│  ├─ Prefab/
│  └─ Scene/
├─ ThirdParty/              ← 商店包原样放，永不改名
│  ├─ 50PlusWeaponFX/  EpicToonFX/  FXKandol/  HovlStudio/
└─ Editor/                  ← 编辑器工具（已放 RXJHAssetTools.cs）
```

### 2.2 现状 → 目标对照

| 现在 | 应该去 |
|---|---|
| 50+ Weapon Effects FX | Assets/ThirdParty/50PlusWeaponFX |
| Epic Toon FX | Assets/ThirdParty/EpicToonFX |
| FX_Kandol_Pack | Assets/ThirdParty/FXKandol |
| Hovl Studio | Assets/ThirdParty/HovlStudio |
| Models/ReXueJianHu | Assets/RXJH/Art/Character |
| 74 Weapon | Assets/RXJH/Art/Weapon |
| RXJH_TEST | Assets/RXJH/FX/Test |
| Scenes | Assets/RXJH/Scene |

迁移规则：

- 一定在 Unity 的 Project 窗口里拖，不要在资源管理器里剪切粘贴。
- 一次只拖一个顶层文件夹，等右下角进度条走完再拖下一个。
- 全部拖完 Ctrl+S 保存场景，再打开 SampleScene 确认没有丢引用。

### 2.3 为什么商店包不许改名

包作者更新时会按原路径覆盖。你改过名，下次更新就变成「旧的还在 + 新的又进来一份」，材质重复、包体翻倍。
要用包里的某个特效，做法是：复制一份出来，放到自己的 `RXJH/FX/` 下，改那一份的名字。

### 2.4 Resources 目录的坑

`74 Weapon/Resources/...` 里有一个 Resources 目录。Unity 会把 Resources 下的所有资源**无条件打进包体**，不管有没有被引用。
这个目录现在装着一个客户端资源树（约 8 MB），会白占包体。
只有在需要 `Resources.Load("名字")` 时才用 Resources 目录，其余一律移到普通目录。

---

## 3. 命名规范

### 3.1 字符白名单

`A-Z` `a-z` `0-9` `_` `-`，就这五种。

不要使用：空格、中文、括号（）、`#`、`%`、`&`、`'`、`"`、`=`、`+`、`,`。
空格的后果最隐蔽：代码里要拼字符串、命令行工具会截断、放进 URL 会变成 %20、某些打包流程直接报错。

### 3.2 前缀表

| 前缀 | 用途 | 例子 |
|---|---|---|
| FX_ | 特效预制体（可实例化播放） | FX_WPN_1140013_Hit |
| FXM_ | 特效专用网格 | FXM_Skill01_arch_A |
| MAT_ | 材质 | MAT_NPC_299010 |
| TEX_ | 贴图 | TEX_299010_D |
| MDL_ | 通用模型（不属于角色或武器） | MDL_HMK05059 |
| WPN_ | 武器 | WPN_11201 |
| NPC_ | NPC | NPC_299010 |
| MON_ | 怪物 | MON_CDC00010 |
| PET_ | 宠物 | PET_CBF00010 |
| MNT_ | 坐骑 | MNT_790001 |
| WNG_ | 翅膀 | WNG_666001 |

### 3.3 数字 ID 必须保留

`299010`、`1140013`、`666001` 这些 6~7 位数字是客户端配置表和资源的主键。
改名只加前缀，不要换 ID：

```
299010.FBX   →  NPC_299010.FBX      ✔ 还能对上表
299010.FBX   →  NPC_001.FBX         ✘ 对不上了
```

### 3.4 动作名统一小写

固定这一套词表，脚本里写死也不会崩：

```
idle  walk  run  attack  skill  hit  dead  cast
```

现状问题：`CDC00010@attack`（小写）、`CDC00010@run`、`CDC00010@stand`，同一个目录里却是 `@BeAttack`、`@Dead`、`@Skill`（大写）。
片段名一会儿 attack 一会儿 BeAttack，按名字找动画必然出错。

### 3.5 贴图后缀

| 后缀 | 含义 |
|---|---|
| _D | 漫反射 / 颜色 |
| _N | 法线 |
| _E | 自发光 |
| _M | 遮罩 |
| _A | 透明通道 |

变体序号保留：`299010_1_D.tga`，其中 `_1` 是变体号，别删。

### 3.6 变体与用途后缀

- `_A` `_B` `_C`：颜色或等级变体，例如 `FX_WPN_1140013_Hit_A`
- `_01` `_02`：同组序号
- `_UI`：图标、界面用
- `_LOD0` `_LOD1` `_LOD2`：层级

### 3.7 特效层级命名

```
FX_WPN_1140013_Hit
├─ _Root            定位点（位置 0，不进相机）
│  ├─ _Sparks        粒子
│  ├─ _Trail         拖尾
│  ├─ _Light         实时灯（最多 1 个）
│  └─ _Audio         音效
└─ _End             结束点（弹道类用）
```

下划线开头 = 约定节点，程序按名字找，一眼能和普通物体区分开。

---

## 4. 文件格式与导入设置

### 4.1 特效贴图

- 只留 PNG，尺寸取 2 的幂，单图不超过 1024，图集不超过 2048。
- Import 设置：Texture Type = Default，sRGB ✔，Alpha Is Transparency ✔，Mip Maps ✘，Wrap Mode = Clamp，Compression = High Quality，Max Size = 1024。
- 法线图：Texture Type = Normal map，sRGB 关闭。
- 这些可以一键套用：菜单 RXJH/资源工具/3 贴图导入规范。

### 4.2 模型

- 一个模型一个 FBX，动作拆分用 `@`。
- 导出时勾 Bake Animation，Scale 1.0，不要带灯光和相机。
- 面数参考：角色 1500~3000 面，武器 300~800 面。

### 4.3 音频

WAV 16bit / 44.1kHz；短音效不压缩；长背景乐用 OGG。

### 4.4 不要放进 Assets 的东西

psd、max、blend 源文件、参考截图、临时文件。
`74 Weapon/Materials/rr/` 里现在就有微信截图 `img_v3_....png` 和一个 `New Material.mat`，属于误放。

---

## 5. 特效预制体标准

- 粒子 Loop 关闭；Stop Action = Destroy（或 Callback 回对象池）。
- 不要缩放根节点；要大小就调内部粒子的 Scale。
- 粒子预算：单个技能不超过 300 个粒子，同屏不超过 3 个技能同时播。
- 跟随武器的特效：在武器骨骼上挂一个空物体 `_Socket`，特效挂到它下面，不要靠预制体自身的偏移去凑。

---

## 6. 常见错误对照表

| 现象 | 原因 | 处理 |
|---|---|---|
| 材质粉红 | shader 丢失，多半是 URP/HDRP 包进了 Built-in 项目 | 换 Built-in 版本材质；用菜单 4 检查 |
| 贴图变白 / 变空 | 改文件名没带 .meta | 从 git 恢复，之后用 Unity 改名 |
| 预制体丢了模型或材质 | 同上 | 同上 |
| 模型动画列表里没有 @ 文件 | @ 前面缺模型名 | 补前缀 |
| 打包后包体异常大 | Resources 目录、TGA 大图 | 移出 Resources，贴图转 PNG |
| 特效播完不消失 | Stop Action 没设 | 设为 Destroy |
| 特效比预期大很多倍 | 缩放加在了根节点、或 FBX 导入 Scale 不是 1 | 检查 Import Scale 与根节点 |

---

## 7. 做一个新特效的 6 步

1. 商店包放进 `ThirdParty/`，不改名。
2. 在包里找到要用的预制体，Ctrl+D 复制一份到 `RXJH/FX/Weapon/`（或 Skill、Buff、Common）。
3. 改名成 `FX_类型_ID_用途`，例如 `FX_WPN_1140013_Hit`。
4. 材质复制到 `RXJH/Material/`，改名 `MAT_...`；贴图转 PNG 放 `RXJH/Texture/`，按 `_D/_N/_E` 命名。
5. 调参数：Loop 关、Stop Action、挂点、粒子数量、大小。
6. 保存预制体 → 拖进场景试播 → 确认没有粉红、没有丢引用。