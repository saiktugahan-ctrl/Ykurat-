using System.Linq;

namespace YkuratSystem.Models
{
    public class InventoryService
    {
        private readonly YkuratDBEntities1 db;

        public InventoryService(YkuratDBEntities1 context)
        {
            db = context;
        }

        // Called when Delivery receives items from the supplier.
        // Returns null if OK, or an error message.
        public string ReceiveStock(int itemId, int quantity)
        {
            if (quantity <= 0)
            {
                return "Quantity must be greater than zero.";
            }

            var item = db.Items.Find(itemId);
            if (item == null)
            {
                return "Item not found.";
            }

            item.QuantityOnHand += quantity;
            db.SaveChanges();
            return null;
        }

        // Reserve newly received stock for a Pending request.
        // Returns null if OK, or an error message.
        public string AllocateToRequisition(int requisitionId)
        {
            var requisition = db.Requisitions.Find(requisitionId);
            if (requisition == null)
            {
                return "Requisition not found.";
            }
            if (requisition.Status != "Pending")
            {
                return "Only Pending requests can be allocated.";
            }

            foreach (var line in requisition.RequisitionItems)
            {
                int stillNeeded = line.Quantity - line.QuantityReserved;
                if (stillNeeded <= 0) continue;

                int available = line.Item.QuantityOnHand - line.Item.QuantityReserved;
                if (available < 0) available = 0;

                int toReserve = stillNeeded <= available ? stillNeeded : available;
                line.QuantityReserved += toReserve;
                line.Item.QuantityReserved += toReserve;

                // Close open RepF for this item once fully reserved
                if (line.QuantityReserved >= line.Quantity)
                {
                    var lineForms = db.ReplenishmentForms
                        .Where(rf => rf.RequisitionId == requisitionId && rf.ItemId == line.ItemId && rf.Status == "Open")
                        .ToList();
                    foreach (var rf in lineForms)
                    {
                        rf.Status = "Closed";
                    }
                }
            }

            // If everything is now reserved, it goes back to Approved (ready to issue)
            if (requisition.RequisitionItems.All(l => l.QuantityReserved >= l.Quantity))
            {
                requisition.Status = "Approved";
            }

            db.SaveChanges();
            return null;
        }

        // Called when the requester signs the Acknowledgment Receipt (AR).
        // Deducts the issued quantity from On Hand and Reserved, then closes the requisition and any open RepFs.
        // Returns null if OK, or an error message.
        public string IssueStock(int requisitionId)
        {
            var requisition = db.Requisitions.Find(requisitionId);
            if (requisition == null)
            {
                return "Requisition not found.";
            }

            if (requisition.Status != "Approved" && requisition.Status != "Pending")
            {
                return "This requisition cannot be issued (status: " + requisition.Status + ").";
            }

            // Every line must be fully reserved before issuing
            if (requisition.RequisitionItems.Any(l => l.QuantityReserved < l.Quantity))
            {
                return "Not all items are fully reserved yet.";
            }

            foreach (var line in requisition.RequisitionItems)
            {
                line.Item.QuantityOnHand -= line.Quantity;
                line.Item.QuantityReserved -= line.Quantity;
                if (line.Item.QuantityReserved < 0) line.Item.QuantityReserved = 0;
            }

            requisition.Status = "Closed";

            // Also close any Open Replenishment Forms linked to this requisition
            var openForms = db.ReplenishmentForms
                .Where(rf => rf.RequisitionId == requisitionId && rf.Status == "Open")
                .ToList();
            foreach (var rf in openForms)
            {
                rf.Status = "Closed";
            }

            db.SaveChanges();
            return null;
        }
    }
}