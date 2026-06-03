using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HRMS.Entities
{
    public class Holiday
    {
        public int HolidayId { get; set; }
        [Required]
        public string? HolidayName { get; set; }
        [Required]
        public DateTime HolidayDate { get; set; }
        public string? Description { get; set; }



    }
}
