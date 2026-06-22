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
- .NET 8.0 SDK
- Claude Code CLI

## 安装步骤

### 1. 编译项目

```bash
cd F:\csharp_projects\ClaudeStatusTrafficLights
dotnet build
```

### 2. 配置 Claude Code Hooks

将 `claude_hooks_config.json` 的内容合并到你的 Claude Code settings 文件中：

**Windows 路径**: `%APPDATA%\Claude\settings.json`

**macOS/Linux 路径**: `~/.claude/settings.json`

添加以下 hooks 配置（使用 PowerShell 脚本，支持 session_id 识别）：

```json
{
  "hooks": {
    "PreToolUse": [
      {
        "matcher": "",
        "hooks": [
          {
            "type": "command",
            "command": "powershell.exe -NoProfile -ExecutionPolicy Bypass -Command \"& 'F:\\csharp_projects\\ClaudeStatusTrafficLights\\scripts\\hook.ps1' -Status busy\""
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
            "command": "powershell.exe -NoProfile -ExecutionPolicy Bypass -Command \"& 'F:\\csharp_projects\\ClaudeStatusTrafficLights\\scripts\\hook.ps1' -Status success\""
          }
        ]
      }
    ],
    "Notification": [
      {
        "matcher": "",
        "hooks": [
          {
            "type": "command",
            "command": "powershell.exe -NoProfile -ExecutionPolicy Bypass -Command \"& 'F:\\csharp_projects\\ClaudeStatusTrafficLights\\scripts\\hook.ps1' -Status thinking\""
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
            "command": "powershell.exe -NoProfile -ExecutionPolicy Bypass -Command \"& 'F:\\csharp_projects\\ClaudeStatusTrafficLights\\scripts\\hook.ps1' -Status idle\""
          }
        ]
      }
    ]
  }
}
```

### 3. 启动应用

```bash
dotnet run --project ClaudeStatusTrafficLights
```

## 使用方法

1. 启动应用后，交通灯会显示在屏幕左上角
2. 可以拖拽移动窗口位置
3. 最小化时会隐藏到系统托盘
4. 双击托盘图标可以重新显示窗口
5. 右键托盘图标可以 Show / Hide / Refresh / Exit
6. 点击 **Refresh** 可清空所有会话灯，活跃会话会在下一次 hook 事件时自动重新注册

## 状态映射

| Claude Code 事件 | 灯效 |
|-----------------|------|
| PreToolUse | 黄灯慢闪 (Busy) |
| PostToolUse | 绿灯常亮 (Success) |
| Notification | 跑马灯 (Thinking) |
| Stop | 绿灯常亮 (Idle) |

## 行为说明

- **启动即有灯**：应用启动时显示一个 "default" 绿灯
- **会话持久**：任务完成后灯保持绿灯，不会消失
- **多会话**：每个 Claude Code 会话独立显示一个灯，用项目名作为标签
- **刷新**：右键托盘 → Refresh，清空所有灯，活跃会话自动重新注册

## 测试

可以使用 curl 测试状态切换（注意：curl 不带 session_id，会使用 "default"）：

```bash
# 测试思考状态
curl -X POST http://localhost:18080/status -d "{\"status\": \"thinking\"}"

# 测试执行状态
curl -X POST http://localhost:18080/status -d "{\"status\": \"busy\"}"

# 测试成功状态
curl -X POST http://localhost:18080/status -d "{\"status\": \"success\"}"

# 测试错误状态
curl -X POST http://localhost:18080/status -d "{\"status\": \"error\"}"

# 测试警告状态
curl -X POST http://localhost:18080/status -d "{\"status\": \"critical\"}"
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
