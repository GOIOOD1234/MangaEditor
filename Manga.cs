using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;

namespace WpfApp2
{
    public class Manga
    {

        public string chapter { get; set; }
        public string id { get; set; }
        public List<string> Texts { get; set; } = new List<string>();
        public List<string> ImagesPath { get; set; } = new List<string>();
        public static List<Manga> ConverToStringDataToListOfSubmarines(string data)
        {
            if (string.IsNullOrEmpty(data)) return new List<Manga>();
            return System.Text.Json.JsonSerializer.Deserialize<List<Manga>>(data);
        }
    }
}
