using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ChanelManagement.Class
{
    public class Content
    {
        public int Id { get; set; }

        public string Code { get; set; } = string.Empty;

        public DateOnly ContentDate { get; set; }

        public int ContentProducerId { get; set; }

        public string Title { get; set; } = string.Empty;

        public int PrimaryTopicId { get; set; }

        public int? SecondaryTopicId { get; set; }

        public string StoragePath { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        // روابط
        public ContentProducer ContentProducer { get; set; } = null!;

        public Topic PrimaryTopic { get; set; } = null!;

        public Topic? SecondaryTopic { get; set; }

        public ICollection<Production> Productions { get; set; }
            = new List<Production>();
    }
}