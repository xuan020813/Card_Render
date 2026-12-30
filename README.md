# 星穹铁道风格 · 光锥卡片渲染 Demo

一个模仿《崩坏：星穹铁道》光锥（武器）卡片渲染风格的 Unity 演示工程，卡面使用 `Assets/Image` 下的真实素材（12 张卡 × 10 个色变体），并叠加金属镶边、视差纹饰与固定点位的模拟反光。

- **引擎版本**：Unity 6000.6.7f1（Unity 6）
- **渲染管线**：URP（Universal Render Pipeline 17.6.0）
- **工程位置**：`D:\CCSwitch\HSRCardDemo`

## 如何打开

1. 打开 **Unity Hub** → `Add` → 选择 `D:\CCSwitch\HSRCardDemo` 文件夹。
2. 使用 **Unity 6000.6.7f1** 打开（首次打开会自动导入，耐心等待）。
3. 打开场景 `Assets/Scenes/Demo.unity`，点击 **Play**。

> 若 Unity 提示进入 Safe Mode（脚本编译错误），请先等待 URP 包解析完成后再重新打开。

## 展示台

场景包含固定的 DisplayStage 和悬浮旋转的 CardRoot。Card Orbit 的 Showcase 分组里，Auto Rotate 开关控制自动展示，Degrees Per Second 默认 18°/秒，负值反向。Resume Delay 控制松手后继续旋转的延时。Float Height 和 Float Speed 控制悬浮幅度与速度。手动转角限制相对当前展示方向生效。
展示台材质可调金属色、光环颜色、强度和星空底色。示例相机位于 (0, -0.355, -3.4)，朝向 +Z，视场角 50°。

## 操作说明

| 操作 | 效果 |
| --- | --- |
| 鼠标左键拖拽 | 检查当前角度，松手 2.5 秒后自动续转 |
| 空格 | 暂停或继续旋转 |
| 鼠标滚轮 | 拉近 / 拉远 |
| `R` | 复位至正面并恢复自动展示 |
| `←` / `→`（或 `A` / `D`） | 切换卡牌（12 张） |
| `↑` / `↓`（或 `W` / `S`） | 切换色变体（每张 10 个） |
| `1` ~ `0` | 直接跳到对应变体 |

## 实现要点

- **卡面着色器** `Assets/Shaders/HSRCard.shader`
  - 无需场景 Light。材质 Virtual Light 使用世界坐标，默认位于左上前方 (-1.35, 1.65, -2.3)。Glass Reflection 调整反射强度。
  - 在 CardRoot 的 Card Orbit 里调整 Max Yaw / Max Pitch（左右 ±60°、上下 ±18°）、Idle Sway Amplitude / Idle Pitch Amplitude（待机 ±2°、±1°）和 Rotate Speed。角度限制包括初始偏角。
  - 展开 CardFace 的 HSR/Card 材质。Inner Yaw Ratio 为内层水平转角比例，0 为朝向相机，0.5 为外框 60° 时内层 30°，1 为同步。Inset Depth 控制内嵌深度，Inset Shadow 控制内缘阴影。Art Fit At Tilt 在大角度缩小插画以减轻裁切，设为 0 保持原尺寸。
  - Diagonal Reflection 下的 Angle From Vertical、Width、Strength、Travel、Offset 依次调整反光条相对竖直方向的角度、宽度、强度、跟随幅度和初始位置。反光条随视角变化，静止时停留。运行时材质为实例，需在退出播放后将选定值填回场景材质并保存。
  - 正面无文字和星级，背面使用程序化星芒图案。光泽与虹彩由视角和固定光位驱动。
- **程序化网格**：宽 1.2、高 1.8、厚 0.032 的圆角薄片，侧壁独立法线。
- **后处理**：URP Volume（Bloom 辉光 + Vignette 暗角）
- **交互脚本**
  - `Assets/Scripts/CardOrbit.cs` —— 旋转/缩放/复位
  - `Assets/Scripts/CardImageController.cs` —— 卡牌/变体切换，边框颜色随变体联动
- **场景构建脚本** `Assets/Scripts/Editor/DemoBuilder.cs`
  - 一键创建 URP 资产、Volume、场景与全部引用
  - 菜单：`HSR > Build Demo Scene`，或命令行执行 `HSR.EditorTools.DemoBuilder.BuildAll`

## 目录结构

```
HSRCardDemo/
├─ Assets/
│  ├─ Image/                     # 真实卡牌素材（12 张卡 × 10 变体 + 图鉴）
│  ├─ Scenes/Demo.unity          # 演示场景
│  ├─ Shaders/HSRCard.shader     # 卡面着色器
│  ├─ Scripts/                   # 运行时脚本
│  │  └─ Editor/                 # 场景构建 / 截图脚本
│  └─ Settings/                  # URP 管线资产、Volume Profile
├─ Packages/manifest.json        # 依赖：URP 17.6.0 + UGUI 2.6.0
└─ ProjectSettings/
```

## 重新生成场景（命令行）

```powershell
$unity = "C:\Program Files\Unity\Hub\Editor\6000.6.7f1\Editor\Unity.exe"
& $unity -batchmode -nographics -projectPath "D:\CCSwitch\HSRCardDemo" `
  -executeMethod HSR.EditorTools.DemoBuilder.BuildAll -quit -logFile "D:\CCSwitch\build.log"
```

> 说明：`DemoBuilder.BuildAll` 会自动创建 URP 资产、Volume 后处理、程序化卡面与完整场景，并加载 `Assets/Image` 下全部 120 张卡牌图片；`ScreenshotCapture.Capture` 可离线渲染预览图。



