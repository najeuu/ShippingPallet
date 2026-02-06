using System.ComponentModel.DataAnnotations;

namespace ShippingPalletSystem.Models
{
    public class TransportationUnit
    {
        public int Id { get; set; }

        [Required, MaxLength(30)]
        public string Code { get; set; } = null!;

        public bool IsOpen { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}