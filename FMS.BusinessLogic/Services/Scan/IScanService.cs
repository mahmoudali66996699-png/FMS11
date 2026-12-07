using FMS.BusinessLogic.DTOs.Scan;
using FMS.Common;

namespace FMS.BusinessLogic.Services.Scan
{
    public interface IScanService
    {
        Task<Result<ScanRoomDto>> GetRoomAsync(string qrCodeToken);
        Task<Result<ViewerSessionDto>> CreateViewerSessionAsync(string qrCodeToken);
    }
}
