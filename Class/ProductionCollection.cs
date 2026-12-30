using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ChanelManagement.Class
{
    public class ProductionCollection
    {
        public int Id { get; set; }

        public string Title { get; set; } = string.Empty;

        public ICollection<Production> Productions { get; set; }
            = new List<Production>();
    }
}