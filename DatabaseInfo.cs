using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Collections.Generic;
namespace WpfApp2
{
    public class DatabaseInfo
    {
        public string DatabaseName { get; set; }
        public List<string> Collections { get; set; }
        public string CollectionsString => string.Join(", ", Collections ?? new List<string>());
    }
}
