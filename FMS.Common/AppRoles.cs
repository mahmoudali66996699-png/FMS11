namespace FMS.Common;

public static class AppRoles
{
    public const string Admin = "Admin";
    public const string User = "User";

    // Read-only guest bound to a single room through its QR code; never a real account.
    public const string Viewer = "Viewer";

    public const string RoomIdClaim = "roomId";

    // Carries the user's SecurityStamp at the moment the token was issued.
    public const string SecurityStampClaim = "sstamp";
}
