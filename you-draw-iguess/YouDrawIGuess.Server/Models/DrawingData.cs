using System;
using System.Collections.Generic;

namespace YouDrawIGuess.Server.Models
{
    public class DrawingData
    {
        public string StrokeId { get; set; } = Guid.NewGuid().ToString();
        public List<PointData> Points { get; set; } = new List<PointData>();
        public int ColorArgb { get; set; }
        public int Width { get; set; }
        public bool IsEraser { get; set; }
        public bool IsRoundBrush { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.Now;
    }
}
