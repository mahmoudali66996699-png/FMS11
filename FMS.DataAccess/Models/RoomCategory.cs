using System;
using System.Collections.Generic;
using System.Text;

namespace FMS.DataAccess.Models
{
    public class RoomCategory
    {
        public int Id { get; set; }
        public int FloorId { get; set; }
        public string Name { get; set; } = null!;
        

        public Floor Floor { get; set; } = null!;
        public ICollection<Room> Rooms { get; set; } = new List<Room>();
}



  
    }
