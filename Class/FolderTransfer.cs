using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ChanelManagement.Class
{
    public class FolderTransfer
    {
        public int Id { get; set; }

        public int ProductionId { get; set; }

        public Production Production { get; set; } = null!;

        public int? DestinationProducerId { get; set; }

        public Producer? DestinationProducer { get; set; }

        public string SourcePath { get; set; } = string.Empty;

        public string DestinationPath { get; set; } = string.Empty;

        public string TempPath { get; set; } = string.Empty;

        public string Status { get; set; } = "Pending";

        public DateTime StartedAt { get; set; } = DateTime.UtcNow;

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        public string? LastError { get; set; }
    }

}