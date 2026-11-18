using System;
using System.Collections.Generic;

namespace FMS.DataAccess.Models;

public partial class Floor
{
    public int Id { get; set; }

    public string Code { get; set; } = null!;

    public string Name { get; set; } = null!;

    public byte DisplayOrder { get; set; }

    public ICollection<RoomCategory> Categories { get; set; } = new List<RoomCategory>();

    public virtual ICollection<Room> Rooms { get; set; } = new List<Room>();
}
