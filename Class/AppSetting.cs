using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ChanelManagement.Class
{
    public class AppSetting
    {
        public int Id { get; set; }

        public string ProductionRootPath { get; set; } = string.Empty;

        public string ContentRootPath { get; set; } = string.Empty;

        public int NextProductionNumber { get; set; } = 1000;

        public int NextContentNumber { get; set; } = 1000;

        public int NextPublicationNumber { get; set; } = 1000;

        public string? BackupFolderPath { get; set; }
    }
}