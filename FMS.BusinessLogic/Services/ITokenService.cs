using FMS.DataAccess.Models;

namespace FMS.BusinessLogic.Services;

public interface ITokenService
{
    string GenerateToken(User user);
}