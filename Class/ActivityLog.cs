using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ChanelManagement.Class
{

    public class ActivityLog
    {
        public int Id { get; set; }

        public string EntityType { get; set; } = string.Empty;

        public int? EntityId { get; set; }

        public string ActionType { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public DateTime ActivityDate { get; set; }
    }

    public static class ActivityEntityTypes
    {
        public const string Content = "Content";
        public const string Production = "Production";
        public const string Publication = "Publication";
        public const string ContentProducer = "ContentProducer";
        public const string Producer = "Producer";
        public const string MainTopic = "MainTopic";
        public const string SubTopic = "SubTopic";
        public const string ProductionFormat = "ProductionFormat";
        public const string Branch = "Branch";
        public const string StorageSettings = "StorageSettings";

    }

    public static class ActivityActionTypes
    {
        public const string Create = "Create";
        public const string Update = "Update";
    }
}