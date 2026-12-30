using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ChanelManagement.Class
{
    public class ContentFolderTransfer
    {
        public int Id { get; set; }

        public int ContentId { get; set; }

        public Content Content { get; set; } = null!;

        public int? DestinationContentProducerId { get; set; }

        public ContentProducer? DestinationContentProducer { get; set; }

        public string SourcePath { get; set; } = string.Empty;

        public string DestinationPath { get; set; } = string.Empty;

        public string TempPath { get; set; } = string.Empty;

        public string Status { get; set; } = "Pending";

        public DateTime StartedAt { get; set; } = DateTime.UtcNow;

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        public string? LastError { get; set; }
    }
}