using System;
using System.Collections.Generic;
using System.Text;

namespace FMS.BusinessLogic.DTOs.Category
{
    public class CreateCategoryDto
    {
        public int FloorId { get; set; }
        public string Name { get; set; } = string.Empty;
    }
}
