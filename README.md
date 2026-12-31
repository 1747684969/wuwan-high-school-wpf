# 梧湾高中 · Wuwan High School

**WPF + Direct3D 11 · 0.5.1 · 历史归档 / Archived**

这是一个第一人称中国高中生活模拟游戏。选择走读或住校，在虚构的梧湾高中度过开学第一个月，参加课堂活动、结交同学、完成诊断考并查看九月月报。本版本已停止维护。

Experience the first month at a fictional Chinese high school. Commute or live on campus, meet classmates, take a diagnostic exam and see how September went. This repository preserves version 0.5.1 and is no longer maintained.

![教室 / Classroom](Docs/classroom.png)

| 清晨 / Morning | 夜晚 / Night |
| --- | --- |
| ![清晨](Docs/morning.png) | ![夜景](Docs/night.png) |

## 构建与验证 / Build and verify

Windows x64 · .NET Framework 4.8 · PowerShell 7.2+ · Node.js 18+

~~~powershell
node Assets/verify-assets.mjs Assets
pwsh -NoProfile -File ./Build.ps1 -Test -CheckUnitySyntax
~~~

运行 Build/高中模拟器.exe 时请保留同级的 Assets 目录。图形后端为 D3D11，原版会检查 RTX 3050 Laptop 独显。默认构建测试无需运行渲染器。存档位于 Build/Saves。

The commands compile the Windows client and run gameplay regression tests. Keep Build/Assets beside the executable. The original renderer targets an RTX 3050 Laptop GPU and may reject other adapters. Save files stay in Build/Saves.

Windows/ 包含桌面界面和渲染器。为保留原始资源校验，共享的 Assets/ 还包含 Unity 源文件和元数据。构建桌面版无需安装 Unity。

The desktop renderer lives in Windows/. The shared asset tree preserves Unity metadata for validation. Unity is optional for this build.

## 操作 / Controls

| 按键 / Key | 操作 / Action |
| --- | --- |
| WASD · 鼠标 / Mouse | 移动并环顾 / Walk and look |
| Shift · Space | 跑步、跳跃 / Run and jump |
| E · F | 互动、快进 / Interact and advance time |
| Tab · M | 查看地图 / Map |
| T · C · J | 日程、同学录、日记 / Schedule, classmates and journal |
| F5 · F9 | 保存、读档 / Save and load |
| Esc | 暂停 / Pause |

## 许可 / Licensing

原创代码采用 [MIT](LICENSE) 许可。素材、字体和第三方组件见 [许可说明](ThirdPartyNotices.txt) 与 [素材登记表](Assets/specs/specs.json)。

Project code uses the [MIT license](LICENSE). See [third-party notices](ThirdPartyNotices.txt) and the [asset registry](Assets/specs/specs.json) for content and dependency terms.
