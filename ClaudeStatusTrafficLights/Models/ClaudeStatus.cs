namespace ClaudeStatusTrafficLights.Models;

public enum ClaudeStatus
{
    /// <summary>
    /// 初始化过程 - 柔和慢速跑马灯
    /// </summary>
    Initialization,

    /// <summary>
    /// 开启 Claude 节点 - 绿灯常亮
    /// </summary>
    Idle,

    /// <summary>
    /// 正在分析 - 红黄灯交替闪烁
    /// </summary>
    Thinking,

    /// <summary>
    /// 正在执行命令 - 黄灯闪烁
    /// </summary>
    Executing,

    /// <summary>
    /// 正在生成 - 黄绿灯交替闪烁
    /// </summary>
    Generating,

    /// <summary>
    /// 等待指令 - 红灯闪烁
    /// </summary>
    Waiting,

    /// <summary>
    /// 任务成功 - 绿灯常亮
    /// </summary>
    Success,

    /// <summary>
    /// 任务失败 - 红灯常亮
    /// </summary>
    Failed
}
