using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ChanelManagement.Class
{

    public class Publication
    {
        public int Id { get; set; }

        public string Code { get; set; } = string.Empty;

        public DateOnly PublicationDate { get; set; }

        public string Link { get; set; } = string.Empty;

        public string Title { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        // ارتباط با تولیدات خودمان؛ برای آثار تأمینی خالی است.
        public int? ProductionId { get; set; }

        // اطلاعات آثار تأمینی
        public int? PrimaryTopicId { get; set; }

        public int? SecondaryTopicId { get; set; }

        public int? ProductionFormatId { get; set; }

        public decimal? Quantity { get; set; }

        // روابط
        public Production? Production { get; set; }

        public Topic? PrimaryTopic { get; set; }

        public Topic? SecondaryTopic { get; set; }

        public ProductionFormat? ProductionFormat { get; set; }
    }
}