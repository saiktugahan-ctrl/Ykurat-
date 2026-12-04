using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace YkuratSystem.Models
{
    public class RequisitionLineVM
    {
        public int ItemId { get; set; }
        public int Quantity { get; set; }
    }

    public class RequisitionFormVM
    {
        [Required(ErrorMessage = "Please enter your name.")]
        [StringLength(100)]
        public string RequesterName { get; set; }

        [Required(ErrorMessage = "Please enter the purpose.")]
        [StringLength(200)]
        public string Purpose { get; set; }

        [Required(ErrorMessage = "Please choose the date needed.")]
        [DataType(DataType.Date)]
        public DateTime DateNeeded { get; set; }

        public List<RequisitionLineVM> Lines { get; set; }
    }
}