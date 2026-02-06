//namespace ShippingPalletSystem.Services
//{
//    public interface IPalletService
//    {
//        Task<string> GetNextPalletNumber();
//        Task<List<string>> GetOpenPallets();
//        Task<Dictionary<string, int>> GetPalletLotCounts(List<string> palletNos);
//        Task<bool> IsPalletNumberAvailable(string palletNo);
//        bool IsValidPalletNumber(string palletNo);
//    }
//}

//namespace ShippingPalletSystem.Services
//{
//    public interface IPalletService
//    {
//        Task<string> GetNextPalletNumber(string? tuCode = null);
//        Task<List<string>> GetOpenPallets();
//        Task<List<string>> GetOpenPalletsForTU(string tuCode); // TAMBAHAN BARU
//        Task<Dictionary<string, int>> GetPalletLotCounts(List<string> palletNos);
//        Task<bool> IsPalletNumberAvailable(string palletNo);
//        bool IsValidPalletNumber(string palletNo);
//    }
//}

namespace ShippingPalletSystem.Services
{
    public interface IPalletService
    {
        Task<string> GetNextPalletNumber(string? tuCode = null);
        Task<List<string>> GetOpenPallets();
        Task<List<string>> GetOpenPalletsForTU(string tuCode);
        Task<Dictionary<string, int>> GetPalletLotCounts(
            List<string> palletNos,
            string tuCode
        );
        Task<bool> IsPalletNumberAvailable(string palletNo);
        bool IsValidPalletNumber(string palletNo);
    }
}
