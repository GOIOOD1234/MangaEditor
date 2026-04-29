using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WpfApp2.Windows
{
    [Serializable]
    public class AppSettings
    {
        public string FontEdit { get; set; }
        public double SizeFontEdit { get; set; }
        public double SizeBrushEdit { get; set; }
        public double NoteSize { get; set; }
        public double BubbleSize { get; set; }
    }

}
