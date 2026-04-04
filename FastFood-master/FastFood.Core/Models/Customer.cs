using FastFood.Core.Enums;

namespace FastFood.Core.Models
{
    // Models/Customer.cs
    public class Customer
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Phone { get; set; }
        public CustomerTier Tier { get; set; }
        public int TotalOrders { get; set; }
    }
}
