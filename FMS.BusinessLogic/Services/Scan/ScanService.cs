using System.Text.RegularExpressions;
using FMS.BusinessLogic.DTOs.Scan;
using FMS.Common;
using FMS.DataAccess.Repositories.Rooms;

namespace FMS.BusinessLogic.Services.Scan
{
    public class ScanService : IScanService
    {
        // Tokens are Guid.ToString("N"): anything else is never a real QR code (and never a weak one).
        private static readonly Regex TokenFormat = new("^[0-9a-f]{32}$", RegexOptions.Compiled);

        private readonly IRoomRepository _roomRepository;
        private readonly ITokenService _tokenService;

        public ScanService(IRoomRepository roomRepository, ITokenService tokenService)
        {
            _roomRepository = roomRepository;
            _tokenService = tokenService;
        }

        public async Task<Result<ScanRoomDto>> GetRoomAsync(string qrCodeToken)
        {
            if (!TokenFormat.IsMatch(qrCodeToken ?? string.Empty))
                return Result<ScanRoomDto>.Fail("This QR code is not valid.", ErrorType.NotFound);

            var room = await _roomRepository.GetByQrTokenWithFloorAsync(qrCodeToken!);
            if (room == null)
                return Result<ScanRoomDto>.Fail("This QR code is not valid.", ErrorType.NotFound);

            return Result<ScanRoomDto>.Ok(new ScanRoomDto
            {
                RoomId = room.Id,
                RoomName = room.Name,
                FloorCode = room.Floor.Code
            });
        }

        public async Task<Result<ViewerSessionDto>> CreateViewerSessionAsync(string qrCodeToken)
        {
            var scanned = await GetRoomAsync(qrCodeToken);
            if (!scanned.Success)
                return Result<ViewerSessionDto>.Fail(scanned.Message, ErrorType.NotFound);

            return Result<ViewerSessionDto>.Ok(new ViewerSessionDto
            {
                Token = _tokenService.GenerateViewerToken(scanned.Data!.RoomId),
                RoomId = scanned.Data.RoomId,
                RoomName = scanned.Data.RoomName,
                FloorCode = scanned.Data.FloorCode
            });
        }
    }
}
