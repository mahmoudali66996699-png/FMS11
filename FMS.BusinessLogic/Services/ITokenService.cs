using FMS.DataAccess.Models;

namespace FMS.BusinessLogic.Services;

public interface ITokenService
{
    string GenerateToken(User user);

    /// A short-lived read-only token that is only valid for the given room.
    string GenerateViewerToken(int roomId);
}
