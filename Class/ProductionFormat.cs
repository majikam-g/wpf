using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ChanelManagement.Class
{

    public class ProductionFormat
    {
        public int Id { get; set; }

        public string Title { get; set; } = string.Empty;

        // Count یا Minute
        public string QuantityUnit { get; set; } = "Count";

        public bool IsActive { get; set; } = true;

        // رابطه
        public ICollection<Production> Productions { get; set; } = new List<Production>();
    }
}