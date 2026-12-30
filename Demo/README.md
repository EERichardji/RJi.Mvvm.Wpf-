# RJi.Mvvm.Wpf Demo

Demo 是一个中英双语的设备工作台，使用模拟读数。窗口左侧按场景切换，当前操作的结果显示在对应页面。底部日志可拖动调整高度、双击复位、复制或清空。

The bilingual Demo is an equipment workspace with simulated readings. Use the sidebar to switch scenarios and read each outcome on its page. The bottom log supports resizing, double-click reset, copying, and clearing.

「清空日志」清除底部记录。演示内容在各自页面清理。区域成员页先选中宿主，再点「清空所选区域」，同页其他区域的视图会保留。主题宿主页的每张卡片也有自己的「清空区域」按钮。

**Clear log** clears the bottom log. Use each page's own controls to reset the demo content. In the zone members page, pick a host and select **Clear selected zone**. Views in the other zones stay open. Each themed host panel has its own **Clear zone** button.

## 运行 / Run

在 Windows 上运行，路径相对于仓库根目录。Demo 引用公开 NuGet 包 `RJi.Mvvm.Wpf 4.0.0`，无需本地框架源码。Run on Windows from the repository root. The Demo references the public NuGet package `RJi.Mvvm.Wpf 4.0.0`; no local framework source is required.

```powershell
$demo = 'Demo/RJi.Mvvm.Wpf.Demo.csproj'
dotnet run --project $demo -f net8.0-windows
# .NET Framework 4.8
dotnet run --project $demo -f net48
```

## 场景与源码 / Scenarios and source

| 页面 | 可观察的结果 / What to observe | 源码 / Source |
| --- | --- | --- |
| 设备总览 / Equipment dashboard | 十张设备卡共用 ItemsControl 区域。点卡片更新 ContentControl 详情并打开设备标签页。在左侧写备注，切换设备后再返回，对比勾选和取消「切走后保留此视图」的结果。右侧工作区的备注独立保留。「清空工作台」会清空详情、标签和设备卡。勾选「暂不切换设备」时可观察切换或清空被否决。 / Ten cards share the ItemsControl zone. Select a card to update the ContentControl and open a device tab. Enter a note on the left, switch devices and return with **Retain this view when leaving** enabled and disabled. The workspace on the right keeps its own notes. **Reset dashboard** clears the details, tabs, and cards. Enable **Keep this device open** to see switching or resetting vetoed. | [Features/ViewZones](Features/ViewZones) |
| 注册与参数校验 / Registration and input validation | 用手动注册的键打开设备参数视图，再试自动生成的默认键、指定键和别名。设备编号填 3 时，目标收到按顺序合并的 1、2、3。输入 99 或尝试未注册的键，观察页面提示和原视图保留。 / Open the manually registered view and try a generated default key, explicit key, and alias. Device number 3 produces the ordered values 1, 2, and 3. An invalid number or an unknown key leaves the current view open and shows feedback. | [Features/Registration](Features/Registration), [App.xaml.cs](App.xaml.cs) |
| 设备对话框 / Equipment dialogs | 打开模态、非模态或自定义窗口。选确认或取消，查看回调或 await 返回的按钮和参数。「对话框场景」可演示关闭否决、失败和重试。 / Open a modal, modeless, or custom window. Confirm or cancel, then inspect the button and parameters returned by the callback or await. Expand the dialog scenarios to exercise close veto, failure, and retry. | [Features/Dialogs](Features/Dialogs), [MainWindowViewModel.cs](ViewModels/MainWindowViewModel.cs) |
| 消息与线程 / Messages and threads | 分别从 UI 和后台发送模拟状态，比较 UIThread 与 PublisherThread 订阅者的实际接收线程。 / Send a status from the UI and a worker thread, then compare where the UIThread and PublisherThread subscribers receive it. | [Features/Messaging](Features/Messaging) |
| 区域成员与共享上下文 / Zone members and shared context | 选择宿主，加载或移除设备，观察活动成员。比较普通 ListBox 的全活动行为和自定义适配器的单选行为，在单选成员上阻止离开后看选择恢复。 / Choose a host, load or remove devices, and observe which members are active. Compare a standard ListBox with the single-selection adapter and observe selection rollback when the active member vetoes leaving. | [Features/ViewZones](Features/ViewZones), [Features/HostAdapters](Features/HostAdapters) |
| 导航策略 / Navigation policies | 分别查看离开确认、视图生命周期、复用和历史。使用侧栏的后退、前进和清空。 / Inspect leave confirmation, lifecycle, reuse, and history. Use Back, Forward, and Clear in the sidebar. | [Features/Navigation](Features/Navigation) |
| 组合命令 / Composite commands | 操作多个命令单元，比较全部满足与至少一项满足的执行条件。 / Change the command units and compare the All and Any execution modes. | [Features/Commands](Features/Commands) |
| 第三方宿主 / Third-party hosts | 在 HandyControl 和 Material Design 页面载入设备、切换标签、更新共享站点或清空区域。 / Use the HandyControl and Material Design pages to load devices, change tabs, edit a shared site, and clear a zone. | [Features/HostAdapters](Features/HostAdapters) |

应用启动、注册和初始页配置集中在 [App.xaml.cs](App.xaml.cs)。API 签名、全部重载和手册示例见 [中文手册](https://github.com/EERichardji/RJi.Mvvm.Wpf-/blob/main/Docs/README.zh.md) 与 [English guide](https://github.com/EERichardji/RJi.Mvvm.Wpf-/blob/main/Docs/README.en.md)。

[App.xaml.cs](App.xaml.cs) contains startup, registration, and initial navigation. The [Chinese guide](https://github.com/EERichardji/RJi.Mvvm.Wpf-/blob/main/Docs/README.zh.md) and [English guide](https://github.com/EERichardji/RJi.Mvvm.Wpf-/blob/main/Docs/README.en.md) contain API signatures, overloads, and reference examples.
