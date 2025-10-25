using System;
using System.ComponentModel.DataAnnotations;

namespace SampleWebApi.Models
{
    public class Asset
    {
        [Key]
        public string Asset_ID { get; set; }
        public string Asset_Type { get; set; }
        public string Location { get; set; }
        public DateTime Installation_Date { get; set; }
        public DateTime Last_Maintenance_Date { get; set; }
        public DateTime Next_Maintenance_Due { get; set; }
        public string Condition { get; set; }
        public string Operator { get; set; }
        public string Manufacturer { get; set; }
        public string Serial_Number { get; set; }
        public decimal Service_Cost_USD { get; set; }
        public string Status { get; set; }
    }
}