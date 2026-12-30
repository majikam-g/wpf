using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ChanelManagement.Class
{
    public class MainTopic
    {
        public int Id { get; set; }

        public string Title { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;

        // روابط
        public ICollection<SubTopic> SubTopics { get; set; }
            = new List<SubTopic>();

        public ICollection<Content> Contents { get; set; }
            = new List<Content>();
    }
}