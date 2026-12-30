using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ChanelManagement.Class
{

    public class SubTopic
    {
        public int Id { get; set; }

        public int MainTopicId { get; set; }

        public string Title { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;

        // روابط
        public MainTopic MainTopic { get; set; } = null!;

        public ICollection<Content> Contents { get; set; }
            = new List<Content>();
    }
}