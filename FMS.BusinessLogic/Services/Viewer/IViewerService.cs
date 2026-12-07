using FMS.BusinessLogic.DTOs.Viewer;
using FMS.Common;

namespace FMS.BusinessLogic.Services.Viewer
{
    public interface IViewerService
    {
        Task<Result<ViewerRoomDto>> GetRoomViewAsync(int roomId);
    }
}
