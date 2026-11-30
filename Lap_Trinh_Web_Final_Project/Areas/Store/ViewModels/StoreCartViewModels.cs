using System.Collections.Generic;
using System.Linq;

namespace Lap_Trinh_Web_Final_Project.Areas.Store.ViewModels
{
    public class StoreCartViewModel
    {
        public List<StoreCartLineViewModel> Items
        {
            get; set;
        }
            = new List<StoreCartLineViewModel>();

        public int TotalQuantity
        {
            get; set;
        }

        public decimal TotalAmount
        {
            get; set;
        }
    }
}