using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;

namespace YkuratSystem.ViewModels
{
    public class RepFRow
    {
        public int Id { get; set; }
        public int RequisitionId { get; set; }
        public string ItemName { get; set; }
        public int Qty { get; set; }
        public string RequestedBy { get; set; }
        public DateTime DateNeeded { get; set; }
        public int QuoteCount { get; set; }
        public string PoNumber { get; set; }

        public string RepFNo { get { return "RepF-" + Id.ToString("0000"); } }
        public string Stage { get { return PoNumber != null ? "Ordered" : (QuoteCount > 0 ? "Quoted" : "New"); } }
        public string StageClass { get { return PoNumber != null ? "ordered" : (QuoteCount > 0 ? "quoted" : "pending"); } }
    }

    public class QuoteRow
    {
        public int Id { get; set; }
        public int SupplierId { get; set; }
        public string SupplierName { get; set; }
        public decimal UnitPrice { get; set; }
        public string Specs { get; set; }
        public int LeadDays { get; set; }
        public bool IsSelected { get; set; }
    }

    public class QuoteVM
    {
        public int RepFId { get; set; }
        public string RepFStatus { get; set; }
        public string ItemName { get; set; }
        public int Qty { get; set; }
        public int RequisitionId { get; set; }
        public string RequestedBy { get; set; }
        public string Purpose { get; set; }
        public DateTime DateNeeded { get; set; }
        public string PoNumber { get; set; }
        public List<QuoteRow> Quotes { get; set; }
        public List<SelectListItem> Suppliers { get; set; }

        public string RepFNo { get { return "RepF-" + RepFId.ToString("0000"); } }
        public bool CanEdit { get { return RepFStatus == "Open" && PoNumber == null; } }
        public decimal Lowest { get { return Quotes.Count > 0 ? Quotes.Min(q => q.UnitPrice) : 0m; } }
        public string Stage
        {
            get
            {
                if (PoNumber != null) return "Ordered";
                if (RepFStatus != "Open") return RepFStatus;
                return Quotes.Count > 0 ? "Quoted" : "New";
            }
        }
        public string StageClass
        {
            get
            {
                if (PoNumber != null) return "ordered";
                if (RepFStatus != "Open") return "rejected";
                return Quotes.Count > 0 ? "quoted" : "pending";
            }
        }
    }

    public class PurchaseOrderRow
    {
        public int Id { get; set; }
        public string PoNumber { get; set; }
        public int RepFId { get; set; }
        public string SupplierName { get; set; }
        public string ItemName { get; set; }
        public int Qty { get; set; }
        public decimal Total { get; set; }
        public string PaymentMethod { get; set; }
        public string Status { get; set; }
        public DateTime DateCreated { get; set; }

        public string RepFNo { get { return "RepF-" + RepFId.ToString("0000"); } }
    }
}