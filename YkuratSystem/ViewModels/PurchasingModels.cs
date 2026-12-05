using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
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
        public int LeadDays { get; set; }

        public string RepFNo { get { return "RepF-" + RepFId.ToString("0000"); } }
        public DateTime ExpectedDate { get { return DateCreated.AddDays(LeadDays); } }
        public string StatusClass
        {
            get { return Status == "Received" ? "ordered" : (Status == "Cancelled" ? "rejected" : "pending"); }
        }
    }

    public class POLine
    {
        public string ItemName { get; set; }
        public int Qty { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal Amount { get { return Qty * UnitPrice; } }
    }

    public class PODetailsVM
    {
        public int Id { get; set; }
        public string PoNumber { get; set; }
        public string Status { get; set; }
        public DateTime DateCreated { get; set; }
        public string PaymentMethod { get; set; }
        public string SupplierName { get; set; }
        public string SupplierContact { get; set; }
        public string SupplierAddress { get; set; }
        public int RepFId { get; set; }
        public int RequisitionId { get; set; }
        public string RequestedBy { get; set; }
        public string Purpose { get; set; }
        public int LeadDays { get; set; }
        public decimal Total { get; set; }
        public List<POLine> Lines { get; set; }

        public string RepFNo { get { return "RepF-" + RepFId.ToString("0000"); } }
        public DateTime ExpectedDate { get { return DateCreated.AddDays(LeadDays); } }
        public string StatusClass
        {
            get { return Status == "Received" ? "ordered" : (Status == "Cancelled" ? "rejected" : "pending"); }
        }
    }

    public class SupplierRow
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string ContactNumber { get; set; }
        public string Address { get; set; }
        public bool IsActive { get; set; }
        public int QuoteCount { get; set; }
        public int OrderCount { get; set; }
    }

    public class SupplierForm
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Enter the supplier name.")]
        [StringLength(100, ErrorMessage = "The name is too long (100 letters max).")]
        public string Name { get; set; }

        [StringLength(50, ErrorMessage = "The contact number is too long (50 max).")]
        public string ContactNumber { get; set; }

        [StringLength(200, ErrorMessage = "The address is too long (200 max).")]
        public string Address { get; set; }

        public bool IsActive { get; set; }
    }
}