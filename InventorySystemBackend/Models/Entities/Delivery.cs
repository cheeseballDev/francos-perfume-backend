using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InventorySystemBackend.Models.Entities
{
    [Table("delivery")]
    public class Delivery
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int delivery_id { get; set; }

        [DatabaseGenerated(DatabaseGeneratedOption.Computed)]
        public string delivery_display_id { get; set; }

        public int product_id { get; set; }

        public int from_branch_id { get; set; }
        public int to_branch_id { get; set; }
        public string from_branch_name { get; set; }
        public string to_branch_name { get; set; }  

        public int quantity { get; set; }

        public string delivery_status { get; set; }

        public DateTime created_at { get; set; }

        public int request_id { get; set; }
        public string batch_id { get; set; }
        public string delivery_direction { get; set; }
        public string request_message { get; set; }

        [ForeignKey("product_id")]
        public virtual Products Product { get; set; }

        [ForeignKey("from_branch_id")]
        public virtual Branches FromBranch { get; set; }

        [ForeignKey("to_branch_id")]
        public virtual Branches ToBranch { get; set; }

        [ForeignKey("request_id")]
        public virtual Requests Request { get; set; }
        public virtual ICollection<DeliveryItems> DeliveryItems{ get; set; }

    }
}