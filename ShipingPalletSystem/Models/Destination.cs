namespace ShippingPalletSystem.Models
{
    public class Destination
    {
        public string DestinationCode { get; set; } = string.Empty;
        public string DestinationName { get; set; } = string.Empty;
        public bool IsActive { get; set; }
    }
}