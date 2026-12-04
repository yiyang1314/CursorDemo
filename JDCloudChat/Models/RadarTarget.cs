using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace JDCloudChat.Models
{
    public enum TrackStatus
    {
        Tentative,  // 起始/暂态航迹
        Confirmed,  // 稳定跟踪
        Coasting,   // 外推/失锁滑行
        Lost        // 即将消批
    }

    public enum RadarTargetType
    {
        Unknown,    // 未知目标
        Aircraft,   // 飞行器
        UAV,        // 无人机
        Vehicle,    // 地面车辆
        Vessel,     // 水面目标
        Clutter     // 杂波干扰
    }

    public enum RadarTargetState
    {
        Moving,     // 运动
        Stopped,    // 停止
        Receding,   // 远离
        Danger,     // 危险
        Selected    // 选中
    }

    /// <summary>
    /// 纯净的雷达目标点迹/航迹数据模型
    /// </summary>
    public class RadarTarget
    {
        public string Id { get; set; } = string.Empty;
        public RadarTargetType TargetType { get; set; } = RadarTargetType.Unknown;
        public TrackStatus TrackStatus { get; set; } = TrackStatus.Confirmed;
        public RadarTargetState TargetState { get; set; } = RadarTargetState.Moving;

        // 雷达上报的笛卡尔距离坐标 (X, Y)
        public double X { get; set; }
        public double Y { get; set; }

        // 雷达上报的极坐标与运动学参数
        public double Range { get; set; }
        public double Azimuth { get; set; }
        public double Speed { get; set; }
        public double Acceleration { get; set; }
        public double Heading { get; set; }
        public double Snr { get; set; }
        public double Rcs { get; set; }
        public double ExistenceProbability { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.Now;

        // 缓存当前帧转换后的屏幕像素坐标（用于 O(1) 鼠标命中拾取）
        internal Point ScreenPosition { get; set; }
    }
}
