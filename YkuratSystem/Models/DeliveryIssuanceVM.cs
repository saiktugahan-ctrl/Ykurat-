using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace YkuratSystem.Models
{
    public class DeliveryIndexVM
    {
        public List<PurchaseOrder> OrderedPurchaseOrders { get; set; }
        public List<DeliveryReceipt> DeliveryReceipts { get; set; }
    }

    public class DeliveryReceiveLineVM
    {
        public int ItemId { get; set; }
        public string ItemName { get; set; }
        public string ItemType { get; set; }
        public int OrderedQuantity { get; set; }

        [Range(0, 100000, ErrorMessage = "Delivered quantity must be 0 or greater.")]
        public int QuantityDelivered { get; set; }

        [Range(0, 100000, ErrorMessage = "Accepted quantity must be 0 or greater.")]
        public int QuantityAccepted { get; set; }

        [Range(0, 100000, ErrorMessage = "Rejected quantity must be 0 or greater.")]
        public int QuantityRejected { get; set; }

        [StringLength(200)]
        public string Remarks { get; set; }
    }

    public class DeliveryReceiveVM
    {
        public int PurchaseOrderId { get; set; }
        public string PoNumber { get; set; }
        public string SupplierName { get; set; }

        [Required(ErrorMessage = "Please enter who received the delivery.")]
        [StringLength(100)]
        public string ReceivedBy { get; set; }

        [StringLength(200)]
        public string Remarks { get; set; }

        public List<DeliveryReceiveLineVM> Lines { get; set; }
    }

    public class IssuanceIndexVM
    {
        public List<Requisition> ReadyRequisitions { get; set; }
        public List<IssuanceSlip> IssuanceSlips { get; set; }
    }

    public class IssuanceCreateVM
    {
        public int RequisitionId { get; set; }
        public string RequesterName { get; set; }
        public string Purpose { get; set; }

        [Required(ErrorMessage = "Please enter who will receive the items.")]
        [StringLength(100)]
        public string IssuedTo { get; set; }

        [Required(ErrorMessage = "Please enter who is issuing the items.")]
        [StringLength(100)]
        public string IssuedBy { get; set; }
    }
}