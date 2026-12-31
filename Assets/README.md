# 梧湾高中素材库

在项目根目录执行 `node assets/verify-assets.mjs assets`，需要 Node.js 18 以上，无需安装依赖。Windows 上本目录是 Unity 工程的 `Assets`，区分大小写的文件系统请使用 `node Assets/verify-assets.mjs Assets`。

## 九月版的可编辑副本

首批 13 个素材 ID 各对应一个冻结原件和一个规范副本。加上一个运行时课桌网格，首批共 27 份媒体文件。另有 4 张原生 2K 贴图和一张原创背景，合计 18 个 ID、32 份媒体。新增 5 个 ID 使用原位路径，无需重复副本。每个 ID 的 `file`、`size` 和 `sha256` 保留原始记录，`canonical` 记录规范副本的实际文件、字节数和 SHA-256。哈希相同的 12 份副本列入原记录的 `aliases`。课桌副本重新保存了纹理引用，单独核对其几何与依赖。

| 用途 | 编辑位置 | 注意事项 |
| --- | --- | --- |
| 界面 | `fonts/noto_sans_sc/`、`icons/hud/` | 正文用常规体，标题用粗体。日历与时钟各使用自己的 SVG。 |
| 场地材质 | `textures/campus/` | 保留 1K 原件，实机使用 2048 版。法线方向为 OpenGL。 |
| 模型预览 | `hdri/studio/studio_blue_1k.hdr` | 仅用于模型照明，室外天空由着色器控制。 |
| 课桌 | `models/classroom/school_desk.blend` | 4 张贴图位于同级 `textures/`。按米制、Z 轴朝上保留原始姿态。 |
| 课桌网格 | `models/classroom/school_desk_mesh.json` | 作为 `school_desk.derived` 核验。保留位置、法线、UV 和三角形索引，导出时改用 Y 轴朝上并翻转绕序。 |

素材登记覆盖整个库。运行时使用哪些素材取决于当前渲染端和场景。媒体许可仅适用于相应素材，软件代码另计。

## 在独立副本中复核


~~~powershell
node Assets/verify-assets.mjs Assets
~~~

- 需要重新导出网格时，在单独的制作副本中备份并移出已有网格，再运行 `blender --background --factory-startup --disable-autoexec Assets/models/classroom/school_desk.blend --python-exit-code 2 --python ArtAudit/ExportDesk.py`。脚本会拒绝覆盖不同内容。修改了模型或网格时需单独核准新哈希。

## 目录用途

| 目录 | 内容 |
| --- | --- |
| hdri | 用于照明测试的影棚环境 |
| textures | 独立平铺材质，底色用 sRGB，法线与粗糙度按非颜色数据读取 |
| models | Blender 可编辑模型，保留模型内部相对纹理引用 |
| fonts | 简体中文字体，许可原文见 specs/NotoSansSC-OFL.txt |
| icons | SVG，许可原文见 specs/Lucide-LICENSE.txt |
| audio | 预留音效，未收录音乐 |
| reference | 仅放许可明确且已登记的参考资料 |
| specs | 媒体登记、工程文件登记、许可和待办 |

## 已登记素材

| id | 类型 | 来源 | 许可 |
| --- | --- | --- | --- |
| `studio_blue` | hdri | [polyhaven.com](https://polyhaven.com/a/blue_photo_studio) | CC0 |
| `concrete_049_albedo` | texture | [ambientcg.com](https://ambientcg.com/a/Concrete049) | CC0 |
| `concrete_049_normal_gl` | texture | [ambientcg.com](https://ambientcg.com/a/Concrete049) | CC0 |
| `concrete_049_roughness` | texture | [ambientcg.com](https://ambientcg.com/a/Concrete049) | CC0 |
| `school_desk` | model | [polyhaven.com](https://polyhaven.com/a/SchoolDesk_01) | CC0 |
| `school_desk_albedo` | texture | [polyhaven.com](https://polyhaven.com/a/SchoolDesk_01) | CC0 |
| `school_desk_metallic` | texture | [polyhaven.com](https://polyhaven.com/a/SchoolDesk_01) | CC0 |
| `school_desk_normal_gl` | texture | [polyhaven.com](https://polyhaven.com/a/SchoolDesk_01) | CC0 |
| `school_desk_roughness` | texture | [polyhaven.com](https://polyhaven.com/a/SchoolDesk_01) | CC0 |
| `noto_sc_regular` | font | [fonts.google.com](https://fonts.google.com/noto/specimen/Noto+Sans+SC) | OFL |
| `noto_sc_bold` | font | [fonts.google.com](https://fonts.google.com/noto/specimen/Noto+Sans+SC) | OFL |
| `lucide_calendar` | icon | [lucide.dev](https://lucide.dev/icons/calendar) | MIT |
| `lucide_clock` | icon | [lucide.dev](https://lucide.dev/icons/clock) | MIT |
| `school_desk_albedo_2k` | texture | https://polyhaven.com/a/SchoolDesk_01 | CC0 |
| `concrete_049_albedo_2k` | texture | https://ambientcg.com/a/Concrete049 | CC0 |
| `concrete_049_normal_gl_2k` | texture | https://ambientcg.com/a/Concrete049 | CC0 |
| `concrete_049_roughness_2k` | texture | https://ambientcg.com/a/Concrete049 | CC0 |
| `september_sky` | illustration | ArtAudit/media/SeptemberSky.py | Project-original |

Poly Haven 和 ambientCG 的素材按 CC0 收录。Lucide 的日历和时钟列在包中 Feather 衍生图标的 MIT 名单内。保留完整的 ISC 与 MIT 声明。字体为 Noto Sans SC 常规体与粗体，随附 OFL 1.1 声明。工程脚本、着色器和工具的逐项登记见 `specs/project-files.json`，这份清单不改变其版权。

## 新增流程

1. 先读 `specs/specs.json`，按类型、大小、用途查重。只从明确声明 CC0、OFL、MIT 或 CC-BY 的来源取材。
2. 用 `curl -sI -L` 确认最终响应为 200，再下载原始文件。检查文件类型、尺寸、依赖、编码和非空，排除 HTML。保留授权与署名要求。
3. 将文件放入对应子目录。新素材用小写下划线命名，英文名称体现用途，贴图上限 2K。原始文件及模型相对依赖不得单独更名。
4. 在 `specs/specs.json` 写入唯一 id、项目相对路径 file、type、来源页 source、license、字节数 size、usage、forbidden 和小写 sha256。CC-BY 必须附 attribution。不得把素材放进工程文件登记表规避许可审查。
5. 补充本表和授权原文。新增工程文件须逐一登记，不能用目录通配方式排除。校验失败时按 FAIL 修正，交付附使用的 id。
