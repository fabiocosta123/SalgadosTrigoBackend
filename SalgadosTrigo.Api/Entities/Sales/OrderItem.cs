namespace SalgadosTrigo.Api.Entities.Sales
{
    public class OrderItem
    {
        public long Id { get; set; }

        public long OrderId { get; set; }

        public long ProductId { get; set; }

        public decimal Quantity { get; set; }

        public decimal UnitPrice { get; set; }

        public decimal? UnitCost { get; set; }

        public decimal LineTotal { get; set; }
    }
}