//using System;
//using System.Collections.Generic;
//using System.ComponentModel.DataAnnotations;
//using System.ComponentModel.DataAnnotations.Schema;

//namespace ShippingPalletSystem.Models
//{
//    public class Pallet
//    {
//        [Key]
//        [MaxLength(10)]
//        public string PalletNo { get; set; } = null!;

//        [Required, MaxLength(20)]
//        public string Status { get; set; } = null!;

//        public DateTime CreatedAt { get; set; } = DateTime.Now;

//        [MaxLength(50)]
//        public string? ClosedBy { get; set; }

//        public DateTime? ClosedAt { get; set; }

//        [MaxLength(500)]
//        public string? Notes { get; set; }

//        // Foreign Keys
//        public int? CreatedByEmployeeId { get; set; }
//        public int? ClosedByEmployeeId { get; set; }
//        public int? TransportationUnitId { get; set; }
//public TransportationUnit? TransportationUnit { get; set; }  // navigation property (opsional)


//        // Navigation
//        [ForeignKey("CreatedByEmployeeId")]
//        public Employees? CreatedByEmployee { get; set; }

//        [ForeignKey("ClosedByEmployeeId")]
//        public Employees? ClosedByEmployee { get; set; }

//        public ICollection<LoadingRecord> LoadingRecords { get; set; } = new List<LoadingRecord>();
//    }
//}

using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ShippingPalletSystem.Models
{
    public class Pallet
    {
        [Key]
        [MaxLength(10)]
        public string PalletNo { get; set; } = null!;

        [Required, MaxLength(20)]
        public string Status { get; set; } = null!;

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [MaxLength(50)]
        public string? ClosedBy { get; set; }

        public DateTime? ClosedAt { get; set; }

        [MaxLength(500)]
        public string? Notes { get; set; }

        // Foreign Keys
        public int? CreatedByEmployeeId { get; set; }
        public int? ClosedByEmployeeId { get; set; }

        // ✅✅✅ PERBAIKAN KRITIS: TransportationUnitId HARUS REQUIRED (bukan nullable)
        [Required]
        public int TransportationUnitId { get; set; }  // ✅ int (BUKAN int?)

        // Navigation Properties
        [ForeignKey("TransportationUnitId")]
        public TransportationUnit? TransportationUnit { get; set; }

        [ForeignKey("CreatedByEmployeeId")]
        public Employees? CreatedByEmployee { get; set; }

        [ForeignKey("ClosedByEmployeeId")]
        public Employees? ClosedByEmployee { get; set; }

        public ICollection<LoadingRecord> LoadingRecords { get; set; } = new List<LoadingRecord>();
    }
}