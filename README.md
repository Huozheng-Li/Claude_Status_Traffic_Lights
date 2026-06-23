# Claude Status Traffic Lights

一个 WPF 桌面应用，通过 Claude Code hooks 监控 Claude 的工作状态，并用交通灯效果显示不同状态。

## 功能特性

- 🟢 **绿灯常亮**: 空闲或任务成功
- 🟡 **黄灯慢闪**: 正在执行命令
- 🔴 **红灯快闪**: 任务失败
- 🚨 **红黄交替警灯**: 严重异常/等待用户指令
- 💡 **柔和跑马灯**: 正在思考/生成内容

## 系统要求

- Windows 10/11
- Claude Code CLI

## 安装步骤

### 1. 下载发布版本

从 [Releases](https://github.com/Huozheng-Li/Claude_Status_Traffic_Lights/releases) 下载最新版本，解压到任意目录。

### 2. 配置 Claude Code Hooks

编辑 Claude Code settings 文件：

**Windows 路径**: `%APPDATA%\Claude\settings.json`

**macOS/Linux 路径**: `~/.claude/settings.json`

添加以下 hooks 配置（使用 HookSender.exe，比 PowerShell 脚本快 10 倍以上）：

> 将 `PATH_TO` 替换为 HookSender.exe 的实际路径

```json
{
  "hooks": {
    "PreToolUse": [
      {
        "matcher": "",
        "hooks": [
          {
            "type": "command",
            "command": "PATH_TO/HookSender.exe -Status busy"
          }
        ]
      }
    ],
    "PostToolUse": [
      {
        "matcher": "",
        "hooks": [
          {
            "type": "command",
            "command": "PATH_TO/HookSender.exe -Status busy"
          }
        ]
      }
    ],
    "PostToolUseFailure": [
      {
        "matcher": "",
        "hooks": [
          {
            "type": "command",
            "command": "PATH_TO/HookSender.exe -Status failed"
          }
        ]
      }
    ],
    "Notification": [
      {
        "matcher": "permission_prompt",
        "hooks": [
          {
            "type": "command",
            "command": "PATH_TO/HookSender.exe -Notification"
          }
        ]
      }
    ],
    "Stop": [
      {
        "matcher": "",
        "hooks": [
          {
            "type": "command",
            "command": "PATH_TO/HookSender.exe -Status idle"
          }
        ]
      }
    ],
    "SessionEnd": [
      {
        "matcher": "",
        "hooks": [
          {
            "type": "command",
            "command": "PATH_TO/HookSender.exe -Remove"
          }
        ]
      }
    ]
  }
}
```

### 3. 启动应用

直接运行 `ClaudeStatusTrafficLights.exe`，无需安装 .NET SDK。

## 使用方法

1. 启动应用后，交通灯会显示在屏幕左上角
2. 可以拖拽移动窗口位置
3. 最小化时会隐藏到系统托盘
4. 双击托盘图标可以重新显示窗口
5. 右键托盘图标可以 Show / Hide / Refresh / Exit
6. 点击 **Refresh** 可清空所有会话灯，活跃会话会在下一次 hook 事件时自动重新注册
7. 每个灯右上角有 **x** 按钮，点击可手动关闭单个会话灯

## 状态映射

| Claude Code 事件 | HookSender 参数 | 灯效 |
|-----------------|----------------|------|
| PreToolUse | `-Status busy` | 黄灯闪烁 (Executing) |
| PostToolUse | `-Status busy` | 黄灯闪烁 (保持工作状态) |
| PostToolUseFailure | `-Status failed` | 红灯常亮 (Failed) |
| Notification (permission_prompt) | `-Notification` | 红灯闪烁 (Waiting) |
| Stop | `-Status idle` | 绿灯常亮 (Idle) |
| SessionEnd | `-Remove` | 移除会话灯 |

## 行为说明

- **启动即有灯**：应用启动时显示一个 "default" 绿灯
- **会话持久**：任务完成后灯保持绿灯，不会消失
- **多会话**：每个 Claude Code 会话独立显示一个灯，用项目名作为标签
- **刷新**：右键托盘 → Refresh，清空所有灯，活跃会话自动重新注册

## 测试

可以使用 HookSender 或 curl 测试状态切换：

```bash
# 使用 HookSender（推荐，自动读取 session_id）
HookSender.exe -Status busy
HookSender.exe -Status idle
HookSender.exe -Status failed
HookSender.exe -Notification
HookSender.exe -Remove

# 使用 curl（不带 session_id，会使用 "default"）
curl -X POST http://localhost:18080/status -d "{\"status\": \"busy\"}"
curl -X POST http://localhost:18080/status -d "{\"status\": \"idle\"}"
```

## 故障排除

### 端口被占用

如果端口 18080 被占用，可以修改 `Services/HookService.cs` 中的 Port 属性：

```csharp
public int Port { get; } = 18081; // 改为其他端口
```

### 应用无法启动

确保已安装 .NET 8.0 SDK：

```bash
dotnet --version
```

## 许可证

MIT License
