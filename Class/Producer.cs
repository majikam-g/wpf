using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ChanelManagement.Class
{

    public class Producer
    {
        public int Id { get; set; }

        public string FullName { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;

        public string FolderPath { get; set; } = string.Empty;

        // رابطه
        public ICollection<Production> Productions { get; set; }
            = new List<Production>();
    }
}