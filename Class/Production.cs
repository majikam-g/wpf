using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ChanelManagement.Class
{

    public class Production
    {
        public int Id { get; set; }

        public string Code { get; set; } = string.Empty;

        public int? ContentId { get; set; }

        public int? PrimaryTopicId { get; set; }

        public int? SecondaryTopicId { get; set; }

        public string Title { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public int ProducerId { get; set; }

        public DateOnly DeliveryDate { get; set; }

        public DateOnly? ProductionDate { get; set; }

        public int ProductionFormatId { get; set; }

        public decimal Quantity { get; set; }

        public string StoragePath { get; set; } = string.Empty;

        public string Notes { get; set; } = string.Empty;

        public int BranchId { get; set; }

        public Branch Branch { get; set; } = null!;

        public bool HasLogoFile { get; set; }

        public bool HasNoLogoFile { get; set; }

        public int? ProductionCollectionId { get; set; }

        // روابط
        public Content? Content { get; set; }

        public Topic? PrimaryTopic { get; set; }

        public Topic? SecondaryTopic { get; set; }

        public Producer Producer { get; set; } = null!;

        public ProductionFormat ProductionFormat { get; set; } = null!;

        public ICollection<Publication> Publications { get; set; }
            = new List<Publication>();

        public ICollection<FolderTransfer> FolderTransfers { get; set; }
            = new List<FolderTransfer>();

        public ProductionCollection? ProductionCollection { get; set; }
    }
}