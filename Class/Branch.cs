using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ChanelManagement.Class
{
    public class Branch
    {
        public int Id { get; set; }

        public string Title { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;

        public ICollection<Production> Productions { get; set; }
            = new List<Production>();
    }
}